using UnityEngine;

/// <summary>
/// Survives scene loads and carries the lobby MatchConfig into the map.
/// </summary>
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public MatchConfig CurrentConfig { get; private set; }

    public static bool HasSession => Instance != null;

    public static GameSession EnsureExists()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(GameSession));
        return go.AddComponent<GameSession>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (CurrentConfig == null)
            CurrentConfig = MatchConfig.CreateDefault();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetConfig(MatchConfig config)
    {
        CurrentConfig = config ?? MatchConfig.CreateDefault();
    }
}