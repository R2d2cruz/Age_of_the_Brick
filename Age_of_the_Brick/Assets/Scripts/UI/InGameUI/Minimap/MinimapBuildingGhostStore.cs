using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Last-known enemy building positions for the minimap when fog hides the live building.
/// </summary>
public sealed class MinimapBuildingGhostStore
{
    public struct Ghost
    {
        public int BuildingInstanceId;
        public Vector3 WorldPos;
        public int OwnerPlayerId;
    }

    readonly Dictionary<int, Ghost> _ghosts = new Dictionary<int, Ghost>();
    readonly List<Ghost> _list = new List<Ghost>();

    /// <summary>Current ghosts in arbitrary dictionary order.</summary>
    public IReadOnlyList<Ghost> Ghosts => _list;

    /// <summary>Records or updates a ghost while the building is visible.</summary>
    public void Upsert(int id, Vector3 worldPos, int ownerPlayerId)
    {
        _ghosts[id] = new Ghost
        {
            BuildingInstanceId = id,
            WorldPos = worldPos,
            OwnerPlayerId = ownerPlayerId
        };
        RebuildList();
    }

    /// <summary>
    /// After processing visible buildings, drops ghosts whose last-known cell is visible
    /// but the building is no longer alive there.
    /// </summary>
    public void PruneWhenVisibleEmpty(Func<Vector3, bool> isVisible, ISet<int> aliveVisibleBuildingIds)
    {
        var remove = new List<int>();
        foreach (var kv in _ghosts)
        {
            if (!isVisible(kv.Value.WorldPos))
                continue;
            if (!aliveVisibleBuildingIds.Contains(kv.Key))
                remove.Add(kv.Key);
        }

        for (int i = 0; i < remove.Count; i++)
            _ghosts.Remove(remove[i]);

        if (remove.Count > 0)
            RebuildList();
    }

    void RebuildList()
    {
        _list.Clear();
        foreach (var g in _ghosts.Values)
            _list.Add(g);
    }
}