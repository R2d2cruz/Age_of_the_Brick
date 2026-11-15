using NUnit.Framework;
using UnityEngine;

public class PlayerContentUnlockTests
{
    static UnitStats MakeUnit(
        ContentUnlockMode mode,
        int requiredEra = 0,
        TechSO requiredTech = null)
    {
        var stats = ScriptableObject.CreateInstance<UnitStats>();
        stats.unlockMode = mode;
        stats.requiredEra = requiredEra;
        stats.requiredTech = requiredTech;
        return stats;
    }

    static BuildingStats MakeBuilding(
        ContentUnlockMode mode,
        int requiredEra = 0,
        TechSO requiredTech = null)
    {
        var stats = ScriptableObject.CreateInstance<BuildingStats>();
        stats.unlockMode = mode;
        stats.requiredEra = requiredEra;
        stats.requiredTech = requiredTech;
        return stats;
    }

    static TechSO MakeTech(string name, int requiredEra = 0, bool advancesEra = false)
    {
        var tech = ScriptableObject.CreateInstance<TechSO>();
        tech.techName = name;
        tech.requiredEra = requiredEra;
        tech.advancesEra = advancesEra;
        tech.researchCosts = new ResourceCostDictionary();
        return tech;
    }

    [Test]
    public void IsUnitUnlocked_None_IsUnlocked()
    {
        var player = new Player(0, "Test");
        Assert.IsTrue(player.IsUnitUnlocked(MakeUnit(ContentUnlockMode.None)));
    }

    [Test]
    public void IsBuildingUnlocked_None_IsUnlocked()
    {
        var player = new Player(0, "Test");
        Assert.IsTrue(player.IsBuildingUnlocked(MakeBuilding(ContentUnlockMode.None)));
    }

    [Test]
    public void IsUnitUnlocked_Null_IsLocked()
    {
        var player = new Player(0, "Test");
        Assert.IsFalse(player.IsUnitUnlocked(null));
    }

    [Test]
    public void IsUnitUnlocked_Era_LockedBelow_UnlockedAtAndAbove()
    {
        var player = new Player(0, "Test", startingEra: 0);
        var unit = MakeUnit(ContentUnlockMode.Era, requiredEra: 1);

        Assert.IsFalse(player.IsUnitUnlocked(unit));
        player.SetEra(1);
        Assert.IsTrue(player.IsUnitUnlocked(unit));
        player.SetEra(2);
        Assert.IsTrue(player.IsUnitUnlocked(unit));
    }

    [Test]
    public void IsBuildingUnlocked_Tech_NullReference_IsLocked()
    {
        var player = new Player(0, "Test");
        Assert.IsFalse(player.IsBuildingUnlocked(MakeBuilding(ContentUnlockMode.Tech)));
    }

    [Test]
    public void IsUnitUnlocked_Tech_PendingDoesNotUnlock_ResearchedDoes()
    {
        var player = new Player(0, "Test");
        player.AddResource(ResourceType.TreeBricks, 10);
        var tech = MakeTech("Gate");
        tech.researchCosts.Set(ResourceType.TreeBricks, 1);
        var unit = MakeUnit(ContentUnlockMode.Tech, requiredTech: tech);

        Assert.IsFalse(player.IsUnitUnlocked(unit));
        Assert.IsTrue(player.TryBeginResearch(tech));
        Assert.IsFalse(player.IsUnitUnlocked(unit));
        player.CompleteResearch(tech);
        Assert.IsTrue(player.IsUnitUnlocked(unit));
    }

    [Test]
    public void CompleteResearch_AdvancesEra_WhenAgeTechAndEraMatches()
    {
        var player = new Player(0, "Test", startingEra: 0);
        var age = MakeTech("Age II", requiredEra: 0, advancesEra: true);
        int eraEvents = 0;
        player.OnEraChanged += _ => eraEvents++;

        player.CompleteResearch(age);

        Assert.IsTrue(player.HasResearched(age));
        Assert.AreEqual(1, player.CurrentEra);
        Assert.AreEqual(1, eraEvents);
    }

    [Test]
    public void CompleteResearch_AgeTech_DoesNotResearchOtherTech()
    {
        var player = new Player(0, "Test", startingEra: 0);
        var age = MakeTech("Age II", requiredEra: 0, advancesEra: true);
        var other = MakeTech("Forge", requiredEra: 0, advancesEra: false);

        player.CompleteResearch(age);

        Assert.IsTrue(player.HasResearched(age));
        Assert.IsFalse(player.HasResearched(other));
    }

    [Test]
    public void CompleteResearch_AgeTech_DoesNotAdvance_WhenEraAlreadyMoved()
    {
        var player = new Player(0, "Test", startingEra: 0);
        var ageA = MakeTech("Age A", requiredEra: 0, advancesEra: true);
        var ageB = MakeTech("Age B", requiredEra: 0, advancesEra: true);

        player.CompleteResearch(ageA);
        Assert.AreEqual(1, player.CurrentEra);

        player.CompleteResearch(ageB);
        Assert.IsTrue(player.HasResearched(ageB));
        Assert.AreEqual(1, player.CurrentEra);
    }

    [Test]
    public void CompleteResearch_NonAgeTech_DoesNotChangeEra()
    {
        var player = new Player(0, "Test", startingEra: 0);
        var forge = MakeTech("Forge", requiredEra: 0, advancesEra: false);

        player.CompleteResearch(forge);

        Assert.AreEqual(0, player.CurrentEra);
        Assert.IsTrue(player.HasResearched(forge));
    }

    [Test]
    public void AdvanceEra_Alone_LeavesResearchedSetUnchanged()
    {
        var player = new Player(0, "Test", startingEra: 0);
        var forge = MakeTech("Forge");
        player.CompleteResearch(forge);
        int countBefore = player.ResearchedTechs.Count;

        player.AdvanceEra();

        Assert.AreEqual(1, player.CurrentEra);
        Assert.AreEqual(countBefore, player.ResearchedTechs.Count);
        Assert.IsTrue(player.HasResearched(forge));
    }

    [Test]
    public void TryBeginResearch_RejectsAgeTech_WhenEraDoesNotMatch()
    {
        var player = new Player(0, "Test", startingEra: 0);
        player.AddResource(ResourceType.TreeBricks, 10);
        var age = MakeTech("Age III", requiredEra: 1, advancesEra: true);
        age.researchCosts.Set(ResourceType.TreeBricks, 1);

        Assert.IsFalse(player.TryBeginResearch(age));
        Assert.AreEqual(10, player.GetResourceAmount(ResourceType.TreeBricks));
    }

    [Test]
    public void TryBeginResearch_AcceptsNonAgeTech_WhenEraAboveRequired()
    {
        var player = new Player(0, "Test", startingEra: 0);
        player.AddResource(ResourceType.TreeBricks, 10);
        player.SetEra(2);
        var forge = MakeTech("Forge", requiredEra: 1, advancesEra: false);
        forge.researchCosts.Set(ResourceType.TreeBricks, 1);

        Assert.IsTrue(player.TryBeginResearch(forge));
    }
}