using UnityEngine;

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
    /// Determines whether the unit changes its appearance
    /// as it progresses through different eras.
    /// </summary>
    [Tooltip("Determines whether the unit changes its appearance between eras.")]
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