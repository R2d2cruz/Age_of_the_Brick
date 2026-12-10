using UnityEngine;

/// <summary>
/// Hero offered during age-up. Optional <see cref="unitStats"/> enables spawn on era advance.
/// </summary>
[CreateAssetMenu(fileName = "NewHero", menuName = "AgeOfTheBrick/Hero")]
public class HeroSO : ScriptableObject
{
    [Header("Presentation")]
    public string heroName;
    [TextArea] public string description = "";
    public Sprite icon;

    [Header("Optional unit link")]
    [Tooltip("If set, age-up apply spawns this unit's prefab for the new era.")]
    public UnitStats unitStats;
}
