using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single source of truth for selectable player colors. Each entry owns the in-world
/// <see cref="Material"/>; UI and minimap colors are derived from it, so lists cannot drift apart.
/// <see cref="PlayerSlotConfig.colorIndex"/> is an index into <see cref="Entries"/>.
/// </summary>
[CreateAssetMenu(menuName = "Age of the Brick/Match/Player Color Palette", fileName = "PlayerColorPalette")]
public class PlayerColorPaletteSO : ScriptableObject
{
    /// <summary>One selectable player color.</summary>
    [Serializable]
    public class Entry
    {
        [Tooltip("Label shown in the lobby color dropdown.")]
        public string displayName;

        [Tooltip("Material applied to units and buildings owned by a player using this color.")]
        public Material material;
    }

    [Tooltip("Selectable colors, indexed by PlayerSlotConfig.colorIndex.")]
    [SerializeField] private List<Entry> entries = new List<Entry>();

    [Tooltip("Material identifying neutral objects (ownerPlayerId 0). Used for minimap color; " +
             "neutral objects keep their prefab materials in the world.")]
    [SerializeField] private Material neutralMaterial;

    /// <summary>Selectable colors in lobby order.</summary>
    public IReadOnlyList<Entry> Entries => entries;

    /// <summary>Number of selectable colors.</summary>
    public int Count => entries.Count;

    /// <summary>Material representing the neutral owner (id 0); may be <c>null</c>.</summary>
    public Material NeutralMaterial => neutralMaterial;

    /// <summary>Returns <c>true</c> when <paramref name="index"/> addresses an entry.</summary>
    public bool IsValidIndex(int index) => index >= 0 && index < entries.Count;

    /// <summary>Returns the material for <paramref name="index"/>, or <c>null</c> when out of range.</summary>
    public Material GetMaterial(int index)
    {
        return IsValidIndex(index) && entries[index] != null ? entries[index].material : null;
    }

    /// <summary>Returns the lobby label for <paramref name="index"/>, or a generic "Color N" fallback.</summary>
    public string GetDisplayName(int index)
    {
        if (IsValidIndex(index) && entries[index] != null && !string.IsNullOrEmpty(entries[index].displayName))
            return entries[index].displayName;
        return $"Color {index + 1}";
    }

    /// <summary>
    /// Returns the color of entry <paramref name="index"/> derived from its material,
    /// or <paramref name="fallback"/> when the entry or material is missing.
    /// </summary>
    public Color GetColor(int index, Color fallback)
    {
        return PlayerMinimapColor.FromMaterial(GetMaterial(index), fallback);
    }

    /// <summary>Returns the neutral color derived from <see cref="NeutralMaterial"/>, or <paramref name="fallback"/>.</summary>
    public Color GetNeutralColor(Color fallback)
    {
        return PlayerMinimapColor.FromMaterial(neutralMaterial, fallback);
    }
}
