using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Orchestrates per-player vision grid updates from unit/building visionRange.
/// </summary>
public class VisionSystem : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private MapBounds mapBounds;
    [SerializeField] private PlayerManager playerManager;

    [Header("Grid")]
    [SerializeField] private float cellSize = 2f;
    [SerializeField] private float tickInterval = 0.2f;

    [Header("Allies")]
    [Tooltip("When teams exist, stamp ally providers into each player's grid. Currently a no-op.")]
    [SerializeField] private bool shareVisionWithAllies = false;

    [Header("Debug Gizmos")]
    [SerializeField] private bool drawVisionGizmos = true;
    [SerializeField] private bool drawProviderRadii = false;
    [SerializeField] private Color visibleColor = new Color(0.2f, 1f, 0.2f, 0.35f);
    [SerializeField] private Color exploredColor = new Color(0.5f, 0.5f, 0.5f, 0.2f);

    float _timer;
    bool _loggedBoundsError;
    bool _initialized;

    void Start()
    {
        TryInitializeGrids();
    }

    void Update()
    {
        if (!_initialized)
            TryInitializeGrids();
        if (!_initialized)
            return;

        _timer += Time.deltaTime;
        if (_timer < tickInterval)
            return;
        _timer = 0f;
        TickVision();
    }

    void TryInitializeGrids()
    {
        if (mapBounds == null || !mapBounds.IsValid)
        {
            if (!_loggedBoundsError)
            {
                Debug.LogError("[VisionSystem] MapBounds missing or invalid; vision idle.");
                _loggedBoundsError = true;
            }
            return;
        }

        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (playerManager == null)
            return;

        IEnumerable<Player> all = playerManager.GetAllPlayers();
        if (all == null)
            return;

        bool any = false;
        foreach (Player p in all)
        {
            if (p == null) continue;
            any = true;
            var grid = new VisionGrid(
                mapBounds.MinX,
                mapBounds.MinZ,
                mapBounds.SizeX,
                mapBounds.SizeZ,
                cellSize);
            p.AssignVisionGrid(grid);
        }

        _initialized = any;
    }

    void TickVision()
    {
        foreach (Player player in playerManager.GetAllPlayers())
        {
            if (player == null || player.Vision == null)
                continue;

            VisionGrid grid = player.Vision;
            grid.BeginVisibilityPass();
            StampProviders(grid, player);

            // shareVisionWithAllies: reserved. No teams API yet — intentionally no-op.
            if (shareVisionWithAllies)
            {
                // Future: for each ally of player, StampProviders(grid, ally);
            }
        }
    }

    static void StampProviders(VisionGrid grid, Player owner)
    {
        UnitRegistry registry = owner.Registry;
        if (registry == null) return;

        List<Unit> units = registry.allUnits;
        for (int i = 0; i < units.Count; i++)
        {
            Unit u = units[i];
            if (u == null || u.state != SelectableState.Alive)
                continue;
            if (u.currentStats == null || u.currentStats.visionRange <= 0)
                continue;
            grid.StampCircle(u.transform.position, u.currentStats.visionRange);
        }

        List<Building> buildings = registry.allBuildings;
        for (int i = 0; i < buildings.Count; i++)
        {
            Building b = buildings[i];
            if (b == null || !b.IsFullyBuilt)
                continue;
            if (b.currentStats == null || b.currentStats.visionRange <= 0)
                continue;
            grid.StampCircle(b.transform.position, b.currentStats.visionRange);
        }
    }

    // Gizmos filled in Task 5
}