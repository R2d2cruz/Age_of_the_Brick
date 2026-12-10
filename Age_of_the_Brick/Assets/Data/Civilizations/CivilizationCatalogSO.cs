using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Optional catalog of civilizations for tooling and future lobby selection.
/// </summary>
[CreateAssetMenu(fileName = "CivilizationCatalog", menuName = "AgeOfTheBrick/Civilization Catalog")]
public class CivilizationCatalogSO : ScriptableObject
{
    public List<CivilizationSO> civilizations = new();
}