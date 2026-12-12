using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-slot civilization override for Inspector assignment when lobby ids are absent.
/// </summary>
[Serializable]
public class SlotCivilizationOverride
{
    public int playerId = 1;
    public CivilizationSO civilization;
}

[DefaultExecutionOrder(-100)]
public class MatchBootstrap : MonoBehaviour
{
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private Transform aiDirectorsRoot;

    [Header("Civilizations")]
    [Tooltip("Assigned when lobby/catalog resolve fails or yields no id.")]
    [SerializeField] private CivilizationSO defaultCivilization;

    [Tooltip("Catalog used to resolve PlayerSlotConfig.civilizationId from the lobby.")]
    [SerializeField] private CivilizationCatalogSO civilizationCatalog;

    [Tooltip("Optional per-playerId civilization overrides when slot civilizationId is empty.")]
    [SerializeField] private List<SlotCivilizationOverride> slotCivilizations = new();

    [Header("Map presets")]
    [Tooltip("Used to enforce the preset player cap (maxPlayers) when the match starts.")]
    [SerializeField] private MapPresetCatalogSO mapPresetCatalog;

    [Header("Editor / no-session defaults")]
    [SerializeField] private int editorDefaultSlotCount = 3;
    [SerializeField] private MapPresetId editorDefaultPreset = MapPresetId.Standard;

    void Awake()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance != null
                ? PlayerManager.Instance
                : FindFirstObjectByType<PlayerManager>();

        MatchConfig config = ResolveConfig();
        if (!config.TryValidate(out string error))
        {
            Debug.LogWarning($"[MatchBootstrap] Invalid config ({error}); using editor default.");
            config = MatchConfig.CreateDefault(editorDefaultSlotCount, editorDefaultPreset);
        }

        EnforcePresetPlayerCap(config);

        playerManager.ApplyMatchConfig(config);
        AssignCivilizations(config);
        playerManager.SetLocalPlayer(1);
        EnsureAiStubs(config);
    }

    /// <summary>
    /// Trims slots beyond the preset's <c>maxPlayers</c> so a session config that bypassed
    /// the lobby (or an oversized editor default) cannot spawn players without authored starts.
    /// </summary>
    void EnforcePresetPlayerCap(MatchConfig config)
    {
        if (mapPresetCatalog == null ||
            !mapPresetCatalog.TryGet(config.mapPresetId, out MapPresetDefinition def) ||
            def == null)
        {
            return;
        }

        int max = def.ResolveMaxPlayers();
        int before = config.slots.Count;
        if (config.TrimToPlayerCap(max))
        {
            Debug.LogWarning(
                $"[MatchBootstrap] {config.mapPresetId} supports at most {max} players; trimmed {before} slots to {config.slots.Count}.");
        }
    }

    void AssignCivilizations(MatchConfig config)
    {
        if (playerManager == null) return;

        foreach (PlayerSlotConfig slot in config.slots)
        {
            if (slot == null || slot.playerId <= 0) continue;
            CivilizationSO civ = ResolveCivilizationForSlot(slot);
            playerManager.AssignCivilization(slot.playerId, civ);
        }
    }

    CivilizationSO ResolveCivilizationForSlot(PlayerSlotConfig slot)
    {
        if (slot != null && !string.IsNullOrEmpty(slot.civilizationId) && civilizationCatalog != null)
        {
            if (civilizationCatalog.TryGetById(slot.civilizationId, out CivilizationSO fromCatalog) &&
                fromCatalog != null)
            {
                return fromCatalog;
            }

            Debug.LogError(
                $"[MatchBootstrap] Unknown civilizationId '{slot.civilizationId}' for player {slot.playerId}; using defaultCivilization.");
            return defaultCivilization;
        }

        int playerId = slot != null ? slot.playerId : 0;
        if (slotCivilizations != null)
        {
            for (int i = 0; i < slotCivilizations.Count; i++)
            {
                SlotCivilizationOverride entry = slotCivilizations[i];
                if (entry == null || entry.playerId != playerId) continue;
                if (entry.civilization != null)
                    return entry.civilization;
            }
        }

        return defaultCivilization;
    }

    MatchConfig ResolveConfig()
    {
        if (GameSession.HasSession && GameSession.Instance.CurrentConfig != null)
            return GameSession.Instance.CurrentConfig;

        Debug.Log(
            $"[MatchBootstrap] No GameSession; using CreateDefault({editorDefaultSlotCount}, {editorDefaultPreset}).");
        return MatchConfig.CreateDefault(editorDefaultSlotCount, editorDefaultPreset);
    }

    void EnsureAiStubs(MatchConfig config)
    {
        if (aiDirectorsRoot == null)
            aiDirectorsRoot = transform;

        for (int i = aiDirectorsRoot.childCount - 1; i >= 0; i--)
            Destroy(aiDirectorsRoot.GetChild(i).gameObject);

        foreach (PlayerSlotConfig slot in config.slots)
        {
            if (slot == null) continue;
            bool treatAsAi = slot.controller == PlayerControllerType.AI || slot.playerId != 1;
            if (!treatAsAi) continue;

            var go = new GameObject($"AIDirector_P{slot.playerId}");
            go.transform.SetParent(aiDirectorsRoot, false);
            var director = go.AddComponent<AIDirector>();
            director.Initialize(slot.playerId);
        }
    }
}
