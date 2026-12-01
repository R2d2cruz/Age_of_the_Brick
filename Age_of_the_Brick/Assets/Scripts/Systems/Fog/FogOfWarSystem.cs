using UnityEngine;

/// <summary>
/// Hides enemy units/buildings from the local player when outside Visible vision cells.
/// </summary>
public class FogOfWarSystem : MonoBehaviour
{
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private VisionSystem visionSystem;

    bool _warnedMissingVision;
    int _subscribedLocalId = int.MinValue;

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

    void HandleLocalPlayerChanged(Player _)
    {
        // Force full re-evaluation next vision tick; clear fail-open warn if vision appears.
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

        foreach (Player other in playerManager.GetAllPlayers())
        {
            if (other == null || other.playerId == localId)
                continue;
            UnitRegistry registry = other.Registry;
            if (registry == null)
                continue;

            var units = registry.allUnits;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (u == null || u.state != SelectableState.Alive)
                    continue;
                ApplyEnemy(u, localId, vision);
            }

            var buildings = registry.allBuildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || b.state != SelectableState.Alive)
                    continue;
                ApplyEnemy(b, localId, vision);
            }
        }

        if (SelectionHandler.Instance != null)
            SelectionHandler.Instance.PruneFogHiddenSelection();
    }

    static void ApplyEnemy(Selectable selectable, int localId, VisionGrid vision)
    {
        if (!selectable.IsEnemyTo(localId))
            return;

        FogVisibility fog = selectable.GetComponent<FogVisibility>();
        if (fog == null)
            fog = selectable.gameObject.AddComponent<FogVisibility>();

        bool revealed = vision.IsVisible(selectable.transform.position);
        fog.SetRevealedToLocal(revealed);
    }
}