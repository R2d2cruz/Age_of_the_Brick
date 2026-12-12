using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One lobby player row: id label, color, optional controller, civilization dropdown.
/// </summary>
public class LobbySlotRowView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private TMP_Dropdown colorDropdown;
    [SerializeField] private Button controllerToggle;
    [SerializeField] private TextMeshProUGUI controllerLabel;
    [SerializeField] private TMP_Dropdown controllerDropdown;
    [SerializeField] private TMP_Dropdown civilizationDropdown;

    public int PlayerId { get; private set; }
    public PlayerControllerType Controller { get; private set; }
    public int ColorIndex { get; private set; }
    public string CivilizationId { get; private set; }

    public System.Action<LobbySlotRowView> OnChanged;

    PlayerColorPaletteSO _palette;
    readonly List<string> _civilizationIds = new List<string>();

    /// <summary>
    /// Ensures a civilization dropdown exists by cloning the color dropdown when needed.
    /// </summary>
    public void EnsureCivilizationDropdown()
    {
        if (civilizationDropdown != null)
            return;
        if (colorDropdown == null)
            return;

        GameObject clone = Instantiate(colorDropdown.gameObject, transform);
        clone.name = "Civilization";
        civilizationDropdown = clone.GetComponent<TMP_Dropdown>();
        if (civilizationDropdown == null)
            return;

        RectTransform colorRt = colorDropdown.transform as RectTransform;
        RectTransform civRt = clone.transform as RectTransform;
        if (colorRt != null && civRt != null)
        {
            // Place to the left of the color dropdown when both use right-anchored layouts.
            civRt.anchorMin = colorRt.anchorMin;
            civRt.anchorMax = colorRt.anchorMax;
            civRt.pivot = colorRt.pivot;
            civRt.sizeDelta = colorRt.sizeDelta;
            Vector2 pos = colorRt.anchoredPosition;
            float width = Mathf.Abs(colorRt.rect.width);
            if (width < 1f)
                width = Mathf.Abs(colorRt.sizeDelta.x);
            if (width < 1f)
                width = 160f;
            civRt.anchoredPosition = new Vector2(pos.x - width - 12f, pos.y);
        }
    }

    /// <summary>
    /// Binds the row to a slot. <paramref name="palette"/> supplies the color dropdown labels and caption colors.
    /// </summary>
    public void Bind(
        int playerId,
        PlayerControllerType controller,
        int colorIndex,
        PlayerColorPaletteSO palette,
        CivilizationCatalogSO civilizationCatalog,
        string civilizationId)
    {
        EnsureCivilizationDropdown();

        PlayerId = playerId;
        Controller = controller;
        ColorIndex = Mathf.Max(0, colorIndex);
        _palette = palette;
        CivilizationId = civilizationId;

        if (label != null)
            label.text = $"Player {playerId}";

        SetupColorDropdown();
        SetupControllerWidgets();
        SetupCivilizationDropdown(civilizationCatalog);
        Refresh();
    }

    void SetupCivilizationDropdown(CivilizationCatalogSO catalog)
    {
        if (civilizationDropdown == null)
            return;

        civilizationDropdown.onValueChanged.RemoveAllListeners();
        civilizationDropdown.ClearOptions();
        _civilizationIds.Clear();

        var options = new List<TMP_Dropdown.OptionData>();
        if (catalog != null && catalog.civilizations != null)
        {
            for (int i = 0; i < catalog.civilizations.Count; i++)
            {
                CivilizationSO civ = catalog.civilizations[i];
                if (civ == null || string.IsNullOrEmpty(civ.id))
                    continue;
                _civilizationIds.Add(civ.id);
                string labelText = string.IsNullOrEmpty(civ.displayName) ? civ.id : civ.displayName;
                options.Add(new TMP_Dropdown.OptionData(labelText));
            }
        }

        if (options.Count == 0)
        {
            _civilizationIds.Add("default");
            options.Add(new TMP_Dropdown.OptionData("Default"));
        }

        civilizationDropdown.AddOptions(options);

        int selected = 0;
        if (!string.IsNullOrEmpty(CivilizationId))
        {
            int idx = _civilizationIds.IndexOf(CivilizationId);
            if (idx >= 0)
                selected = idx;
        }

        CivilizationId = _civilizationIds[selected];
        civilizationDropdown.SetValueWithoutNotify(selected);
        civilizationDropdown.RefreshShownValue();
        civilizationDropdown.onValueChanged.AddListener(OnCivilizationChanged);
    }

    void SetupColorDropdown()
    {
        if (colorDropdown == null || _palette == null) return;

        colorDropdown.onValueChanged.RemoveAllListeners();
        colorDropdown.ClearOptions();
        var options = new List<TMP_Dropdown.OptionData>();
        for (int i = 0; i < _palette.Count; i++)
            options.Add(new TMP_Dropdown.OptionData(_palette.GetDisplayName(i)));
        colorDropdown.AddOptions(options);
        colorDropdown.value = Mathf.Clamp(ColorIndex, 0, Mathf.Max(0, _palette.Count - 1));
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
            controllerDropdown.AddOptions(new List<string> { "Human", "AI" });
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

    void OnCivilizationChanged(int index)
    {
        if (index < 0 || index >= _civilizationIds.Count)
            return;
        CivilizationId = _civilizationIds[index];
        OnChanged?.Invoke(this);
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
        if (colorDropdown == null || _palette == null || _palette.Count == 0) return;
        int i = Mathf.Clamp(ColorIndex, 0, _palette.Count - 1);
        if (colorDropdown.captionText != null)
            colorDropdown.captionText.color = _palette.GetColor(i, Color.white);
    }
}
