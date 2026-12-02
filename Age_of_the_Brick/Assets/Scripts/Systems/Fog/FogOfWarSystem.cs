using UnityEngine;

/// <summary>
/// Hides enemy units/buildings from the local player when outside Visible vision cells.
/// </summary>
public class FogOfWarSystem : MonoBehaviour
{
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private VisionSystem visionSystem;

    bool _warnedMissingVision;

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
        RefreshFog();
    }

    void HandleLocalPlayerChanged(Player _)
    {
        _warnedMissingVision = false;
        RefreshFog();
    }

    void HandleAfterVisionTick()
    {
        RefreshFog();
    }

    void RefreshFog()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (playerManager == null)
            return;

        Player local = playerManager.GetLocalPlayer();
        if (local == null)
            return;

        VisionGrid vision = local.Vision;
        if (vision == null)
        {
            if (!_warnedMissingVision)
            {
                Debug.LogWarning("[FogOfWarSystem] Local player Vision is null; fail-open (not hiding enemies).");
                _warnedMissingVision = true;
            }
            return;
        }

        _warnedMissingVision = false;
        int localId = local.playerId;

        foreach (Player player in playerManager.GetAllPlayers())
        {
            if (player == null)
                continue;
            UnitRegistry registry = player.Registry;
            if (registry == null)
                continue;

            var units = registry.allUnits;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (u == null || u.state != SelectableState.Alive)
                    continue;
                ApplyFogToSelectable(u, localId, vision);
            }

            var buildings = registry.allBuildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || b.state != SelectableState.Alive)
                    continue;
                ApplyFogToSelectable(b, localId, vision);
            }
        }

        if (SelectionHandler.Instance != null)
            SelectionHandler.Instance.PruneFogHiddenSelection();
    }

    static void ApplyFogToSelectable(Selectable selectable, int localId, VisionGrid vision)
    {
        if (selectable.IsEnemyTo(localId))
        {
            FogVisibility fog = selectable.GetComponent<FogVisibility>();
            if (fog == null)
                fog = selectable.gameObject.AddComponent<FogVisibility>();

            bool revealed = vision.IsVisible(selectable.transform.position);
            fog.SetRevealedToLocal(revealed);
            return;
        }

        FogVisibility existing = selectable.GetComponent<FogVisibility>();
        if (existing != null)
            existing.SetRevealedToLocal(true);
    }
}