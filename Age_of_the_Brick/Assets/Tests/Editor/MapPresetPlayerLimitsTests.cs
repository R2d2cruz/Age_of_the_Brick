using NUnit.Framework;

public class MapPresetPlayerLimitsTests
{
    [Test]
    public void ResolveMaxPlayers_ClampsBelowTwoToTwo()
    {
        var def = new MapPresetDefinition { maxPlayers = 0 };
        Assert.AreEqual(2, def.ResolveMaxPlayers());
    }

    [Test]
    public void ResolveMaxPlayers_ClampsAboveEightToEight()
    {
        var def = new MapPresetDefinition { maxPlayers = 99 };
        Assert.AreEqual(8, def.ResolveMaxPlayers());
    }

    [Test]
    public void ClampPlayerCount_HonorsSmallCapOfTwo()
    {
        Assert.AreEqual(2, MapPresetPlayerLimits.ClampPlayerCount(5, 2));
        Assert.AreEqual(2, MapPresetPlayerLimits.ClampPlayerCount(2, 2));
    }

    [Test]
    public void FitsPlayerCap_RejectsOverCap()
    {
        Assert.IsFalse(MapPresetPlayerLimits.FitsPlayerCap(3, 2));
        Assert.IsTrue(MapPresetPlayerLimits.FitsPlayerCap(2, 2));
        Assert.IsTrue(MapPresetPlayerLimits.FitsPlayerCap(8, 8));
        Assert.IsFalse(MapPresetPlayerLimits.FitsPlayerCap(1, 8));
    }
}