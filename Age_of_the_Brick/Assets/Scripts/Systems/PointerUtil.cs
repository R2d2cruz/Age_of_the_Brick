using UnityEngine.EventSystems;

/// <summary>
/// Shared pointer helpers for gameplay systems that must ignore UI hits.
/// </summary>
public static class PointerUtil
{
    /// <summary>
    /// Returns true when the EventSystem reports the default mouse pointer over a UI graphic.
    /// Safe when no EventSystem exists.
    /// </summary>
    public static bool IsOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
