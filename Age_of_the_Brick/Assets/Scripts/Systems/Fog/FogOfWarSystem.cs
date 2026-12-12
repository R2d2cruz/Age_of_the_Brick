using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hides enemy units/buildings from the local player when outside Visible vision cells.
/// Neutral objects (<c>ownerPlayerId == 0</c>, e.g. trees and other resources) are hidden only
/// while their cell is Unexplored; once explored they stay shown, like static map features.
/// </summary>
public class FogOfWarSystem : MonoBehaviour
{
    struct NeutralEntry
    {
        public Selectable selectable;
        public FogVisibility fog;
    }

    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private VisionSystem visionSystem;

    // Neutrals are not in any player's UnitRegistry (player 0 does not exist), so they are tracked here.
    readonly List<NeutralEntry> _neutrals = new List<NeutralEntry>();

    bool _warnedMissingVision;

    /// <summary>
    /// Whether a neutral object standing in a cell with <paramref name="state"/> is shown to the local player.
    /// Matches the minimap rule: hidden only while Unexplored.
    /// </summary>
    public static bool ShouldRevealNeutral(VisionCellState state)
    {
        return state == VisionCellState.Explored || state == VisionCellState.Visible;
    }

    /// <summary>
    /// Starts fog-managing a neutral object spawned after the initial scan. Ignored for owned objects.
    /// </summary>
    public void RegisterNeutral(Selectable selectable)
    {
        if (selectable == null || selectable.ownerPlayerId != 0)
            return;

        for (int i = 0; i < _neutrals.Count; i++)
        {
            if (_neutrals[i].selectable == selectable)
                return;
        }

        AddNeutral(selectable);
    }

    void AddNeutral(Selectable selectable)
    {
        FogVisibility fog = selectable.GetComponent<FogVisibility>();
        if (fog == null)
            fog = selectable.gameObject.AddComponent<FogVisibility>();
        _neutrals.Add(new NeutralEntry { selectable = selectable, fog = fog });
    }

    void ScanNeutrals()
    {
        _neutrals.Clear();
        Selectable[] all = FindObjectsByType<Selectable>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Selectable s = all[i];
            if (s != null && s.ownerPlayerId == 0)
                AddNeutral(s);
        }
    }

    void Awake()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
    }

    void OnEnable()
    {
        if (visionSystem == null)
            visionSystem = FindFirstObjectByType<VisionSystem>();
        if (visionSystem != null)
            visionSystem.OnAfterVisionTick += HandleAfterVisionTick;

        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (playerManager != null)
            playerManager.OnLocalPlayerChanged += HandleLocalPlayerChanged;
    }

    void OnDisable()
    {
        if (visionSystem != null)
            visionSystem.OnAfterVisionTick -= HandleAfterVisionTick;
        if (playerManager != null)
            playerManager.OnLocalPlayerChanged -= HandleLocalPlayerChanged;
    }

    void Start()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (visionSystem == null)
            visionSystem = FindFirstObjectByType<VisionSystem>();
        ScanNeutrals();
        RefreshFog();
    }

    void HandleLocalPlayerChanged(Player _)
    {
        _warnedMissingVision = false;
        RefreshFog();
    }

    void HandleAfterVisionTick()
    {
        RefreshFog();
    }

    void RefreshFog()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance;
        if (playerManager == null)
            return;

        Player local = playerManager.GetLocalPlayer();
        if (local == null)
            return;

        VisionGrid vision = local.Vision;
        if (vision == null)
        {
            if (!_warnedMissingVision)
            {
                Debug.LogWarning("[FogOfWarSystem] Local player Vision is null; fail-open (not hiding enemies).");
                _warnedMissingVision = true;
            }
            return;
        }

        _warnedMissingVision = false;
        int localId = local.playerId;

        foreach (Player player in playerManager.GetAllPlayers())
        {
            if (player == null)
                continue;
            UnitRegistry registry = player.Registry;
            if (registry == null)
                continue;

            var units = registry.allUnits;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (u == null || u.state != SelectableState.Alive)
                    continue;
                ApplyFogToSelectable(u, localId, vision);
            }

            var buildings = registry.allBuildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || b.state != SelectableState.Alive)
                    continue;
                ApplyFogToSelectable(b, localId, vision);
            }
        }

        ApplyFogToNeutrals(vision);

        if (SelectionHandler.Instance != null)
            SelectionHandler.Instance.PruneFogHiddenSelection();
    }

    void ApplyFogToNeutrals(VisionGrid vision)
    {
        for (int i = _neutrals.Count - 1; i >= 0; i--)
        {
            NeutralEntry entry = _neutrals[i];

            // Destroyed (e.g. depleted resource) or no longer neutral: stop managing it.
            if (entry.selectable == null)
            {
                _neutrals.RemoveAt(i);
                continue;
            }

            if (entry.selectable.ownerPlayerId != 0)
            {
                if (entry.fog != null)
                    entry.fog.SetRevealedToLocal(true);
                _neutrals.RemoveAt(i);
                continue;
            }

            if (entry.fog == null)
                continue;

            VisionCellState state = vision.GetState(entry.selectable.transform.position);
            entry.fog.SetRevealedToLocal(ShouldRevealNeutral(state));
        }
    }

    static void ApplyFogToSelectable(Selectable selectable, int localId, VisionGrid vision)
    {
        if (selectable.IsEnemyTo(localId))
        {
            FogVisibility fog = selectable.GetComponent<FogVisibility>();
            if (fog == null)
                fog = selectable.gameObject.AddComponent<FogVisibility>();

            bool revealed = vision.IsVisible(selectable.transform.position);
            fog.SetRevealedToLocal(revealed);
            return;
        }

        FogVisibility existing = selectable.GetComponent<FogVisibility>();
        if (existing != null)
            existing.SetRevealedToLocal(true);
    }
}