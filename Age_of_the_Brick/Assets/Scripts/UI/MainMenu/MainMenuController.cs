using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private MenuNavigator navigator;

    /// <summary>Runtime/editor wiring for the panel navigator.</summary>
    public void SetNavigator(MenuNavigator value) => navigator = value;

    public void OnPlayPressed()
    {
        if (navigator == null)
        {
            Debug.LogError("[MainMenu] Navigator missing.");
            return;
        }
        navigator.Show("Lobby");
    }

    public void OnSettingsPressed()
    {
        if (navigator == null)
        {
            Debug.LogError("[MainMenu] Navigator missing.");
            return;
        }
        navigator.Show("Settings");
    }

    public void OnExitPressed()
    {
#if UNITY_EDITOR
        Debug.Log("[MainMenu] Exit requested (Editor — Application.Quit skipped).");
#else
        Application.Quit();
#endif
    }

    public void OnBackToPrincipal()
    {
        if (navigator == null) return;
        navigator.Show("Principal");
    }
}