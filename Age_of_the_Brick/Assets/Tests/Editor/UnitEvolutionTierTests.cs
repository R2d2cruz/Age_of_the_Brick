using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class UnitEvolutionTierTests
{
    static TechSO MakeTech(string name)
    {
        var tech = ScriptableObject.CreateInstance<TechSO>();
        tech.techName = name;
        tech.researchCosts = new ResourceCostDictionary();
        return tech;
    }

    static UnitStats MakeUnitStats(params UnitEvolutionStep[] steps)
    {
        var stats = ScriptableObject.CreateInstance<UnitStats>();
        stats.unitName = "TestUnit";
        stats.evolutionSteps = steps != null
            ? new List<UnitEvolutionStep>(steps)
            : new List<UnitEvolutionStep>();
        return stats;
    }

    [Test]
    public void GetEffectiveEvolutionTier_DefaultsToOne_WhenNoSteps()
    {
        var player = new Player(1, "Test");
        var stats = MakeUnitStats();
        Assert.AreEqual(1, stats.GetEffectiveEvolutionTier(player));
    }

    [Test]
    public void GetEffectiveEvolutionTier_DefaultsToOne_WhenTechNotResearched()
    {
        var player = new Player(1, "Test");
        var tech = MakeTech("Evo2");
        var stats = MakeUnitStats(new UnitEvolutionStep { tech = tech, targetTier = 2 });
        Assert.AreEqual(1, stats.GetEffectiveEvolutionTier(player));
    }

    [Test]
    public void GetEffectiveEvolutionTier_UsesMaxResearchedTargetTier()
    {
        var player = new Player(1, "Test");
        var tech2 = MakeTech("Evo2");
        var tech3 = MakeTech("Evo3");
        var stats = MakeUnitStats(
            new UnitEvolutionStep { tech = tech2, targetTier = 2 },
            new UnitEvolutionStep { tech = tech3, targetTier = 3 });

        player.CompleteResearch(tech2);
        Assert.AreEqual(2, stats.GetEffectiveEvolutionTier(player));

        player.CompleteResearch(tech3);
        Assert.AreEqual(3, stats.GetEffectiveEvolutionTier(player));
    }

    [Test]
    public void GetEffectiveEvolutionTier_IgnoresNullPlayer()
    {
        var tech = MakeTech("Evo2");
        var stats = MakeUnitStats(new UnitEvolutionStep { tech = tech, targetTier = 2 });
        Assert.AreEqual(1, stats.GetEffectiveEvolutionTier(null));
    }
}
