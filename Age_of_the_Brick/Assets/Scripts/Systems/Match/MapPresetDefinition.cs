using System;
using UnityEngine;

[Serializable]
public class MapPresetDefinition
{
    public MapPresetId id;
    public string displayName;
    public string sceneName;
    public bool isPlayable;

    [Tooltip("Maximum lobby slots allowed for this preset (clamped to 2..8 at runtime).")]
    public int maxPlayers = 8;

    public int ResolveMaxPlayers() => MapPresetPlayerLimits.ResolveMaxPlayers(maxPlayers);
}