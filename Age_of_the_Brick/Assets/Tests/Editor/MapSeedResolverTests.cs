using AgeOfTheBrick.MapGeneration;
using NUnit.Framework;

public class MapSeedResolverTests
{
    [Test]
    public void Resolve_Empty_UsesRandomSource()
    {
        int seed = MapSeedResolver.Resolve("", () => 777, out bool usedRandom);
        Assert.AreEqual(777, seed);
        Assert.IsTrue(usedRandom);
    }

    [Test]
    public void Resolve_WhitespaceOrNull_UsesRandomSource()
    {
        Assert.AreEqual(5, MapSeedResolver.Resolve("   ", () => 5, out bool a));
        Assert.IsTrue(a);
        Assert.AreEqual(6, MapSeedResolver.Resolve(null, () => 6, out bool b));
        Assert.IsTrue(b);
    }

    [Test]
    public void Resolve_Integer_ParsesIt()
    {
        Assert.AreEqual(123, MapSeedResolver.Resolve("123", () => 1, out bool usedRandom));
        Assert.IsFalse(usedRandom);
        Assert.AreEqual(-5, MapSeedResolver.Resolve(" -5 ", () => 1, out _));
    }

    [Test]
    public void Resolve_Text_IsStableAndDistinct()
    {
        int a1 = MapSeedResolver.Resolve("lion", () => 1, out bool usedRandom);
        int a2 = MapSeedResolver.Resolve("lion", () => 2, out _);
        int b = MapSeedResolver.Resolve("lioN", () => 1, out _);
        Assert.IsFalse(usedRandom);
        Assert.AreEqual(a1, a2);
        Assert.AreNotEqual(a1, b);
    }
}