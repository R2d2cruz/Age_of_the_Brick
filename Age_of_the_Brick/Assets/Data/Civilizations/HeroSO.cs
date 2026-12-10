using UnityEngine;

/// <summary>
/// Data-only hero definition. Choice/unlock flow is out of scope for civilizations v1.
/// </summary>
[CreateAssetMenu(fileName = "NewHero", menuName = "AgeOfTheBrick/Hero")]
public class HeroSO : ScriptableObject
{
    [Header("Presentation")]
    public string heroName;
    [TextArea] public string description = "";
    public Sprite icon;

    [Header("Optional unit link")]
    [Tooltip("If the hero is later trainable/spawnable as a unit, reference its UnitStats.")]
    public UnitStats unitStats;
}
