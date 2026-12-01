using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewTech", menuName = "AgeOfTheBrick/Tech")]
public class TechSO : ScriptableObject
{
    [Header("Presentation")]
    public string techName;
    [TextArea] public string description = "";
    public Sprite icon;

    [Header("Research")]
    public ResourceCostDictionary researchCosts = new();
    public float researchTime = 10f;
    public int requiredEra = 1;

    [Header("Era advance")]
    [Tooltip("When true, completing this tech advances the player era once if CurrentEra still equals requiredEra.")]
    public bool advancesEra = false;

    [Header("Prerequisites (reserved — not evaluated in slice 1)")]
    public List<TechSO> requiredTechs = new();

    [Header("Unit targeting")]
    public List<UnitRole> targetUnitRoles = new();
    public List<UnitStats> targetUnitStats = new();

    [Header("Building targeting")]
    public List<BuildingStats> targetBuildingStats = new();

    [Header("Flat modifiers")]
    public UnitStatModifiers unitModifiers = new();
    public BuildingStatModifiers buildingModifiers = new();

    [Header("Multipliers (1 = no change)")]
    public UnitStatMultipliers unitMultipliers = new();
    public BuildingStatMultipliers buildingMultipliers = new();
}
