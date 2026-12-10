using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One research step that raises this unit type's evolution tier (stats/prefab keys).
/// </summary>
[Serializable]
public class UnitEvolutionStep
{
    [Tooltip("Tech that must be researched to unlock targetTier.")]
    public TechSO tech;

    [Tooltip("Evolution tier index used for statsPerEra / prefabsPerEra (1-based).")]
    public int targetTier = 2;
}

/// <summary>
/// Defines the strategic role of a unit for UI presentation and AI behavior.
/// </summary>
public enum UnitRole
{
    Infantry,
    Cavalry,
    Ranged,
    Siege,
    Support,
    Worker
}

/// <summary>
/// Defines the global configuration of a unit type, including its progression
/// through different eras, gameplay data, and optional visual evolution.
/// </summary>
[CreateAssetMenu(fileName = "NewUnitStats", menuName = "AgeOfTheBrick/Unit Stats")]
public class UnitStats : ScriptableObject
{
    // -------------------------
    // GENERAL INFORMATION
    // -------------------------

    [Header("General Info")]

    /// <summary>
    /// Display name of the unit shown in the user interface.
    /// </summary>
    [Tooltip("Display name of the unit.")]
    public string unitName;

    // -------------------------
    // DESCRIPTION
    // -------------------------

    [Header("Description")]

    /// <summary>
    /// Description of the unit displayed in the user interface.
    /// Provides information about its purpose and characteristics.
    /// </summary>
    [Tooltip("Description of the unit.")]
    public string description = "";

    /// <summary>
    /// Strategic role used to categorize the unit for gameplay,
    /// UI presentation, and AI decision-making.
    /// </summary>
    [Tooltip("Strategic role of the unit (e.g., Infantry, Cavalry, Ranged).")]
    public UnitRole role;

    /// <summary>
    /// Shared homology id across civilization variants (e.g. villager, infantry_melee).
    /// Unique units may use a unique id or leave empty.
    /// </summary>
    [Tooltip("Homology id across civ variants (e.g. villager). Unique units may leave empty.")]
    public string archetypeId = "";

    /// <summary>
    /// Population space required to create and maintain this unit.
    /// </summary>
    [Tooltip("Required population space.")]
    public int unitSpace;

    // -------------------------
    // COST
    // -------------------------

    [Header("Cost")]

    /// <summary>
    /// Resources required to create the unit.
    /// Each entry represents a resource type and its corresponding cost.
    /// </summary>
    [Tooltip("Resources required to create this unit.")]
    public ResourceCostDictionary creationCosts = new();

    // -------------------------
    // TRAINING
    // -------------------------

    [Header("Training Time")]

    /// <summary>
    /// Time required to train the unit.
    /// </summary>
    [Tooltip("Time required to train the unit.")]
    public int trainingTime;

    // -------------------------
    // ERA PROGRESSION
    // -------------------------

    [Header("Era Progression")]

    /// <summary>
    /// Stat configuration keyed by era. Missing eras resolve to the nearest defined key.
    /// </summary>
    [Tooltip("Stats configuration keyed by era (nearest-era fallback when a key is missing).")]
    public UnitStatsPerEraDictionary statsPerEra = new();

    // -------------------------
    // VISUAL EVOLUTION
    // -------------------------

    [Header("Visual Evolution")]

    /// <summary>
    /// When true, researching an evolution step may swap the in-world prefab to the tier's entry.
    /// </summary>
    [Tooltip("Swap prefab when evolution tier rises (keys share statsPerEra indices).")]
    public bool hasVisualEvolution = false;

    /// <summary>
    /// Optional prefab variants keyed by evolution tier (same indices as statsPerEra).
    /// </summary>
    [Tooltip("Optional prefab keyed by evolution tier (nearest-key fallback).")]
    public PrefabPerEraDictionary prefabsPerEra = new();

    [Header("Evolution via research")]
    [Tooltip("Ordered research steps that raise this unit type's evolution tier. Empty = always tier 1.")]
    public List<UnitEvolutionStep> evolutionSteps = new();

    [Header("Content unlock")]
    [Tooltip("None = always available. Era = open from requiredEra onward. Tech = open when requiredTech is researched.")]
    public ContentUnlockMode unlockMode = ContentUnlockMode.None;

    [Tooltip("Used when unlockMode is Era. Matches Player.CurrentEra (1 = starting era).")]
    public int requiredEra = 1;

    [Tooltip("Used when unlockMode is Tech. Pending research does not unlock.")]
    public TechSO requiredTech;

    /// <summary>
    /// Highest evolution tier unlocked by <paramref name="player"/>'s researched techs (minimum 1).
    /// </summary>
    public int GetEffectiveEvolutionTier(Player player)
    {
        int tier = 1;
        if (player == null || evolutionSteps == null || evolutionSteps.Count == 0)
            return tier;

        for (int i = 0; i < evolutionSteps.Count; i++)
        {
            UnitEvolutionStep step = evolutionSteps[i];
            if (step == null || step.tech == null)
                continue;
            if (!player.HasResearched(step.tech))
                continue;
            if (step.targetTier > tier)
                tier = step.targetTier;
        }

        return tier < 1 ? 1 : tier;
    }
}