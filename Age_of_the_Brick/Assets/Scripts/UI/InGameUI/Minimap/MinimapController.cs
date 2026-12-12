using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Diamond minimap: left-click/drag pans camera; right-click issues ground move orders;
/// HUD-aligned viewport rectangle; paints unexplored cells black from the local player's VisionGrid.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class MinimapController : MonoBehaviour, IPointerDownHandler, IDragHandler, ICanvasRaycastFilter
{
    [SerializeField] private MapBounds mapBounds;
    [SerializeField] private PlayerCameraController cameraController;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private RectTransform mapContent;
    [SerializeField] private MinimapCameraFrameGraphic cameraFrame;
    [SerializeField] private RawImage visionOverlay;
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private VisionSystem visionSystem;
    [SerializeField] private MinimapDotsGraphic dotsGraphic;
    [SerializeField] private CommandHandler commandHandler;

    [Header("Minimap dots")]
    [SerializeField] private float unitHalfSize = 1.5f;
    [SerializeField] private float buildingHalfSize = 3f;
    [SerializeField] private float resourceHalfSize = 1f;
    [SerializeField] private Color localFallbackColor = new Color(0.2f, 0.45f, 1f, 1f);
    [SerializeField] private Color enemyFallbackColor = new Color(1f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color neutralColor = new Color(0.75f, 0.75f, 0.75f, 1f);
    [SerializeField] private List<ResourceColorEntry> resourceColors = new List<ResourceColorEntry>
    {
        new ResourceColorEntry(ResourceType.TreeBricks, new Color(0.45f, 0.28f, 0.12f, 1f)),
        new ResourceColorEntry(ResourceType.BrickFood, new Color(0.2f, 0.7f, 0.25f, 1f)),
        new ResourceColorEntry(ResourceType.BricklonBlocks, new Color(0.55f, 0.55f, 0.6f, 1f)),
        new ResourceColorEntry(ResourceType.RoyalCoins, new Color(0.95f, 0.8f, 0.15f, 1f)),
        new ResourceColorEntry(ResourceType.BrikionFragments, new Color(0.55f, 0.3f, 0.85f, 1f)),
    };

    [SerializeField] private float mapYaw = 45f;
    [SerializeField, Range(0f, 0.2f)] private float frameScreenInset = 0f;

    /// <summary>Inspector-friendly pair mapping a resource type to its minimap color.</summary>
    [Serializable]
    public struct ResourceColorEntry
    {
        public ResourceType type;
        public Color color;

        public ResourceColorEntry(ResourceType type, Color color)
        {
            this.type = type;
            this.color = color;
        }
    }

    private readonly MinimapDotCollector _collector = new MinimapDotCollector();
    private MinimapBuildingGhostStore _ghosts = new MinimapBuildingGhostStore();
    private readonly List<MinimapDot> _dots = new List<MinimapDot>(128);
    private readonly List<Resource> _resources = new List<Resource>(64);
    private readonly Dictionary<ResourceType, Color> _resourceColorMap = new Dictionary<ResourceType, Color>();

    private RectTransform _root;
    private bool _warnedMissing;
    private bool _warnedMissingCommandHandler;
    private bool _warnedMissingVision;
    private bool _hasLastFrame;
    private readonly Vector2[] _lastCorners = new Vector2[4];
    private readonly Vector2[] _screenCorners = new Vector2[4];
    private readonly Vector2[] _rootCorners = new Vector2[4];

    private Texture2D _visionTex;
    private Color[] _pixels;

    private void Awake()
    {
        _root = transform as RectTransform;
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        ApplyMapContentLayout();
        EnsureCameraFrameUnderRoot();
        EnsureVisionOverlay();
        EnsureDotsGraphic();
    }

    private void OnEnable()
    {
        ApplyMapContentLayout();
        EnsureCameraFrameUnderRoot();
        EnsureVisionOverlay();
        EnsureDotsGraphic();

        if (visionSystem == null)
            visionSystem = FindFirstObjectByType<VisionSystem>();
        if (visionSystem != null)
            visionSystem.OnAfterVisionTick += HandleAfterVisionTick;
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (playerManager != null)
            playerManager.OnLocalPlayerChanged += HandleLocalPlayerChanged;

        RefreshVisionOverlay();
        RefreshDots();
    }

    private void OnDisable()
    {
        if (visionSystem != null)
            visionSystem.OnAfterVisionTick -= HandleAfterVisionTick;
        if (playerManager != null)
            playerManager.OnLocalPlayerChanged -= HandleLocalPlayerChanged;
    }

    private void OnDestroy()
    {
        if (_visionTex != null)
        {
            Destroy(_visionTex);
            _visionTex = null;
        }
    }

    private void OnValidate()
    {
        _resourceColorMap.Clear();
        if (mapContent != null)
            mapContent.localEulerAngles = new Vector3(0f, 0f, mapYaw);
    }

    private void LateUpdate()
    {
        if (!EnsureRefs()) return;
        UpdateCameraFrame();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            TryPan(eventData);
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Right)
            TryIssueMove(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        TryPan(eventData);
    }

    private void HandleAfterVisionTick()
    {
        RefreshVisionOverlay();
        RefreshDots();
    }

    private void HandleLocalPlayerChanged(Player _)
    {
        _warnedMissingVision = false;
        // Ghosts are per-viewer knowledge; do not carry them across local player switches.
        _ghosts = new MinimapBuildingGhostStore();
        RefreshVisionOverlay();
        RefreshDots();
    }

    /// <summary>
    /// Restricts minimap UI hits to mapContent local bounds so AABB corners
    /// outside the diamond do not count as pointer-over-UI for world systems.
    /// </summary>
    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (mapContent == null)
            return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapContent, sp, eventCamera, out Vector2 local))
            return false;

        return MinimapProjection.IsInsideRect(local, mapContent.rect);
    }

    private void TryIssueMove(PointerEventData eventData)
    {
        if (!EnsureRefs()) return;
        if (!TryGetCommandHandler(out CommandHandler handler)) return;

        Camera cam = eventData.pressEventCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapContent, eventData.position, cam, out Vector2 local))
            return;
        if (!MinimapProjection.IsInsideRect(local, mapContent.rect))
            return;

        Vector2 uv = MinimapProjection.Clamp01(
            MinimapProjection.LocalToUv(local, mapContent.rect));
        Vector3 world = MinimapProjection.UvToWorld(
            mapBounds.MinX, mapBounds.SizeX, mapBounds.MinZ, mapBounds.SizeZ, uv, 0f);
        handler.IssueMoveToWorld(world);
    }

    private bool TryGetCommandHandler(out CommandHandler handler)
    {
        handler = commandHandler;
        if (handler == null)
            handler = FindFirstObjectByType<CommandHandler>();
        if (handler == null)
        {
            if (!_warnedMissingCommandHandler)
            {
                Debug.LogWarning("MinimapController: CommandHandler missing; minimap RMB move idle.", this);
                _warnedMissingCommandHandler = true;
            }
            return false;
        }

        commandHandler = handler;
        return true;
    }

    private void TryPan(PointerEventData eventData)
    {
        if (!EnsureRefs()) return;
        Camera cam = eventData.pressEventCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapContent, eventData.position, cam, out Vector2 local))
            return;
        if (!MinimapProjection.IsInsideRect(local, mapContent.rect))
            return;

        Vector2 uv = MinimapProjection.Clamp01(
            MinimapProjection.LocalToUv(local, mapContent.rect));
        Vector3 world = MinimapProjection.UvToWorld(
            mapBounds.MinX, mapBounds.SizeX, mapBounds.MinZ, mapBounds.SizeZ, uv, 0f);
        cameraController.FocusOnWorldPoint(world);
    }

    private void UpdateCameraFrame()
    {
        if (cameraFrame == null || _root == null || mapContent == null) return;

        float insetX = frameScreenInset * Screen.width;
        float insetY = frameScreenInset * Screen.height;
        _screenCorners[0] = new Vector2(insetX, insetY);
        _screenCorners[1] = new Vector2(insetX, Screen.height - insetY);
        _screenCorners[2] = new Vector2(Screen.width - insetX, Screen.height - insetY);
        _screenCorners[3] = new Vector2(Screen.width - insetX, insetY);

        var ground = new Plane(Vector3.up, Vector3.zero);

        // Screen center = where the player perceives the camera on the map.
        if (!TryScreenToRoot(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), ground, out Vector2 centerRoot))
        {
            if (_hasLastFrame)
                cameraFrame.SetCorners(_lastCorners[0], _lastCorners[1], _lastCorners[2], _lastCorners[3]);
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            if (!TryScreenToRoot(_screenCorners[i], ground, out _rootCorners[i]))
            {
                if (_hasLastFrame)
                    cameraFrame.SetCorners(_lastCorners[0], _lastCorners[1], _lastCorners[2], _lastCorners[3]);
                return;
            }
        }

        // Size from frustum AABB in root space; position centered on look-at (not AABB center —
        // perspective makes those diverge, which mis-placed the rectangle on the diamond).
        float minX = _rootCorners[0].x;
        float maxX = _rootCorners[0].x;
        float minY = _rootCorners[0].y;
        float maxY = _rootCorners[0].y;
        for (int i = 1; i < 4; i++)
        {
            Vector2 p = _rootCorners[i];
            if (p.x < minX) minX = p.x;
            if (p.x > maxX) maxX = p.x;
            if (p.y < minY) minY = p.y;
            if (p.y > maxY) maxY = p.y;
        }

        float halfW = (maxX - minX) * 0.5f;
        float halfH = (maxY - minY) * 0.5f;
        Vector2 bl = new Vector2(centerRoot.x - halfW, centerRoot.y - halfH);
        Vector2 tl = new Vector2(centerRoot.x - halfW, centerRoot.y + halfH);
        Vector2 tr = new Vector2(centerRoot.x + halfW, centerRoot.y + halfH);
        Vector2 br = new Vector2(centerRoot.x + halfW, centerRoot.y - halfH);

        _lastCorners[0] = bl;
        _lastCorners[1] = tl;
        _lastCorners[2] = tr;
        _lastCorners[3] = br;
        _hasLastFrame = true;
        cameraFrame.SetCorners(bl, tl, tr, br);
    }

    /// <summary>
    /// Screen point → ground → MapContent local → root local (via MapContent yaw, not world UI).
    /// </summary>
    private bool TryScreenToRoot(Vector2 screen, Plane ground, out Vector2 rootLocal)
    {
        rootLocal = default;
        Ray ray = worldCamera.ScreenPointToRay(screen);
        if (!ground.Raycast(ray, out float enter))
            return false;

        Vector3 hit = ray.GetPoint(enter);
        Vector2 uv = MinimapProjection.WorldToUv(
            mapBounds.MinX, mapBounds.SizeX, mapBounds.MinZ, mapBounds.SizeZ, hit);
        Vector2 contentLocal = MinimapProjection.UvToLocal(uv, mapContent.rect);
        rootLocal = MapContentLocalToRoot(contentLocal);
        return true;
    }

    /// <summary>
    /// Converts a point in MapContent local space into MinimapView root local space.
    /// Uses parent-local math so Canvas scaler / Overlay world space cannot shift the frame.
    /// </summary>
    private Vector2 MapContentLocalToRoot(Vector2 contentLocal)
    {
        Vector3 rotated = mapContent.localRotation * new Vector3(contentLocal.x, contentLocal.y, 0f);
        return mapContent.anchoredPosition + new Vector2(rotated.x, rotated.y);
    }

    private void RefreshVisionOverlay()
    {
        EnsureVisionOverlay();
        if (visionOverlay == null || mapBounds == null || !mapBounds.IsValid)
            return;

        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        Player local = playerManager != null ? playerManager.GetLocalPlayer() : null;
        VisionGrid vision = local != null ? local.Vision : null;
        if (vision == null)
        {
            if (!_warnedMissingVision)
            {
                Debug.LogWarning("MinimapController: local Vision null; minimap fog idle (full black).", this);
                _warnedMissingVision = true;
            }
            // Fail closed: entire overlay opaque black until vision exists.
            EnsureTexture(1, 1);
            _pixels[0] = new Color(0f, 0f, 0f, 1f);
            _visionTex.SetPixels(_pixels);
            _visionTex.Apply(false);
            visionOverlay.texture = _visionTex;
            visionOverlay.enabled = true;
            return;
        }

        _warnedMissingVision = false;
        int w = vision.Width;
        int h = vision.Height;
        EnsureTexture(w, h);

        for (int z = 0; z < h; z++)
        {
            for (int x = 0; x < w; x++)
            {
                VisionCellState state = vision.GetState(x, z);
                // Unexplored = opaque black; Explored/Visible = clear so placeholder shows.
                bool explored = state == VisionCellState.Explored || state == VisionCellState.Visible;
                _pixels[z * w + x] = explored
                    ? new Color(0f, 0f, 0f, 0f)
                    : new Color(0f, 0f, 0f, 1f);
            }
        }

        _visionTex.SetPixels(_pixels);
        _visionTex.Apply(false);
        visionOverlay.texture = _visionTex;
        visionOverlay.enabled = true;
    }

    private void EnsureTexture(int width, int height)
    {
        if (_visionTex != null && _visionTex.width == width && _visionTex.height == height)
            return;

        if (_visionTex != null)
            Destroy(_visionTex);

        _visionTex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "MinimapVisionOverlay"
        };
        _pixels = new Color[width * height];
    }

    private void EnsureVisionOverlay()
    {
        if (mapContent == null) return;

        if (visionOverlay == null)
        {
            Transform existing = mapContent.Find("VisionOverlay");
            if (existing != null)
                visionOverlay = existing.GetComponent<RawImage>();
        }

        if (visionOverlay == null)
        {
            var go = new GameObject("VisionOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(mapContent, false);
            visionOverlay = go.GetComponent<RawImage>();
        }

        RectTransform rt = visionOverlay.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localEulerAngles = Vector3.zero;
        // Above Background, below CameraFrame (frame lives on root).
        rt.SetSiblingIndex(Mathf.Min(1, mapContent.childCount - 1));

        visionOverlay.raycastTarget = false;
        visionOverlay.color = Color.white;
    }

    private void EnsureDotsGraphic()
    {
        if (mapContent == null) return;

        if (dotsGraphic == null)
        {
            Transform existing = mapContent.Find("Dots");
            if (existing != null)
                dotsGraphic = existing.GetComponent<MinimapDotsGraphic>();
        }

        if (dotsGraphic == null)
        {
            var go = new GameObject("Dots", typeof(RectTransform), typeof(CanvasRenderer), typeof(MinimapDotsGraphic));
            go.transform.SetParent(mapContent, false);
            dotsGraphic = go.GetComponent<MinimapDotsGraphic>();
        }

        RectTransform rt = dotsGraphic.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localEulerAngles = Vector3.zero;
        rt.localScale = Vector3.one;
        // Directly after VisionOverlay so blips draw above the fog overlay.
        int overlayIndex = visionOverlay != null ? visionOverlay.rectTransform.GetSiblingIndex() : 0;
        rt.SetSiblingIndex(Mathf.Min(overlayIndex + 1, mapContent.childCount - 1));

        dotsGraphic.raycastTarget = false;
        dotsGraphic.color = Color.white;
    }

    private void RebuildResourceColorMap()
    {
        _resourceColorMap.Clear();
        if (resourceColors == null) return;
        for (int i = 0; i < resourceColors.Count; i++)
            _resourceColorMap[resourceColors[i].type] = resourceColors[i].color;
    }

    private void RefreshDots()
    {
        EnsureDotsGraphic();
        if (dotsGraphic == null || mapBounds == null || !mapBounds.IsValid || mapContent == null)
            return;

        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        Player local = playerManager != null ? playerManager.GetLocalPlayer() : null;

        if (_resourceColorMap.Count == 0)
            RebuildResourceColorMap();

        // Resource nodes are not in UnitRegistry; re-scan once per vision tick (MVP).
        _resources.Clear();
        _resources.AddRange(FindObjectsByType<Resource>(FindObjectsSortMode.None));

        // The shared palette owns the neutral color; the serialized field is only a fallback.
        PlayerColorPaletteSO palette = playerManager != null ? playerManager.ColorPalette : null;
        Color neutral = palette != null ? palette.GetNeutralColor(neutralColor) : neutralColor;

        _collector.Collect(
            playerManager, local, mapBounds, mapContent.rect, _ghosts,
            localFallbackColor, enemyFallbackColor, neutral, _resourceColorMap,
            unitHalfSize, buildingHalfSize, resourceHalfSize, _resources, _dots);
        dotsGraphic.SetDots(_dots);
    }

    private void EnsureCameraFrameUnderRoot()
    {
        if (cameraFrame == null || _root == null) return;

        RectTransform frt = cameraFrame.rectTransform;
        if (frt.parent != _root)
        {
            frt.SetParent(_root, false);
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            frt.localEulerAngles = Vector3.zero;
            frt.anchoredPosition = Vector2.zero;
            frt.localScale = Vector3.one;
        }

        frt.SetAsLastSibling();
    }

    private void ApplyMapContentLayout()
    {
        if (mapContent == null || _root == null) return;
        mapContent.localEulerAngles = new Vector3(0f, 0f, mapYaw);
        Vector2 rootSize = _root.rect.size;
        if (rootSize.x <= 0f || rootSize.y <= 0f) return;
        float side = Mathf.Min(rootSize.x, rootSize.y) / Mathf.Sqrt(2f);
        mapContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, side);
        mapContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, side);
        mapContent.anchoredPosition = Vector2.zero;
    }

    private bool EnsureRefs()
    {
        if (mapBounds != null && mapBounds.IsValid
            && cameraController != null
            && worldCamera != null
            && mapContent != null)
            return true;

        if (!_warnedMissing)
        {
            Debug.LogWarning("MinimapController: missing MapBounds, camera, controller, or MapContent.", this);
            _warnedMissing = true;
        }
        return false;
    }
}
