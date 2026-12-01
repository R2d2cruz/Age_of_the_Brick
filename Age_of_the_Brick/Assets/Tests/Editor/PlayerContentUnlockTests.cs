using NUnit.Framework;
using UnityEngine;

public class PlayerContentUnlockTests
{
    static UnitStats MakeUnit(
        ContentUnlockMode mode,
        int requiredEra = Player.StartingEra,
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
        int requiredEra = Player.StartingEra,
        TechSO requiredTech = null)
    {
        var stats = ScriptableObject.CreateInstance<BuildingStats>();
        stats.unlockMode = mode;
        stats.requiredEra = requiredEra;
        stats.requiredTech = requiredTech;
        return stats;
    }

    static TechSO MakeTech(string name, int requiredEra = Player.StartingEra, bool advancesEra = false)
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
    public void Player_DefaultsToStartingEraOne()
    {
        var player = new Player(0, "Test");
        Assert.AreEqual(Player.StartingEra, player.CurrentEra);
        Assert.AreEqual(1, player.CurrentEra);
    }

    [Test]
    public void IsUnitUnlocked_Era_LockedBelow_UnlockedAtAndAbove()
    {
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        var unit = MakeUnit(ContentUnlockMode.Era, requiredEra: 2);

        Assert.IsFalse(player.IsUnitUnlocked(unit));
        player.SetEra(2);
        Assert.IsTrue(player.IsUnitUnlocked(unit));
        player.SetEra(3);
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
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        var age = MakeTech("Age II", requiredEra: Player.StartingEra, advancesEra: true);
        int eraEvents = 0;
        player.OnEraChanged += _ => eraEvents++;

        player.CompleteResearch(age);

        Assert.IsTrue(player.HasResearched(age));
        Assert.AreEqual(2, player.CurrentEra);
        Assert.AreEqual(1, eraEvents);
    }

    [Test]
    public void CompleteResearch_AgeTech_DoesNotResearchOtherTech()
    {
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        var age = MakeTech("Age II", requiredEra: Player.StartingEra, advancesEra: true);
        var other = MakeTech("Forge", requiredEra: Player.StartingEra, advancesEra: false);

        player.CompleteResearch(age);

        Assert.IsTrue(player.HasResearched(age));
        Assert.IsFalse(player.HasResearched(other));
    }

    [Test]
    public void CompleteResearch_AgeTech_DoesNotAdvance_WhenEraAlreadyMoved()
    {
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        var ageA = MakeTech("Age A", requiredEra: Player.StartingEra, advancesEra: true);
        var ageB = MakeTech("Age B", requiredEra: Player.StartingEra, advancesEra: true);

        player.CompleteResearch(ageA);
        Assert.AreEqual(2, player.CurrentEra);

        player.CompleteResearch(ageB);
        Assert.IsTrue(player.HasResearched(ageB));
        Assert.AreEqual(2, player.CurrentEra);
    }

    [Test]
    public void CompleteResearch_NonAgeTech_DoesNotChangeEra()
    {
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        var forge = MakeTech("Forge", requiredEra: Player.StartingEra, advancesEra: false);

        player.CompleteResearch(forge);

        Assert.AreEqual(Player.StartingEra, player.CurrentEra);
        Assert.IsTrue(player.HasResearched(forge));
    }

    [Test]
    public void AdvanceEra_Alone_LeavesResearchedSetUnchanged()
    {
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        var forge = MakeTech("Forge");
        player.CompleteResearch(forge);
        int countBefore = player.ResearchedTechs.Count;

        player.AdvanceEra();

        Assert.AreEqual(2, player.CurrentEra);
        Assert.AreEqual(countBefore, player.ResearchedTechs.Count);
        Assert.IsTrue(player.HasResearched(forge));
    }

    [Test]
    public void TryBeginResearch_RejectsAgeTech_WhenEraDoesNotMatch()
    {
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        player.AddResource(ResourceType.TreeBricks, 10);
        var age = MakeTech("Age III", requiredEra: 2, advancesEra: true);
        age.researchCosts.Set(ResourceType.TreeBricks, 1);

        Assert.IsFalse(player.TryBeginResearch(age));
        Assert.AreEqual(10, player.GetResourceAmount(ResourceType.TreeBricks));
    }

    [Test]
    public void TryBeginResearch_AcceptsNonAgeTech_WhenEraAboveRequired()
    {
        var player = new Player(0, "Test", startingEra: Player.StartingEra);
        player.AddResource(ResourceType.TreeBricks, 10);
        player.SetEra(3);
        var forge = MakeTech("Forge", requiredEra: 2, advancesEra: false);
        forge.researchCosts.Set(ResourceType.TreeBricks, 1);

        Assert.IsTrue(player.TryBeginResearch(forge));
    }
}
