using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Match lobby: player-count dropdown, map dropdown, dynamic slot rows, Start/Back.
/// Matches the MainMenu scene skeleton (PlayerNumber, MapSize, PlayersContainers, Jugar).
/// </summary>
public class LobbyPanelController : MonoBehaviour
{
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private MapPresetCatalogSO catalog;
    [SerializeField] private Transform slotListRoot;
    [SerializeField] private LobbySlotRowView slotRowPrefab;
    [SerializeField] private TMP_Dropdown mapDropdown;
    [SerializeField] private TMP_Dropdown playerCountDropdown;
    [SerializeField] private TextMeshProUGUI validationLabel;
    [SerializeField] private Button startButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Color[] colorPalette = new Color[]
    {
        Color.blue, Color.red, Color.green, Color.yellow,
        Color.cyan, Color.magenta, new Color(1f, 0.5f, 0f), Color.white
    };

    readonly List<LobbySlotRowView> _rows = new List<LobbySlotRowView>();
    int _playerCount = 3;
    MapPresetId _preset = MapPresetId.Standard;

    void OnEnable()
    {
        if (slotListRoot == null || slotRowPrefab == null)
            return;
        EnsureTemplateOutsideList();
        EnsurePlayerCountOptions();
        SyncCountFromDropdown();
        RebuildRows();
        WireUi();
        PopulateMapDropdown();
        ClearValidation();
    }

    void WireUi()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(OnStart);
        }
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() =>
            {
                if (navigator != null) navigator.Show("Principal");
            });
        }
        if (mapDropdown != null)
        {
            mapDropdown.onValueChanged.RemoveAllListeners();
            mapDropdown.onValueChanged.AddListener(OnMapChanged);
        }
        if (playerCountDropdown != null)
        {
            playerCountDropdown.onValueChanged.RemoveAllListeners();
            playerCountDropdown.onValueChanged.AddListener(OnPlayerCountChanged);
        }
    }

    void EnsurePlayerCountOptions()
    {
        if (playerCountDropdown == null) return;
        playerCountDropdown.ClearOptions();
        var options = new List<string>();
        for (int n = 2; n <= 8; n++)
            options.Add(n.ToString());
        playerCountDropdown.AddOptions(options);
        int index = Mathf.Clamp(_playerCount - 2, 0, 6);
        playerCountDropdown.SetValueWithoutNotify(index);
        playerCountDropdown.RefreshShownValue();
    }

    void OnPlayerCountChanged(int dropdownIndex)
    {
        _playerCount = Mathf.Clamp(dropdownIndex + 2, 2, 8);
        RebuildRows();
        ClearValidation();
    }

    void SyncCountFromDropdown()
    {
        if (playerCountDropdown == null) return;
        _playerCount = Mathf.Clamp(playerCountDropdown.value + 2, 2, 8);
    }

    /// <summary>
    /// Keep the row template out of PlayersContainers so LayoutGroup never shows an extra card.
    /// </summary>
    void EnsureTemplateOutsideList()
    {
        if (slotRowPrefab == null || slotListRoot == null) return;
        Transform template = slotRowPrefab.transform;
        if (template.parent == slotListRoot)
            template.SetParent(transform, false);
        slotRowPrefab.gameObject.SetActive(false);
    }

    void RebuildRows()
    {
        EnsureTemplateOutsideList();
        SyncCountFromDropdown();

        // DestroyImmediate so old cards do not linger in the layout for a frame (Destroy is deferred).
        for (int i = slotListRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = slotListRoot.GetChild(i);
            if (slotRowPrefab != null && child.gameObject == slotRowPrefab.gameObject)
                continue;
            DestroyImmediate(child.gameObject);
        }
        _rows.Clear();

        // Match slots are always playerId 1…N (never 0 — reserved neutral).
        for (int id = 1; id <= _playerCount; id++)
        {
            LobbySlotRowView row = Instantiate(slotRowPrefab, slotListRoot);
            row.gameObject.SetActive(true);
            row.name = $"Player{id}";
            var controller = id == 1 ? PlayerControllerType.Human : PlayerControllerType.AI;
            int colorIndex = (id - 1) % colorPalette.Length;
            row.Bind(id, controller, colorIndex, colorPalette);
            row.OnChanged = _ => ClearValidation();
            _rows.Add(row);
        }
    }

    void PopulateMapDropdown()
    {
        if (mapDropdown == null || catalog == null) return;
        mapDropdown.ClearOptions();
        var options = new List<TMP_Dropdown.OptionData>();
        foreach (MapPresetDefinition def in catalog.Presets)
        {
            string label = def.isPlayable ? def.displayName : $"{def.displayName} (Coming soon)";
            options.Add(new TMP_Dropdown.OptionData(label));
        }
        mapDropdown.AddOptions(options);
        mapDropdown.SetValueWithoutNotify(0);
        mapDropdown.RefreshShownValue();
        _preset = catalog.Presets.Count > 0 ? catalog.Presets[0].id : MapPresetId.Standard;
    }

    void OnMapChanged(int index)
    {
        if (catalog == null || index < 0 || index >= catalog.Presets.Count) return;
        _preset = catalog.Presets[index].id;
        ClearValidation();
    }

    MatchConfig BuildConfigFromUi()
    {
        var cfg = new MatchConfig { mapPresetId = _preset, slots = new List<PlayerSlotConfig>() };
        for (int i = 0; i < _rows.Count; i++)
        {
            LobbySlotRowView row = _rows[i];
            cfg.slots.Add(new PlayerSlotConfig
            {
                playerId = row.PlayerId,
                controller = row.Controller,
                colorIndex = row.ColorIndex
            });
        }
        return cfg;
    }

    void OnStart()
    {
        MatchConfig cfg = BuildConfigFromUi();
        if (!cfg.TryValidate(out string error))
        {
            ShowValidation(error);
            return;
        }

        if (catalog == null || !catalog.TryGet(cfg.mapPresetId, out MapPresetDefinition def) || !def.isPlayable)
        {
            ShowValidation("Selected map is not available yet.");
            return;
        }

        if (string.IsNullOrEmpty(def.sceneName))
        {
            ShowValidation("Map scene is missing.");
            return;
        }

        GameSession.EnsureExists().SetConfig(cfg);
        SceneManager.LoadScene(def.sceneName);
    }

    void ShowValidation(string message)
    {
        if (validationLabel != null)
        {
            validationLabel.gameObject.SetActive(true);
            validationLabel.text = message;
        }
        Debug.LogWarning($"[Lobby] {message}");
    }

    void ClearValidation()
    {
        if (validationLabel != null)
        {
            validationLabel.text = string.Empty;
            validationLabel.gameObject.SetActive(false);
        }
    }
}
