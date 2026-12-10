using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-slot civilization override for Inspector assignment (lobby wiring comes later).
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
    [Tooltip("Assigned to every match player unless overridden below.")]
    [SerializeField] private CivilizationSO defaultCivilization;

    [Tooltip("Optional per-playerId civilization overrides.")]
    [SerializeField] private List<SlotCivilizationOverride> slotCivilizations = new();

    void Awake()
    {
        if (playerManager == null)
            playerManager = PlayerManager.Instance != null
                ? PlayerManager.Instance
                : FindFirstObjectByType<PlayerManager>();

        MatchConfig config = ResolveConfig();
        if (!config.TryValidate(out string error))
        {
            Debug.LogWarning($"[MatchBootstrap] Invalid config ({error}); using default.");
            config = MatchConfig.CreateDefault();
        }

        playerManager.ApplyMatchConfig(config);
        AssignCivilizations(config);
        playerManager.SetLocalPlayer(1);
        EnsureAiStubs(config);
    }

    void AssignCivilizations(MatchConfig config)
    {
        if (playerManager == null) return;

        foreach (PlayerSlotConfig slot in config.slots)
        {
            if (slot == null || slot.playerId <= 0) continue;
            CivilizationSO civ = ResolveCivilizationForSlot(slot.playerId);
            playerManager.AssignCivilization(slot.playerId, civ);
        }
    }

    CivilizationSO ResolveCivilizationForSlot(int playerId)
    {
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

    static MatchConfig ResolveConfig()
    {
        if (GameSession.HasSession && GameSession.Instance.CurrentConfig != null)
            return GameSession.Instance.CurrentConfig;

        Debug.Log("[MatchBootstrap] No GameSession; using MatchConfig.CreateDefault().");
        return MatchConfig.CreateDefault();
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
