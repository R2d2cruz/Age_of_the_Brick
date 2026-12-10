using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Heroes offered when the player reaches a given era (after an age-up transition).
/// </summary>
[Serializable]
public class HeroEraPool
{
    [Tooltip("Era index the player reaches when this pool becomes relevant (Player.CurrentEra after advance).")]
    public int newEra = 2;

    public List<HeroSO> heroes = new();
}

/// <summary>
/// Civilization roster composition root: units, buildings, techs, and hero pools.
/// Does not nest full stats definitions — references existing ScriptableObjects.
/// </summary>
[CreateAssetMenu(fileName = "NewCivilization", menuName = "AgeOfTheBrick/Civilization")]
public class CivilizationSO : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Stable id for MatchConfig / lobby (e.g. default, black_falcons).")]
    public string id;

    public string displayName;

    [TextArea]
    public string description = "";

    public Sprite icon;

    [Tooltip("Max concurrent match slots that may select this civilization.")]
    public int maxPlayersSharing = 8;

    [Header("Rosters")]
    public List<UnitStats> unitRoster = new();
    public List<BuildingStats> buildingRoster = new();
    public List<TechSO> techRoster = new();

    [Header("Heroes (data only in v1)")]
    public List<HeroEraPool> heroPools = new();

    /// <summary>
    /// Returns heroes for the pool whose <see cref="HeroEraPool.newEra"/> equals <paramref name="newEra"/>.
    /// </summary>
    public IReadOnlyList<HeroSO> GetHeroPoolForEraTransition(int newEra)
    {
        if (heroPools == null || heroPools.Count == 0)
            return Array.Empty<HeroSO>();

        for (int i = 0; i < heroPools.Count; i++)
        {
            HeroEraPool pool = heroPools[i];
            if (pool == null || pool.newEra != newEra)
                continue;

            if (pool.heroes == null || pool.heroes.Count == 0)
                return Array.Empty<HeroSO>();

            return pool.heroes;
        }

        return Array.Empty<HeroSO>();
    }

    /// <summary>Returns true when <paramref name="stats"/> is listed in this civilization's unit roster.</summary>
    public bool ContainsUnit(UnitStats stats)
    {
        if (stats == null || unitRoster == null) return false;
        return unitRoster.Contains(stats);
    }

    /// <summary>Returns true when <paramref name="stats"/> is listed in this civilization's building roster.</summary>
    public bool ContainsBuilding(BuildingStats stats)
    {
        if (stats == null || buildingRoster == null) return false;
        return buildingRoster.Contains(stats);
    }

    /// <summary>Returns true when <paramref name="tech"/> is listed in this civilization's tech roster.</summary>
    public bool ContainsTech(TechSO tech)
    {
        if (tech == null || techRoster == null) return false;
        return techRoster.Contains(tech);
    }
}
