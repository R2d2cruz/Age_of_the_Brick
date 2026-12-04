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
                new PlayerSlotConfig { playerId = 1, controller = PlayerControllerType.Human, colorIndex = 0 },
                new PlayerSlotConfig { playerId = 2, controller = PlayerControllerType.AI, colorIndex = 1 },
                new PlayerSlotConfig { playerId = 3, controller = PlayerControllerType.AI, colorIndex = 2 }
            }
        };
    }

    public bool TryValidate(out string error)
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

        return true;
    }
}