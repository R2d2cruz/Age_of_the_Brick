using System.Collections.Generic;
using NUnit.Framework;

public class MatchConfigValidationTests
{
    [Test]
    public void CreateDefault_IsValid_LocalHumanThreeSlots()
    {
        MatchConfig cfg = MatchConfig.CreateDefault();
        Assert.IsTrue(cfg.TryValidate(out string err), err);
        Assert.AreEqual(3, cfg.slots.Count);
        Assert.AreEqual(1, cfg.slots[0].playerId);
        Assert.AreEqual(PlayerControllerType.Human, cfg.slots[0].controller);
        Assert.AreEqual(MapPresetId.Standard, cfg.mapPresetId);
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
}