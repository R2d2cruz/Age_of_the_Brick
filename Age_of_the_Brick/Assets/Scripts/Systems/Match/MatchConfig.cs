using System;
using System.Collections.Generic;

[Serializable]
public class MatchConfig
{
    public MapPresetId mapPresetId = MapPresetId.Standard;
    public List<PlayerSlotConfig> slots = new List<PlayerSlotConfig>();

    /// <summary>Seed for generated presets (resolved by the lobby on Start).</summary>
    public int mapSeed;

    /// <summary>True when <see cref="mapSeed"/> was rolled automatically (seed field left empty).</summary>
    public bool useRandomSeed;

    /// <summary>Default Standard-map config with three slots (P1 human, P2–P3 AI).</summary>
    public static MatchConfig CreateDefault()
    {
        return CreateDefault(3, MapPresetId.Standard);
    }

    /// <summary>
    /// Builds a default config with <paramref name="slotCount"/> slots (clamped to 2..8):
    /// P1 human, the rest AI, unique colors, default civilization.
    /// </summary>
    public static MatchConfig CreateDefault(int slotCount, MapPresetId mapPresetId = MapPresetId.Standard)
    {
        int n = slotCount;
        if (n < 2) n = 2;
        if (n > 8) n = 8;

        var cfg = new MatchConfig
        {
            mapPresetId = mapPresetId,
            slots = new List<PlayerSlotConfig>()
        };

        for (int i = 0; i < n; i++)
        {
            int id = i + 1;
            cfg.slots.Add(new PlayerSlotConfig
            {
                playerId = id,
                controller = id == 1 ? PlayerControllerType.Human : PlayerControllerType.AI,
                colorIndex = i,
                civilizationId = "default"
            });
        }

        return cfg;
    }

    /// <summary>
    /// Removes trailing slots so the config fits a map preset's player cap.
    /// Slot ids stay contiguous (1…N) because only the tail is removed.
    /// </summary>
    /// <param name="maxPlayers">Preset cap; resolved to the 2..8 range.</param>
    /// <returns><c>true</c> when slots were removed.</returns>
    public bool TrimToPlayerCap(int maxPlayers)
    {
        if (slots == null)
            return false;

        int max = MapPresetPlayerLimits.ResolveMaxPlayers(maxPlayers);
        if (slots.Count <= max)
            return false;

        slots.RemoveRange(max, slots.Count - max);
        return true;
    }

    /// <summary>
    /// Validates slot layout (count, ids, colors, P1 human). Skips civilization rules.
    /// </summary>
    public bool TryValidate(out string error)
    {
        return TryValidate(null, out error);
    }

    /// <summary>
    /// Validates slot layout and, when <paramref name="catalog"/> is set, civilization ids and sharing caps.
    /// </summary>
    public bool TryValidate(CivilizationCatalogSO catalog, out string error)
    {
        error = null;
        if (slots == null || slots.Count < 2 || slots.Count > 8)
        {
            error = "Player count must be between 2 and 8.";
            return false;
        }

        var seenIds = new HashSet<int>();
        var seenColors = new HashSet<int>();
        for (int i = 0; i < slots.Count; i++)
        {
            PlayerSlotConfig slot = slots[i];
            if (slot == null)
            {
                error = "Slot list contains a null entry.";
                return false;
            }
            int expectedId = i + 1;
            if (slot.playerId != expectedId)
            {
                error = $"Slot {i} must have playerId {expectedId}.";
                return false;
            }
            if (!seenIds.Add(slot.playerId))
            {
                error = $"Duplicate playerId {slot.playerId}.";
                return false;
            }
            if (slot.colorIndex < 0)
            {
                error = "colorIndex must be >= 0.";
                return false;
            }
            if (!seenColors.Add(slot.colorIndex))
            {
                error = "Each slot needs a unique color.";
                return false;
            }
        }

        PlayerSlotConfig first = slots[0];
        if (first.playerId != 1 || first.controller != PlayerControllerType.Human)
        {
            error = "Player 1 must be Human.";
            return false;
        }

        if (catalog == null)
            return true;

        var counts = new Dictionary<string, int>();
        for (int i = 0; i < slots.Count; i++)
        {
            PlayerSlotConfig slot = slots[i];
            if (string.IsNullOrEmpty(slot.civilizationId))
            {
                error = $"Slot {slot.playerId} is missing a civilization.";
                return false;
            }

            if (!catalog.TryGetById(slot.civilizationId, out CivilizationSO civ))
            {
                error = $"Unknown civilization '{slot.civilizationId}'.";
                return false;
            }

            if (!counts.TryGetValue(slot.civilizationId, out int count))
                count = 0;
            counts[slot.civilizationId] = count + 1;

            int max = ClampMaxPlayers(civ.maxPlayersSharing);
            if (counts[slot.civilizationId] > max)
            {
                string name = string.IsNullOrEmpty(civ.displayName) ? civ.id : civ.displayName;
                error = $"{name}: {counts[slot.civilizationId]}/{max}";
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Builds a live over-cap warning string, or empty when within limits / no catalog.
    /// </summary>
    public static string BuildCivilizationCapWarning(IList<PlayerSlotConfig> slots, CivilizationCatalogSO catalog)
    {
        if (slots == null || catalog == null)
            return string.Empty;

        var counts = new Dictionary<string, int>();
        for (int i = 0; i < slots.Count; i++)
        {
            PlayerSlotConfig slot = slots[i];
            if (slot == null || string.IsNullOrEmpty(slot.civilizationId))
                continue;
            if (!counts.TryGetValue(slot.civilizationId, out int count))
                count = 0;
            counts[slot.civilizationId] = count + 1;
        }

        var parts = new List<string>();
        foreach (KeyValuePair<string, int> pair in counts)
        {
            if (!catalog.TryGetById(pair.Key, out CivilizationSO civ) || civ == null)
                continue;
            int max = ClampMaxPlayers(civ.maxPlayersSharing);
            if (pair.Value <= max)
                continue;
            string name = string.IsNullOrEmpty(civ.displayName) ? civ.id : civ.displayName;
            parts.Add($"{name}: {pair.Value}/{max}");
        }

        return parts.Count == 0 ? string.Empty : string.Join(", ", parts);
    }

    static int ClampMaxPlayers(int maxPlayersSharing)
    {
        return maxPlayersSharing < 1 ? 1 : maxPlayersSharing;
    }
}
