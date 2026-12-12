using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class MatchConfigValidationTests
{
    static CivilizationCatalogSO MakeCatalog(params CivilizationSO[] civs)
    {
        var catalog = ScriptableObject.CreateInstance<CivilizationCatalogSO>();
        catalog.civilizations = new List<CivilizationSO>(civs);
        return catalog;
    }

    static CivilizationSO MakeCiv(string id, string displayName, int maxPlayersSharing)
    {
        var civ = ScriptableObject.CreateInstance<CivilizationSO>();
        civ.id = id;
        civ.displayName = displayName;
        civ.maxPlayersSharing = maxPlayersSharing;
        return civ;
    }

    [Test]
    public void CreateDefault_IsValid_LocalHumanThreeSlots()
    {
        MatchConfig cfg = MatchConfig.CreateDefault();
        Assert.IsTrue(cfg.TryValidate(out string err), err);
        Assert.AreEqual(3, cfg.slots.Count);
        Assert.AreEqual(1, cfg.slots[0].playerId);
        Assert.AreEqual(PlayerControllerType.Human, cfg.slots[0].controller);
        Assert.AreEqual(MapPresetId.Standard, cfg.mapPresetId);
        Assert.AreEqual("default", cfg.slots[0].civilizationId);
        Assert.AreEqual("default", cfg.slots[1].civilizationId);
        Assert.AreEqual("default", cfg.slots[2].civilizationId);
    }

    [Test]
    public void CreateDefault_WithSlotCountTwo_IsValidSmallShape()
    {
        MatchConfig cfg = MatchConfig.CreateDefault(2, MapPresetId.Small);
        Assert.IsTrue(cfg.TryValidate(out string err), err);
        Assert.AreEqual(2, cfg.slots.Count);
        Assert.AreEqual(MapPresetId.Small, cfg.mapPresetId);
        Assert.AreEqual(PlayerControllerType.Human, cfg.slots[0].controller);
        Assert.AreEqual(PlayerControllerType.AI, cfg.slots[1].controller);
    }

    [TestCase(1)]
    [TestCase(0)]
    [TestCase(-5)]
    public void CreateDefault_ClampsSlotCountBelowTwo(int requested)
    {
        MatchConfig cfg = MatchConfig.CreateDefault(requested, MapPresetId.Small);
        Assert.AreEqual(2, cfg.slots.Count);
        Assert.IsTrue(cfg.TryValidate(out string err), err);
    }

    [Test]
    public void TrimToPlayerCap_RemovesTailSlotsAndStaysValid()
    {
        MatchConfig cfg = MatchConfig.CreateDefault(5, MapPresetId.Small);
        Assert.IsTrue(cfg.TrimToPlayerCap(2));
        Assert.AreEqual(2, cfg.slots.Count);
        Assert.IsTrue(cfg.TryValidate(out string err), err);
    }

    [Test]
    public void TrimToPlayerCap_WithinCap_ReturnsFalse()
    {
        MatchConfig cfg = MatchConfig.CreateDefault(3);
        Assert.IsFalse(cfg.TrimToPlayerCap(8));
        Assert.AreEqual(3, cfg.slots.Count);
    }

    [Test]
    public void CreateDefault_ClampsSlotCountAboveEight()
    {
        MatchConfig cfg = MatchConfig.CreateDefault(99, MapPresetId.Standard);
        Assert.AreEqual(8, cfg.slots.Count);
        Assert.IsTrue(cfg.TryValidate(out _));
    }

    [Test]
    public void TryValidate_Rejects_Slot1Ai()
    {
        MatchConfig cfg = MatchConfig.CreateDefault();
        cfg.slots[0].controller = PlayerControllerType.AI;
        Assert.IsFalse(cfg.TryValidate(out _));
    }

    [Test]
    public void TryValidate_Rejects_DuplicateColors()
    {
        MatchConfig cfg = MatchConfig.CreateDefault();
        cfg.slots[1].colorIndex = cfg.slots[0].colorIndex;
        Assert.IsFalse(cfg.TryValidate(out _));
    }

    [Test]
    public void TryValidate_Rejects_CountOne()
    {
        var cfg = new MatchConfig
        {
            mapPresetId = MapPresetId.Standard,
            slots = new List<PlayerSlotConfig>
            {
                new PlayerSlotConfig { playerId = 1, controller = PlayerControllerType.Human, colorIndex = 0 }
            }
        };
        Assert.IsFalse(cfg.TryValidate(out _));
    }

    [Test]
    public void TryValidate_WithCatalog_AcceptsUnderCap()
    {
        var civ = MakeCiv("default", "Default", 8);
        var catalog = MakeCatalog(civ);
        MatchConfig cfg = MatchConfig.CreateDefault();
        Assert.IsTrue(cfg.TryValidate(catalog, out string err), err);
    }

    [Test]
    public void TryValidate_WithCatalog_RejectsOverCap()
    {
        var civ = MakeCiv("default", "Default", 2);
        var catalog = MakeCatalog(civ);
        MatchConfig cfg = MatchConfig.CreateDefault();
        Assert.IsFalse(cfg.TryValidate(catalog, out string err));
        Assert.IsTrue(err.Contains("2/2") || err.Contains("3/2"), err);
    }

    [Test]
    public void TryValidate_WithCatalog_RejectsUnknownId()
    {
        var civ = MakeCiv("default", "Default", 8);
        var catalog = MakeCatalog(civ);
        MatchConfig cfg = MatchConfig.CreateDefault();
        cfg.slots[1].civilizationId = "nope";
        Assert.IsFalse(cfg.TryValidate(catalog, out string err));
        Assert.IsTrue(err.Contains("Unknown"), err);
    }

    [Test]
    public void BuildCivilizationCapWarning_ReportsOverCap()
    {
        var civ = MakeCiv("falcons", "Black Falcons", 2);
        var catalog = MakeCatalog(civ);
        var slots = new List<PlayerSlotConfig>
        {
            new PlayerSlotConfig { playerId = 1, civilizationId = "falcons" },
            new PlayerSlotConfig { playerId = 2, civilizationId = "falcons" },
            new PlayerSlotConfig { playerId = 3, civilizationId = "falcons" }
        };
        string warning = MatchConfig.BuildCivilizationCapWarning(slots, catalog);
        Assert.AreEqual("Black Falcons: 3/2", warning);
    }
}
