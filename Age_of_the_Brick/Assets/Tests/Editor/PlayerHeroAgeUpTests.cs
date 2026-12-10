using NUnit.Framework;
using UnityEngine;

public class PlayerHeroAgeUpTests
{
    static TechSO MakeAgeTech(string name, int requiredEra = Player.StartingEra)
    {
        var tech = ScriptableObject.CreateInstance<TechSO>();
        tech.techName = name;
        tech.requiredEra = requiredEra;
        tech.advancesEra = true;
        tech.researchCosts = new ResourceCostDictionary();
        return tech;
    }

    static HeroSO MakeHero(string name)
    {
        var hero = ScriptableObject.CreateInstance<HeroSO>();
        hero.heroName = name;
        hero.description = name + " desc";
        return hero;
    }

    [Test]
    public void SetPendingAgeUpHero_StoresPending()
    {
        var player = new Player(1, "Test");
        var hero = MakeHero("Explorer");
        player.SetPendingAgeUpHero(hero);
        Assert.AreSame(hero, player.PendingAgeUpHero);
    }

    [Test]
    public void CompleteResearch_AgeTech_AppliesPendingHeroToChosen()
    {
        var player = new Player(1, "Test", startingEra: Player.StartingEra);
        var hero = MakeHero("Explorer");
        var age = MakeAgeTech("Age II");

        player.SetPendingAgeUpHero(hero);
        player.CompleteResearch(age);

        Assert.IsNull(player.PendingAgeUpHero);
        Assert.AreEqual(1, player.ChosenHeroes.Count);
        Assert.AreSame(hero, player.ChosenHeroes[0]);
        Assert.AreEqual(2, player.CurrentEra);
    }

    [Test]
    public void CompleteResearch_AgeTech_WithoutPending_DoesNotAddChosen()
    {
        var player = new Player(1, "Test", startingEra: Player.StartingEra);
        var age = MakeAgeTech("Age II");

        player.CompleteResearch(age);

        Assert.AreEqual(0, player.ChosenHeroes.Count);
        Assert.AreEqual(2, player.CurrentEra);
    }

    [Test]
    public void ClearResearchPending_AgeTech_ClearsPendingHero()
    {
        var player = new Player(1, "Test");
        var hero = MakeHero("Explorer");
        var age = MakeAgeTech("Age II");

        Assert.IsTrue(player.TryBeginResearch(age));
        player.SetPendingAgeUpHero(hero);
        player.ClearResearchPending(age);

        Assert.IsNull(player.PendingAgeUpHero);
        Assert.IsFalse(player.IsResearchPending(age));
    }

    [Test]
    public void ApplyPendingAgeUpHero_NoOpWhenEmpty()
    {
        var player = new Player(1, "Test");
        player.ApplyPendingAgeUpHero(null);
        Assert.AreEqual(0, player.ChosenHeroes.Count);
    }
}
