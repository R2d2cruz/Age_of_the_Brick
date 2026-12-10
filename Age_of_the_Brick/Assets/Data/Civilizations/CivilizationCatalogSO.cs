using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Catalog of civilizations for lobby selection and match bootstrap id resolve.
/// </summary>
[CreateAssetMenu(fileName = "CivilizationCatalog", menuName = "AgeOfTheBrick/Civilization Catalog")]
public class CivilizationCatalogSO : ScriptableObject
{
    public List<CivilizationSO> civilizations = new();

    /// <summary>
    /// Looks up a civilization by stable <paramref name="id"/> (case-sensitive).
    /// </summary>
    public bool TryGetById(string id, out CivilizationSO civilization)
    {
        civilization = null;
        if (string.IsNullOrEmpty(id) || civilizations == null)
            return false;

        for (int i = 0; i < civilizations.Count; i++)
        {
            CivilizationSO civ = civilizations[i];
            if (civ == null || string.IsNullOrEmpty(civ.id))
                continue;
            if (civ.id != id)
                continue;

            civilization = civ;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Returns the first catalog entry id, or <c>default</c> when the catalog is empty.
    /// </summary>
    public string GetDefaultCivilizationId()
    {
        if (civilizations == null)
            return "default";

        for (int i = 0; i < civilizations.Count; i++)
        {
            CivilizationSO civ = civilizations[i];
            if (civ == null || string.IsNullOrEmpty(civ.id))
                continue;
            return civ.id;
        }

        return "default";
    }
}
