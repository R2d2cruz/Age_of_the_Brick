public static class MapPresetPlayerLimits
{
    public static int ResolveMaxPlayers(int maxPlayers)
    {
        if (maxPlayers < 2) return 2;
        if (maxPlayers > 8) return 8;
        return maxPlayers;
    }

    public static int ClampPlayerCount(int playerCount, int maxPlayers)
    {
        int max = ResolveMaxPlayers(maxPlayers);
        if (playerCount < 2) return 2;
        if (playerCount > max) return max;
        return playerCount;
    }

    public static bool FitsPlayerCap(int slotCount, int maxPlayers)
    {
        int max = ResolveMaxPlayers(maxPlayers);
        return slotCount >= 2 && slotCount <= max;
    }
}