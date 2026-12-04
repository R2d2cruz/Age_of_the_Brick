using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LobbyPanelController : MonoBehaviour
{
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private MapPresetCatalogSO catalog;
    [SerializeField] private Transform slotListRoot;
    [SerializeField] private LobbySlotRowView slotRowPrefab;
    [SerializeField] private TMP_Dropdown mapDropdown;
    [SerializeField] private Button plusPlayersButton;
    [SerializeField] private Button minusPlayersButton;
    [SerializeField] private TextMeshProUGUI playerCountLabel;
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

    /// <summary>Assigns lobby UI references built at runtime or by Editor setup.</summary>
    public void Wire(
        MenuNavigator menuNavigator,
        MapPresetCatalogSO mapCatalog,
        Transform slotsRoot,
        LobbySlotRowView rowPrefab,
        TMP_Dropdown dropdown,
        Button plusButton,
        Button minusButton,
        TextMeshProUGUI countLabel,
        TextMeshProUGUI validation,
        Button start,
        Button back)
    {
        navigator = menuNavigator;
        catalog = mapCatalog;
        slotListRoot = slotsRoot;
        slotRowPrefab = rowPrefab;
        mapDropdown = dropdown;
        plusPlayersButton = plusButton;
        minusPlayersButton = minusButton;
        playerCountLabel = countLabel;
        validationLabel = validation;
        startButton = start;
        backButton = back;
    }

    void OnEnable()
    {
        if (slotListRoot == null || slotRowPrefab == null)
            return;
        RebuildRows();
        WireUi();
        PopulateMapDropdown();
        ClearValidation();
    }

    /// <summary>Refresh lobby after runtime Wire when the panel is already active.</summary>
    public void RefreshAfterWire()
    {
        if (!isActiveAndEnabled) return;
        OnEnable();
    }

    void WireUi()
    {
        if (plusPlayersButton != null)
        {
            plusPlayersButton.onClick.RemoveAllListeners();
            plusPlayersButton.onClick.AddListener(() => SetPlayerCount(_playerCount + 1));
        }
        if (minusPlayersButton != null)
        {
            minusPlayersButton.onClick.RemoveAllListeners();
            minusPlayersButton.onClick.AddListener(() => SetPlayerCount(_playerCount - 1));
        }
        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(OnStart);
        }
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => navigator.Show("Principal"));
        }
        if (mapDropdown != null)
        {
            mapDropdown.onValueChanged.RemoveAllListeners();
            mapDropdown.onValueChanged.AddListener(OnMapChanged);
        }
    }

    void SetPlayerCount(int count)
    {
        _playerCount = Mathf.Clamp(count, 2, 8);
        RebuildRows();
    }

    void RebuildRows()
    {
        for (int i = slotListRoot.childCount - 1; i >= 0; i--)
            Destroy(slotListRoot.GetChild(i).gameObject);
        _rows.Clear();

        for (int id = 1; id <= _playerCount; id++)
        {
            LobbySlotRowView row = Instantiate(slotRowPrefab, slotListRoot);
            var controller = id == 1 ? PlayerControllerType.Human : PlayerControllerType.AI;
            int colorIndex = (id - 1) % colorPalette.Length;
            row.Bind(id, controller, colorIndex, colorPalette);
            row.OnChanged = _ => ClearValidation();
            _rows.Add(row);
        }
        if (playerCountLabel != null)
            playerCountLabel.text = _playerCount.ToString();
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
        mapDropdown.value = 0;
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