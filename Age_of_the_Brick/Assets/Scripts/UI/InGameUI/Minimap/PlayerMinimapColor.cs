using UnityEngine;

/// <summary>
/// Resolves a minimap blip color from a player material.
/// </summary>
public static class PlayerMinimapColor
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public static Color FromMaterial(Material mat, Color fallback)
    {
        if (mat == null) return fallback;
        if (mat.HasProperty(BaseColorId))
            return mat.GetColor(BaseColorId);
        return mat.color;
    }
}