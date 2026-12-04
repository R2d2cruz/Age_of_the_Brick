using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One lobby player row. Scene skeleton uses PlayerId label + Colors dropdown;
/// optional Human/AI control via button or dropdown.
/// </summary>
public class LobbySlotRowView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private TMP_Dropdown colorDropdown;
    [SerializeField] private Button controllerToggle;
    [SerializeField] private TextMeshProUGUI controllerLabel;
    [SerializeField] private TMP_Dropdown controllerDropdown;

    public int PlayerId { get; private set; }
    public PlayerControllerType Controller { get; private set; }
    public int ColorIndex { get; private set; }

    public System.Action<LobbySlotRowView> OnChanged;

    Color[] _palette;

    public void Bind(int playerId, PlayerControllerType controller, int colorIndex, Color[] palette)
    {
        PlayerId = playerId;
        Controller = controller;
        ColorIndex = Mathf.Max(0, colorIndex);
        _palette = palette;

        if (label != null)
            label.text = $"Player {playerId}";

        SetupColorDropdown();
        SetupControllerWidgets();
        Refresh();
    }

    void SetupColorDropdown()
    {
        if (colorDropdown == null || _palette == null) return;

        colorDropdown.onValueChanged.RemoveAllListeners();
        colorDropdown.ClearOptions();
        var options = new System.Collections.Generic.List<TMP_Dropdown.OptionData>();
        for (int i = 0; i < _palette.Length; i++)
            options.Add(new TMP_Dropdown.OptionData($"Color {i + 1}"));
        colorDropdown.AddOptions(options);
        colorDropdown.value = Mathf.Clamp(ColorIndex, 0, _palette.Length - 1);
        colorDropdown.RefreshShownValue();
        ApplyDropdownCaptionColor();
        colorDropdown.onValueChanged.AddListener(OnColorChanged);
    }

    void SetupControllerWidgets()
    {
        if (controllerDropdown != null)
        {
            controllerDropdown.onValueChanged.RemoveAllListeners();
            controllerDropdown.ClearOptions();
            controllerDropdown.AddOptions(new System.Collections.Generic.List<string> { "Human", "AI" });
            controllerDropdown.value = Controller == PlayerControllerType.Human ? 0 : 1;
            controllerDropdown.RefreshShownValue();
            controllerDropdown.onValueChanged.AddListener(OnControllerDropdownChanged);
            return;
        }

        if (controllerToggle != null)
        {
            controllerToggle.onClick.RemoveAllListeners();
            controllerToggle.onClick.AddListener(ToggleController);
        }
    }

    void OnColorChanged(int index)
    {
        ColorIndex = index;
        ApplyDropdownCaptionColor();
        OnChanged?.Invoke(this);
    }

    void OnControllerDropdownChanged(int index)
    {
        Controller = index == 0 ? PlayerControllerType.Human : PlayerControllerType.AI;
        Refresh();
        OnChanged?.Invoke(this);
    }

    void ToggleController()
    {
        Controller = Controller == PlayerControllerType.Human
            ? PlayerControllerType.AI
            : PlayerControllerType.Human;
        Refresh();
        OnChanged?.Invoke(this);
    }

    void Refresh()
    {
        if (controllerLabel != null)
            controllerLabel.text = Controller.ToString();
        if (controllerDropdown != null)
            controllerDropdown.SetValueWithoutNotify(Controller == PlayerControllerType.Human ? 0 : 1);
        ApplyDropdownCaptionColor();
    }

    void ApplyDropdownCaptionColor()
    {
        if (colorDropdown == null || _palette == null || _palette.Length == 0) return;
        int i = Mathf.Clamp(ColorIndex, 0, _palette.Length - 1);
        if (colorDropdown.captionText != null)
            colorDropdown.captionText.color = _palette[i];
    }
}
