using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LobbySlotRowView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Button controllerToggle;
    [SerializeField] private TextMeshProUGUI controllerLabel;
    [SerializeField] private Button colorButton;
    [SerializeField] private Image colorSwatch;

    public int PlayerId { get; private set; }
    public PlayerControllerType Controller { get; private set; }
    public int ColorIndex { get; private set; }

    public System.Action<LobbySlotRowView> OnChanged;

    Color[] _palette;

    public void Bind(int playerId, PlayerControllerType controller, int colorIndex, Color[] palette)
    {
        PlayerId = playerId;
        Controller = controller;
        ColorIndex = colorIndex;
        _palette = palette;
        if (label != null) label.text = $"Player {playerId}";
        Refresh();
        if (controllerToggle != null)
        {
            controllerToggle.onClick.RemoveAllListeners();
            controllerToggle.onClick.AddListener(ToggleController);
        }
        if (colorButton != null)
        {
            colorButton.onClick.RemoveAllListeners();
            colorButton.onClick.AddListener(CycleColor);
        }
    }

    void ToggleController()
    {
        Controller = Controller == PlayerControllerType.Human
            ? PlayerControllerType.AI
            : PlayerControllerType.Human;
        Refresh();
        OnChanged?.Invoke(this);
    }

    void CycleColor()
    {
        if (_palette == null || _palette.Length == 0) return;
        ColorIndex = (ColorIndex + 1) % _palette.Length;
        Refresh();
        OnChanged?.Invoke(this);
    }

    void Refresh()
    {
        if (controllerLabel != null)
            controllerLabel.text = Controller.ToString();
        if (colorSwatch != null && _palette != null && ColorIndex >= 0 && ColorIndex < _palette.Length)
            colorSwatch.color = _palette[ColorIndex];
    }
}