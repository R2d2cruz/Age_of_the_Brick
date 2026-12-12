/// <summary>
/// Pure helpers for map preset player caps. Shared by the lobby UI and match bootstrap.
/// All caps are normalized to the supported 2..8 player range.
/// </summary>
public static class MapPresetPlayerLimits
{
    /// <summary>Lowest supported player count for any match.</summary>
    public const int MinPlayers = 2;

    /// <summary>Highest supported player count for any match.</summary>
    public const int MaxPlayers = 8;

    /// <summary>Normalizes a preset <c>maxPlayers</c> value into the 2..8 range.</summary>
    public static int ResolveMaxPlayers(int maxPlayers)
    {
        if (maxPlayers < MinPlayers) return MinPlayers;
        if (maxPlayers > MaxPlayers) return MaxPlayers;
        return maxPlayers;
    }

    /// <summary>
    /// Clamps a requested player count to 2..<paramref name="maxPlayers"/> (after normalizing the cap).
    /// </summary>
    public static int ClampPlayerCount(int playerCount, int maxPlayers)
    {
        int max = ResolveMaxPlayers(maxPlayers);
        if (playerCount < MinPlayers) return MinPlayers;
        if (playerCount > max) return max;
        return playerCount;
    }

    /// <summary>
    /// Returns <c>true</c> when <paramref name="slotCount"/> is within 2..<paramref name="maxPlayers"/>.
    /// </summary>
    public static bool FitsPlayerCap(int slotCount, int maxPlayers)
    {
        int max = ResolveMaxPlayers(maxPlayers);
        return slotCount >= MinPlayers && slotCount <= max;
    }
}
