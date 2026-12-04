using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private MenuNavigator navigator;

    public void OnPlayPressed() => navigator.Show("Lobby");

    public void OnSettingsPressed() => navigator.Show("Settings");

    public void OnExitPressed()
    {
#if UNITY_EDITOR
        Debug.Log("[MainMenu] Exit requested (Editor — Application.Quit skipped).");
#else
        Application.Quit();
#endif
    }

    public void OnBackToPrincipal() => navigator.Show("Principal");
}