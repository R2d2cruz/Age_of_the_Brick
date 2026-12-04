using UnityEngine;

[DefaultExecutionOrder(-100)]
public class MatchBootstrap : MonoBehaviour
{
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private Transform aiDirectorsRoot;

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
        playerManager.SetLocalPlayer(1);
        EnsureAiStubs(config);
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