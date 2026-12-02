using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Diamond minimap: left-click/drag pans camera; updates approximate viewport frame.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class MinimapController : MonoBehaviour, IPointerDownHandler, IDragHandler, ICanvasRaycastFilter
{
    [SerializeField] private MapBounds mapBounds;
    [SerializeField] private PlayerCameraController cameraController;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private RectTransform mapContent;
    [SerializeField] private MinimapCameraFrameGraphic cameraFrame;
    [SerializeField] private float mapYaw = 45f;
    [SerializeField, Range(0f, 0.2f)] private float frameScreenInset = 0f;

    private RectTransform _root;
    private bool _warnedMissing;
    private bool _hasLastFrame;
    private readonly Vector2[] _lastCorners = new Vector2[4];
    private readonly Vector2[] _screenCorners = new Vector2[4];
    private readonly Vector2[] _frameLocals = new Vector2[4];

    private void Awake()
    {
        _root = transform as RectTransform;
        ApplyMapContentLayout();
    }

    private void OnEnable()
    {
        ApplyMapContentLayout();
    }

    private void OnValidate()
    {
        if (mapContent != null)
            mapContent.localEulerAngles = new Vector3(0f, 0f, mapYaw);
    }

    private void LateUpdate()
    {
        if (!EnsureRefs()) return;
        UpdateCameraFrame();
    }

    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (mapContent == null) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapContent, sp, eventCamera, out Vector2 local))
            return false;
        return MinimapProjection.IsInsideRect(local, mapContent.rect);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        TryPan(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        TryPan(eventData);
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
        if (cameraFrame == null) return;

        float insetX = frameScreenInset * Screen.width;
        float insetY = frameScreenInset * Screen.height;
        _screenCorners[0] = new Vector2(insetX, insetY);
        _screenCorners[1] = new Vector2(insetX, Screen.height - insetY);
        _screenCorners[2] = new Vector2(Screen.width - insetX, Screen.height - insetY);
        _screenCorners[3] = new Vector2(Screen.width - insetX, insetY);

        var ground = new Plane(Vector3.up, Vector3.zero);
        for (int i = 0; i < 4; i++)
        {
            Ray ray = worldCamera.ScreenPointToRay(_screenCorners[i]);
            if (!ground.Raycast(ray, out float enter))
            {
                if (_hasLastFrame)
                    cameraFrame.SetCorners(_lastCorners[0], _lastCorners[1], _lastCorners[2], _lastCorners[3]);
                return;
            }

            Vector3 hit = ray.GetPoint(enter);
            Vector2 uv = MinimapProjection.WorldToUv(
                mapBounds.MinX, mapBounds.SizeX, mapBounds.MinZ, mapBounds.SizeZ, hit);
            _frameLocals[i] = MinimapProjection.UvToLocal(uv, mapContent.rect);
        }

        _lastCorners[0] = _frameLocals[0];
        _lastCorners[1] = _frameLocals[1];
        _lastCorners[2] = _frameLocals[2];
        _lastCorners[3] = _frameLocals[3];
        _hasLastFrame = true;
        cameraFrame.SetCorners(_frameLocals[0], _frameLocals[1], _frameLocals[2], _frameLocals[3]);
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