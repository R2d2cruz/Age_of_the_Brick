using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class MinimapBuildingGhostStoreTests
{
    [Test]
    public void Upsert_ThenFogged_Destroy_GhostRemains()
    {
        var store = new MinimapBuildingGhostStore();
        store.Upsert(10, new Vector3(1, 0, 2), ownerPlayerId: 2);
        store.PruneWhenVisibleEmpty(_ => false, new HashSet<int>());
        Assert.AreEqual(1, store.Ghosts.Count);
    }

    [Test]
    public void ReVisibleEmpty_RemovesGhost()
    {
        var store = new MinimapBuildingGhostStore();
        store.Upsert(10, new Vector3(1, 0, 2), 2);
        store.PruneWhenVisibleEmpty(_ => true, new HashSet<int>());
        Assert.AreEqual(0, store.Ghosts.Count);
    }

    [Test]
    public void ReVisibleAlive_KeepsGhostSyncedViaUpsert()
    {
        var store = new MinimapBuildingGhostStore();
        store.Upsert(10, new Vector3(1, 0, 2), 2);
        store.Upsert(10, new Vector3(5, 0, 6), 2);
        store.PruneWhenVisibleEmpty(_ => true, new HashSet<int> { 10 });
        Assert.AreEqual(1, store.Ghosts.Count);
        Assert.AreEqual(5f, store.Ghosts[0].WorldPos.x, 0.01f);
    }
}