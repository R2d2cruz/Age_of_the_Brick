using NUnit.Framework;
using UnityEngine;

public class EraDictionaryLookupTests
{
    [Test]
    public void TryGetForEra_ExactKey_ReturnsExact()
    {
        var dict = new UnitStatsPerEraDictionary();
        var era0 = new EraStats { health = 10 };
        var era2 = new EraStats { health = 20 };
        dict.Set(0, era0);
        dict.Set(2, era2);

        Assert.IsTrue(dict.TryGetForEra(2, out EraStats found, out int resolved));
        Assert.AreSame(era2, found);
        Assert.AreEqual(2, resolved);
    }

    [Test]
    public void TryGetForEra_MissingKey_PicksNearestPreferringLowerOnTie()
    {
        var dict = new UnitStatsPerEraDictionary();
        var era0 = new EraStats { health = 10 };
        var era2 = new EraStats { health = 20 };
        dict.Set(0, era0);
        dict.Set(2, era2);

        // Era 1 is equidistant from 0 and 2; scan low→high keeps the lower key.
        Assert.IsTrue(dict.TryGetForEra(1, out EraStats found, out int resolved));
        Assert.AreSame(era0, found);
        Assert.AreEqual(0, resolved);
    }

    [Test]
    public void TryGetForEra_MissingKey_PicksCloserHigherWhenNearer()
    {
        var dict = new PrefabPerEraDictionary();
        var low = new GameObject("era0");
        var high = new GameObject("era3");
        dict.Set(0, low);
        dict.Set(3, high);

        Assert.IsTrue(dict.TryGetForEra(2, out GameObject found, out int resolved));
        Assert.AreSame(high, found);
        Assert.AreEqual(3, resolved);

        Object.DestroyImmediate(low);
        Object.DestroyImmediate(high);
    }

    [Test]
    public void TryGetForEra_Empty_ReturnsFalse()
    {
        var dict = new BuildingStatsPerEraDictionary();
        Assert.IsFalse(dict.TryGetForEra(0, out EraStatsBuilding _));
    }
}
