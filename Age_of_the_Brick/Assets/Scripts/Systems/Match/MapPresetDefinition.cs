using System;
using UnityEngine;

/// <summary>
/// One entry in <see cref="MapPresetCatalogSO"/>: scene to load, playability, and player cap.
/// </summary>
[Serializable]
public class MapPresetDefinition
{
    public MapPresetId id;
    public string displayName;
    public string sceneName;
    public bool isPlayable;

    [Tooltip("Maximum lobby slots allowed for this preset (clamped to 2..8 at runtime).")]
    public int maxPlayers = 8;

    [Tooltip("When true the lobby shows a seed field and the map scene generates its content at load.")]
    public bool usesGenerator;

    /// <summary>Returns <see cref="maxPlayers"/> normalized to the supported 2..8 range.</summary>
    public int ResolveMaxPlayers() => MapPresetPlayerLimits.ResolveMaxPlayers(maxPlayers);
}