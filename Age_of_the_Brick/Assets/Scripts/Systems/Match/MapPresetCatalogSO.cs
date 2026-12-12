using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Age of the Brick/Match/Map Preset Catalog", fileName = "MapPresetCatalog")]
public class MapPresetCatalogSO : ScriptableObject
{
    [SerializeField] private List<MapPresetDefinition> presets = new List<MapPresetDefinition>();

    public IReadOnlyList<MapPresetDefinition> Presets => presets;

    /// <summary>Finds the definition for <paramref name="id"/>; returns <c>false</c> when absent.</summary>
    public bool TryGet(MapPresetId id, out MapPresetDefinition definition)
    {
        for (int i = 0; i < presets.Count; i++)
        {
            if (presets[i] != null && presets[i].id == id)
            {
                definition = presets[i];
                return true;
            }
        }

        definition = null;
        return false;
    }
}