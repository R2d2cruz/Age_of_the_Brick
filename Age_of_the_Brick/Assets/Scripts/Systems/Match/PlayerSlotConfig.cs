using System;

[Serializable]
public class PlayerSlotConfig
{
    public int playerId;
    public PlayerControllerType controller;
    public int colorIndex;

    /// <summary>Stable civilization id from <see cref="CivilizationSO.id"/>.</summary>
    public string civilizationId;
}
