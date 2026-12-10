using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defines the global configuration of a building type, including its progression
/// through different eras, construction costs, and optional visual evolution.
/// </summary>
[CreateAssetMenu(fileName = "NewBuildingStats", menuName = "AgeOfTheBrick/Building Stats")]
public class BuildingStats : ScriptableObject
{
    // -------------------------
    // GENERAL INFORMATION
    // -------------------------

    [Header("General Info")]

    /// <summary>
    /// Display name of the building shown in the user interface.
    /// </summary>
    [Tooltip("Display name of the building.")]
    public string buildingName;

    /// <summary>
    /// Description of the building displayed in the user interface.
    /// Provides information about its purpose, functionality, and lore.
    /// </summary>
    [Tooltip("Description of the building's purpose and lore.")]
    public string description = "";

    /// <summary>
    /// Shared homology id across civilization variants (e.g. town_center, barracks).
    /// Unique buildings may use a unique id or leave empty.
    /// </summary>
    [Tooltip("Homology id across civ variants (e.g. town_center). Unique buildings may leave empty.")]
    public string archetypeId = "";

    // -------------------------
    // POPULATION & SPACE
    // -------------------------

    [Header("Population Capacity")]

    /// <summary>
    /// Amount of population capacity provided by this building.
    /// Used by structures such as Houses or Town Centers.
    /// </summary>
    [Tooltip("Amount of population capacity this building provides to the player (e.g., Houses or Town Centers).")]
    public int populationProvided;

    // -------------------------
    // COST
    // -------------------------

    [Header("Cost")]

    /// <summary>
    /// Resources required to construct the building.
    /// Each entry represents a resource type and its corresponding cost.
    /// </summary>
    [Tooltip("Resources required to construct this building.")]
    public ResourceCostDictionary constructionCosts;

    // -------------------------
    // CONSTRUCTION
    // -------------------------

    [Header("Construction Time")]

    /// <summary>
    /// Base time required for a worker to fully construct the building.
    /// Measured in seconds.
    /// </summary>
    [Tooltip("Base time required for a villager to fully construct this building (in seconds).")]
    public float buildTime;

    // -------------------------
    // ERA PROGRESSION
    // -------------------------

    [Header("Era Progression")]

    /// <summary>
    /// Stat configuration keyed by era. Missing eras resolve to the nearest defined key.
    /// </summary>
    [Tooltip("Stats configuration keyed by era (nearest-era fallback when a key is missing).")]
    public BuildingStatsPerEraDictionary statsPerEra = new();

    // -------------------------
    // VISUAL EVOLUTION
    // -------------------------

    [Header("Visual Evolution")]

    /// <summary>
    /// Determines whether the building changes its appearance
    /// as it progresses through different eras.
    /// </summary>
    [Tooltip("Determines whether the building changes its physical appearance between eras.")]
    public bool hasVisualEvolution = false;

    /// <summary>
    /// Optional prefab variants keyed by era.
    /// Used when visual evolution is enabled; missing eras resolve to the nearest key.
    /// </summary>
    [Tooltip("Optional prefab keyed by era (nearest-era fallback when a key is missing).")]
    public PrefabPerEraDictionary prefabsPerEra = new();

    [Header("Content unlock")]
    [Tooltip("None = always available. Era = open from requiredEra onward. Tech = open when requiredTech is researched.")]
    public ContentUnlockMode unlockMode = ContentUnlockMode.None;

    [Tooltip("Used when unlockMode is Era. Matches Player.CurrentEra (1 = starting era).")]
    public int requiredEra = 1;

    [Tooltip("Used when unlockMode is Tech. Pending research does not unlock.")]
    public TechSO requiredTech;
}