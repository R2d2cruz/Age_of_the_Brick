using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PlayerCivilizationRosterTests
{
    static CivilizationSO MakeCiv(
        IEnumerable<UnitStats> units = null,
        IEnumerable<BuildingStats> buildings = null,
        IEnumerable<TechSO> techs = null,
        IEnumerable<HeroEraPool> heroPools = null)
    {
        var civ = ScriptableObject.CreateInstance<CivilizationSO>();
        civ.id = "test";
        civ.displayName = "Test";
        civ.unitRoster = units != null ? new List<UnitStats>(units) : new List<UnitStats>();
        civ.buildingRoster = buildings != null ? new List<BuildingStats>(buildings) : new List<BuildingStats>();
        civ.techRoster = techs != null ? new List<TechSO>(techs) : new List<TechSO>();
        civ.heroPools = heroPools != null ? new List<HeroEraPool>(heroPools) : new List<HeroEraPool>();
        return civ;
    }

    static UnitStats MakeUnit(ContentUnlockMode mode = ContentUnlockMode.None)
    {
        var stats = ScriptableObject.CreateInstance<UnitStats>();
        stats.unlockMode = mode;
        stats.requiredEra = Player.StartingEra;
        return stats;
    }

    static BuildingStats MakeBuilding(ContentUnlockMode mode = ContentUnlockMode.None)
    {
        var stats = ScriptableObject.CreateInstance<BuildingStats>();
        stats.unlockMode = mode;
        stats.requiredEra = Player.StartingEra;
        return stats;
    }

    static TechSO MakeTech(string name)
    {
        var tech = ScriptableObject.CreateInstance<TechSO>();
        tech.techName = name;
        tech.requiredEra = Player.StartingEra;
        tech.researchCosts = new ResourceCostDictionary();
        return tech;
    }

    [Test]
    public void IsUnitUnlocked_WithoutCivilization_StillUnlocksNoneMode()
    {
        var player = new Player(1, "Test");
        Assert.IsTrue(player.IsUnitUnlocked(MakeUnit()));
    }

    [Test]
    public void IsUnitUnlocked_WithCivilization_RequiresMembership()
    {
        var inRoster = MakeUnit();
        var outside = MakeUnit();
        var player = new Player(1, "Test", civilization: MakeCiv(units: new[] { inRoster }));

        Assert.IsTrue(player.IsUnitUnlocked(inRoster));
        Assert.IsFalse(player.IsUnitUnlocked(outside));
        Assert.IsFalse(player.IsUnitInCivilization(outside));
    }

    [Test]
    public void IsBuildingUnlocked_WithCivilization_RequiresMembership()
    {
        var inRoster = MakeBuilding();
        var outside = MakeBuilding();
        var player = new Player(1, "Test", civilization: MakeCiv(buildings: new[] { inRoster }));

        Assert.IsTrue(player.IsBuildingUnlocked(inRoster));
        Assert.IsFalse(player.IsBuildingUnlocked(outside));
    }

    [Test]
    public void TryBeginResearch_RejectsTechNotInCivilization()
    {
        var allowed = MakeTech("Allowed");
        var forbidden = MakeTech("Forbidden");
        var player = new Player(1, "Test", civilization: MakeCiv(techs: new[] { allowed }));
        player.AddResource(ResourceType.TreeBricks, 10);
        forbidden.researchCosts.Set(ResourceType.TreeBricks, 1);

        Assert.IsFalse(player.TryBeginResearch(forbidden));
        Assert.IsFalse(player.IsResearchPending(forbidden));
        Assert.AreEqual(10, player.GetResourceAmount(ResourceType.TreeBricks));
    }

    [Test]
    public void TryBeginResearch_AcceptsTechInCivilization()
    {
        var allowed = MakeTech("Allowed");
        allowed.researchCosts.Set(ResourceType.TreeBricks, 1);
        var player = new Player(1, "Test", civilization: MakeCiv(techs: new[] { allowed }));
        player.AddResource(ResourceType.TreeBricks, 10);

        Assert.IsTrue(player.TryBeginResearch(allowed));
        Assert.IsTrue(player.IsResearchPending(allowed));
    }

    [Test]
    public void IsUnitUnlocked_MembershipAndEraGate()
    {
        var unit = MakeUnit(ContentUnlockMode.Era);
        unit.requiredEra = 2;
        var player = new Player(1, "Test", civilization: MakeCiv(units: new[] { unit }));

        Assert.IsFalse(player.IsUnitUnlocked(unit));
        player.SetEra(2);
        Assert.IsTrue(player.IsUnitUnlocked(unit));
    }

    [Test]
    public void GetHeroPoolForEraTransition_ReturnsMatchingPool()
    {
        var hero = ScriptableObject.CreateInstance<HeroSO>();
        hero.heroName = "Champion";
        var pool = new HeroEraPool
        {
            newEra = 2,
            heroes = new List<HeroSO> { hero }
        };
        var civ = MakeCiv(heroPools: new[] { pool });

        IReadOnlyList<HeroSO> result = civ.GetHeroPoolForEraTransition(2);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(hero, result[0]);
        Assert.AreEqual(0, civ.GetHeroPoolForEraTransition(3).Count);
    }

    [Test]
    public void SetCivilization_ReplacesRosterMembership()
    {
        var unitA = MakeUnit();
        var unitB = MakeUnit();
        var player = new Player(1, "Test", civilization: MakeCiv(units: new[] { unitA }));
        Assert.IsTrue(player.IsUnitInCivilization(unitA));

        player.SetCivilization(MakeCiv(units: new[] { unitB }));
        Assert.IsFalse(player.IsUnitInCivilization(unitA));
        Assert.IsTrue(player.IsUnitInCivilization(unitB));
    }
}
