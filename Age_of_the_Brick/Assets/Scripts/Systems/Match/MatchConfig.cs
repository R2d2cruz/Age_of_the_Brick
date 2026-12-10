using System;
using System.Collections.Generic;

[Serializable]
public class MatchConfig
{
    public MapPresetId mapPresetId = MapPresetId.Standard;
    public List<PlayerSlotConfig> slots = new List<PlayerSlotConfig>();

    public static MatchConfig CreateDefault()
    {
        return new MatchConfig
        {
            mapPresetId = MapPresetId.Standard,
            slots = new List<PlayerSlotConfig>
            {
                new PlayerSlotConfig
                {
                    playerId = 1,
                    controller = PlayerControllerType.Human,
                    colorIndex = 0,
                    civilizationId = "default"
                },
                new PlayerSlotConfig
                {
                    playerId = 2,
                    controller = PlayerControllerType.AI,
                    colorIndex = 1,
                    civilizationId = "default"
                },
                new PlayerSlotConfig
                {
                    playerId = 3,
                    controller = PlayerControllerType.AI,
                    colorIndex = 2,
                    civilizationId = "default"
                }
            }
        };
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
