using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gathers minimap blips (units, buildings, enemy building ghosts, resources) in MapContent local space.
/// Reads vision / fog state only; never writes it.
/// </summary>
public sealed class MinimapDotCollector
{
    readonly HashSet<int> _aliveVisibleEnemyBuildings = new HashSet<int>();
    readonly System.Func<Vector3, bool> _isVisible;
    Player _local;

    public MinimapDotCollector()
    {
        _isVisible = IsVisibleToLocal;
    }

    /// <summary>
    /// Clears <paramref name="into"/> and fills it with the current minimap dots.
    /// </summary>
    /// <param name="neutralColor">Minimap color for selectables with <c>ownerPlayerId == 0</c>.</param>
    /// <param name="resourcesCache">Resource nodes to draw; the caller refreshes it. Refilled here when empty.</param>
    public void Collect(
        PlayerManager players,
        Player local,
        MapBounds bounds,
        Rect mapContentRect,
        MinimapBuildingGhostStore ghosts,
        Color localFallback,
        Color enemyFallback,
        Color neutralColor,
        IReadOnlyDictionary<ResourceType, Color> resourceColors,
        float unitHalf,
        float buildingHalf,
        float resourceHalf,
        List<Resource> resourcesCache,
        List<MinimapDot> into)
    {
        into.Clear();
        if (local == null || bounds == null || !bounds.IsValid || players == null || ghosts == null)
            return;

        _local = local;
        _aliveVisibleEnemyBuildings.Clear();

        List<Player> all = players.GetAllPlayers();
        for (int i = 0; i < all.Count; i++)
        {
            Player p = all[i];
            if (p == null) continue;

            bool isLocal = p.playerId == local.playerId;
            Color playerCol = PlayerMinimapColor.FromMaterial(
                p.playerMaterial, isLocal ? localFallback : enemyFallback);

            List<Unit> units = p.Registry.allUnits;
            for (int u = 0; u < units.Count; u++)
            {
                Unit unit = units[u];
                if (unit == null) continue;
                if (!isLocal && !IsRevealed(unit))
                    continue;
                Color col = unit.ownerPlayerId == 0 ? neutralColor : playerCol;
                TryAdd(bounds, mapContentRect, unit.transform.position, col, unitHalf, into);
            }

            List<Building> buildings = p.Registry.GetBuildings();
            for (int b = 0; b < buildings.Count; b++)
            {
                Building building = buildings[b];
                if (building == null) continue;

                Vector3 pos = building.transform.position;
                Color col = building.ownerPlayerId == 0 ? neutralColor : playerCol;
                if (isLocal)
                {
                    TryAdd(bounds, mapContentRect, pos, col, buildingHalf, into);
                }
                else if (IsRevealed(building))
                {
                    int id = building.GetInstanceID();
                    TryAdd(bounds, mapContentRect, pos, col, buildingHalf, into);
                    ghosts.Upsert(id, pos, p.playerId);
                    _aliveVisibleEnemyBuildings.Add(id);
                }
            }
        }

        ghosts.PruneWhenVisibleEmpty(_isVisible, _aliveVisibleEnemyBuildings);

        IReadOnlyList<MinimapBuildingGhostStore.Ghost> ghostList = ghosts.Ghosts;
        for (int g = 0; g < ghostList.Count; g++)
        {
            MinimapBuildingGhostStore.Ghost ghost = ghostList[g];
            if (_aliveVisibleEnemyBuildings.Contains(ghost.BuildingInstanceId))
                continue;

            Player owner = players.GetPlayer(ghost.OwnerPlayerId);
            Color col = owner != null
                ? PlayerMinimapColor.FromMaterial(owner.playerMaterial, enemyFallback)
                : enemyFallback;
            TryAdd(bounds, mapContentRect, ghost.WorldPos, col, buildingHalf, into);
        }

        if (resourcesCache != null && local.Vision != null)
        {
            if (resourcesCache.Count == 0)
                resourcesCache.AddRange(Object.FindObjectsByType<Resource>(FindObjectsSortMode.None));

            for (int r = 0; r < resourcesCache.Count; r++)
            {
                Resource res = resourcesCache[r];
                // Unity null check also covers destroyed (depleted) nodes.
                if (res == null || !res.gameObject.activeInHierarchy || res.GetQuantity() <= 0)
                    continue;

                Vector3 pos = res.transform.position;
                if (!local.Vision.IsExplored(pos))
                    continue;

                Color rc = neutralColor;
                if (resourceColors != null && resourceColors.TryGetValue(res.Type, out Color mapped))
                    rc = mapped;
                TryAdd(bounds, mapContentRect, pos, rc, resourceHalf, into);
            }
        }

        _local = null;
    }

    bool IsVisibleToLocal(Vector3 pos)
    {
        return _local != null && _local.Vision != null && _local.Vision.IsVisible(pos);
    }

    bool IsRevealed(Selectable s)
    {
        FogVisibility fog = s.GetComponent<FogVisibility>();
        if (fog != null) return fog.IsRevealedToLocal;
        return IsVisibleToLocal(s.transform.position);
    }

    static void TryAdd(
        MapBounds bounds, Rect rect, Vector3 world, Color color, float half, List<MinimapDot> into)
    {
        Vector2 uv = MinimapProjection.WorldToUv(
            bounds.MinX, bounds.SizeX, bounds.MinZ, bounds.SizeZ, world);
        if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f)
            return;
        into.Add(new MinimapDot(MinimapProjection.UvToLocal(uv, rect), color, half));
    }
}
