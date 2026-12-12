using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance { get; private set; }

    [Header("Local Player Configuration")]
    [SerializeField] private int localPlayerId = 1; // 🔹 Default Player 1 (Player 1)

    [Header("Population Seeds")]
    [SerializeField] private int startingPopulationCapacity = 0;
    [SerializeField] private int populationHardCap = 200;

    [Header("UI References")]
    [SerializeField] private UIResourceBar resourceBarUI;
    [SerializeField] private UICivController civControllerUI;

    [Header("Player Colors")]
    [Tooltip("Shared with the lobby. PlayerSlotConfig.colorIndex indexes into this palette.")]
    [SerializeField] private PlayerColorPaletteSO colorPalette;

    [Header("Civilizations")]
    [Tooltip("Used when CreatePlayers runs without MatchBootstrap civ assignment.")]
    [SerializeField] private CivilizationSO defaultCivilization;

    private Dictionary<int, Player> players = new Dictionary<int, Player>();

    /// <summary>Palette that maps color indices to player materials; may be <c>null</c> if unassigned.</summary>
    public PlayerColorPaletteSO ColorPalette => colorPalette;

    /// <summary>
    /// Event invoked when the local player changes or is initialized.
    /// </summary>
    public event Action<Player> OnLocalPlayerChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (GetPlayer(localPlayerId) != null)
            SetLocalPlayer(localPlayerId);
    }

    /// <summary>
    /// Creates match players with ids 1…count. Does not create neutral id 0.
    /// </summary>
    public void CreatePlayers(int count)
    {
        players.Clear();
        for (int id = 1; id <= count; id++)
        {
            Material playerMat = colorPalette != null ? colorPalette.GetMaterial(id - 1) : null;
            players.Add(id, new Player(
                id,
                $"Player{id}",
                Player.StartingEra,
                playerMat,
                startingPopulationCapacity,
                populationHardCap,
                defaultCivilization));
        }
    }

    /// <summary>
    /// Rebuilds match players from lobby/bootstrap config (ids 1…N). Neutral 0 is not created.
    /// </summary>
    public void ApplyMatchConfig(MatchConfig config)
    {
        if (config == null || config.slots == null)
        {
            CreatePlayers(3);
            return;
        }

        players.Clear();
        for (int i = 0; i < config.slots.Count; i++)
        {
            PlayerSlotConfig slot = config.slots[i];
            if (slot == null || slot.playerId <= 0) continue;

            Material playerMat = colorPalette != null ? colorPalette.GetMaterial(slot.colorIndex) : null;

            players.Add(slot.playerId, new Player(
                slot.playerId,
                $"Player{slot.playerId}",
                Player.StartingEra,
                playerMat,
                startingPopulationCapacity,
                populationHardCap,
                defaultCivilization));
        }
    }

    /// <summary>
    /// Assigns a civilization roster to an existing match player.
    /// </summary>
    public void AssignCivilization(int playerId, CivilizationSO civilization)
    {
        Player player = GetPlayer(playerId);
        if (player == null)
        {
            Debug.LogWarning($"[PlayerManager] AssignCivilization: no player with id {playerId}.");
            return;
        }

        player.SetCivilization(civilization);
    }

    /// <summary>
    /// Sets the local player ID and notifies the UI and control scripts.
    /// </summary>
    public void SetLocalPlayer(int playerId)
    {
        if (players.TryGetValue(playerId, out Player player))
        {
            localPlayerId = playerId;

            // Initialize the UI resource bar
            if (resourceBarUI != null)
            {
                resourceBarUI.Initialize(player);
            }

            if (civControllerUI != null)
            {
                civControllerUI.Initialize(player);
            }

            // Notify SelectionHandler, CommandHandler, etc.
            OnLocalPlayerChanged?.Invoke(player);

            Debug.Log($"[PlayerManager] Active local player set to: {player.playerName} (ID: {player.playerId})");
        }
        else
        {
            Debug.LogError($"[PlayerManager] No registered player exists with ID: {playerId}");
        }
    }

    public Player GetPlayer(int playerId)
    {
        players.TryGetValue(playerId, out var p);
        return p;
    }

    /// <summary>
    /// All registered players (human and AI slots).
    /// </summary>
    public List<Player> GetAllPlayers()
    {
        return new List<Player>(players.Values);
    }

    /// <summary>
    /// Gets the current local player instance.
    /// </summary>
    public Player GetLocalPlayer()
    {
        return GetPlayer(localPlayerId);
    }

    public int GetLocalPlayerId() => localPlayerId;

    public Material GetPlayerMaterial(int playerId)
    {
        var player = GetPlayer(playerId);
        return player != null ? player.playerMaterial : null;
    }
}