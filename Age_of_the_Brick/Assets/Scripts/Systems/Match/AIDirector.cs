using UnityEngine;

/// <summary>
/// Placeholder AI controller. v1 performs no orders; marks the slot for future AI.
/// </summary>
public class AIDirector : MonoBehaviour
{
    public int PlayerId { get; private set; }

    public void Initialize(int playerId)
    {
        PlayerId = playerId;
    }

    // Intentionally empty — no Tick / Update behavior in v1.
}