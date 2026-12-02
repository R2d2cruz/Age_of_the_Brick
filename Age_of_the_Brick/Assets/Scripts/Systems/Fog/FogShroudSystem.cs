using UnityEngine;

/// <summary>
/// Uploads local VisionGrid to a shroud texture and aligns a transparent plane to MapBounds.
/// </summary>
public class FogShroudSystem : MonoBehaviour
{
    [SerializeField] private MapBounds mapBounds;
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private VisionSystem visionSystem;
    [SerializeField] private MeshRenderer shroudRenderer;
    [SerializeField] private float heightOffset = 0.1f;

    Texture2D _visionTex;
    Color[] _pixels;
    MaterialPropertyBlock _block;
    bool _warnedMissingVision;
    bool _loggedBoundsError;
    static readonly int VisionTexId = Shader.PropertyToID("_VisionTex");
    static readonly int MapMinSizeId = Shader.PropertyToID("_MapMinSize");

    void Awake()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
    }

    void OnEnable()
    {
        if (visionSystem == null)
            visionSystem = FindFirstObjectByType<VisionSystem>();
        if (visionSystem != null)
            visionSystem.OnAfterVisionTick += HandleAfterVisionTick;
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (playerManager != null)
            playerManager.OnLocalPlayerChanged += HandleLocalPlayerChanged;
    }

    void OnDisable()
    {
        if (visionSystem != null)
            visionSystem.OnAfterVisionTick -= HandleAfterVisionTick;
        if (playerManager != null)
            playerManager.OnLocalPlayerChanged -= HandleLocalPlayerChanged;
    }

    void Start()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (visionSystem == null)
            visionSystem = FindFirstObjectByType<VisionSystem>();
        AlignPlane();
        RefreshShroud();
    }

    void HandleLocalPlayerChanged(Player _)
    {
        _warnedMissingVision = false;
        RefreshShroud();
    }

    void HandleAfterVisionTick() => RefreshShroud();

    void AlignPlane()
    {
        if (mapBounds == null || !mapBounds.IsValid || shroudRenderer == null)
            return;

        Transform t = shroudRenderer.transform;
        // Unity default Plane mesh is 10x10 on XZ; scale accordingly.
        t.position = new Vector3(mapBounds.Center.x, mapBounds.Center.y + heightOffset, mapBounds.Center.z);
        t.rotation = Quaternion.Euler(0f, 0f, 0f);
        t.localScale = new Vector3(mapBounds.SizeX / 10f, 1f, mapBounds.SizeZ / 10f);

        Collider col = shroudRenderer.GetComponent<Collider>();
        if (col != null)
            col.enabled = false;
    }

    void RefreshShroud()
    {
        if (mapBounds == null || !mapBounds.IsValid)
        {
            if (!_loggedBoundsError)
            {
                Debug.LogError("[FogShroudSystem] MapBounds missing or invalid; shroud idle.");
                _loggedBoundsError = true;
            }
            SetPlaneActive(false);
            return;
        }

        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        Player local = playerManager != null ? playerManager.GetLocalPlayer() : null;
        VisionGrid vision = local != null ? local.Vision : null;
        if (vision == null)
        {
            if (!_warnedMissingVision)
            {
                Debug.LogWarning("[FogShroudSystem] Local Vision null; shroud disabled.");
                _warnedMissingVision = true;
            }
            SetPlaneActive(false);
            return;
        }

        _warnedMissingVision = false;
        AlignPlane();
        EnsureTexture(vision.Width, vision.Height);

        int w = vision.Width;
        int h = vision.Height;
        for (int z = 0; z < h; z++)
        {
            for (int x = 0; x < w; x++)
            {
                // Texture v grows up; cell z=0 at bottom of map → uv.y = z
                _pixels[z * w + x] = VisionFogTextureEncoder.Encode(vision.GetState(x, z));
            }
        }

        _visionTex.SetPixels(_pixels);
        _visionTex.Apply(false);

        if (shroudRenderer != null)
        {
            ApplyTexture();
            SetPlaneActive(true);
        }
    }

    void ApplyTexture()
    {
        if (_block == null)
            _block = new MaterialPropertyBlock();
        shroudRenderer.GetPropertyBlock(_block);
        _block.SetTexture(VisionTexId, _visionTex);
        // World XZ → texture UV; avoids Unity Plane mesh UV mirroring the hole to (-x, -z).
        if (mapBounds != null && mapBounds.IsValid)
        {
            _block.SetVector(
                MapMinSizeId,
                new Vector4(mapBounds.MinX, mapBounds.MinZ, mapBounds.SizeX, mapBounds.SizeZ));
        }
        shroudRenderer.SetPropertyBlock(_block);
    }

    void EnsureTexture(int width, int height)
    {
        if (_visionTex != null && _visionTex.width == width && _visionTex.height == height)
            return;

        if (_visionTex != null)
            Destroy(_visionTex);

        _visionTex = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        _visionTex.filterMode = FilterMode.Bilinear;
        _visionTex.wrapMode = TextureWrapMode.Clamp;
        _visionTex.name = "VisionFogTex";
        _pixels = new Color[width * height];
    }

    void SetPlaneActive(bool active)
    {
        if (shroudRenderer != null)
            shroudRenderer.enabled = active;
    }

    void OnDestroy()
    {
        if (_visionTex != null)
            Destroy(_visionTex);
    }
}