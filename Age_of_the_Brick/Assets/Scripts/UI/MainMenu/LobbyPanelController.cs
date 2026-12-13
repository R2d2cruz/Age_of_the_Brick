using System;
using System.Collections.Generic;
using AgeOfTheBrick.MapGeneration;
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
    [SerializeField] private CivilizationCatalogSO civilizationCatalog;
    [SerializeField] private Transform slotListRoot;
    [SerializeField] private LobbySlotRowView slotRowPrefab;
    [SerializeField] private TMP_Dropdown mapDropdown;
    [SerializeField] private TMP_Dropdown playerCountDropdown;
    [Tooltip("Optional. Shown only for presets with usesGenerator. Empty = random seed.")]
    [SerializeField] private TMP_InputField seedInput;
    [SerializeField] private TextMeshProUGUI validationLabel;
    [SerializeField] private Button startButton;
    [SerializeField] private Button backButton;
    [Tooltip("Shared with PlayerManager so lobby colors and in-world materials cannot drift apart.")]
    [SerializeField] private PlayerColorPaletteSO colorPalette;

    readonly List<LobbySlotRowView> _rows = new List<LobbySlotRowView>();
    readonly Dictionary<int, string> _preservedCivilizationIds = new Dictionary<int, string>();
    int _playerCount = 3;
    MapPresetId _preset = MapPresetId.Standard;

    void OnEnable()
    {
        if (slotListRoot == null || slotRowPrefab == null)
            return;
        EnsureValidationLabel();
        EnsureTemplateOutsideList();
        if (slotRowPrefab != null)
            slotRowPrefab.EnsureCivilizationDropdown();
        WireUi();
        PopulateMapDropdown();
        ApplyPresetPlayerCap(rebuildRows: true);
        RefreshSeedFieldVisibility();
        RefreshCivilizationWarning();
    }

    void EnsureValidationLabel()
    {
        if (validationLabel != null)
            return;

        Transform parent = startButton != null
            ? startButton.transform.parent
            : (slotListRoot != null ? slotListRoot.parent : transform);
        var go = new GameObject("Validation", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(720f, 40f);
        rt.anchoredPosition = new Vector2(0f, 72f);
        validationLabel = go.GetComponent<TextMeshProUGUI>();
        validationLabel.alignment = TextAlignmentOptions.Center;
        validationLabel.fontSize = 20;
        validationLabel.color = new Color(1f, 0.85f, 0.35f, 1f);
        go.SetActive(false);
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

    int GetCurrentPresetMaxPlayers()
    {
        if (catalog != null && catalog.TryGet(_preset, out MapPresetDefinition def) && def != null)
            return def.ResolveMaxPlayers();
        return 8;
    }

    void ApplyPresetPlayerCap(bool rebuildRows)
    {
        int max = GetCurrentPresetMaxPlayers();
        EnsurePlayerCountOptions(max);
        if (rebuildRows)
            RebuildRows();
    }

    void RefreshSeedFieldVisibility()
    {
        if (seedInput == null)
            return;

        bool show = catalog != null &&
                    catalog.TryGet(_preset, out MapPresetDefinition def) &&
                    def != null &&
                    def.usesGenerator;
        seedInput.gameObject.SetActive(show);
    }

    void EnsurePlayerCountOptions(int maxPlayersInclusive)
    {
        if (playerCountDropdown == null) return;
        int max = MapPresetPlayerLimits.ResolveMaxPlayers(maxPlayersInclusive);
        playerCountDropdown.ClearOptions();
        var options = new List<string>();
        for (int n = 2; n <= max; n++)
            options.Add(n.ToString());
        playerCountDropdown.AddOptions(options);
        _playerCount = MapPresetPlayerLimits.ClampPlayerCount(_playerCount, max);
        int index = Mathf.Clamp(_playerCount - 2, 0, options.Count - 1);
        playerCountDropdown.SetValueWithoutNotify(index);
        playerCountDropdown.RefreshShownValue();
    }

    void OnPlayerCountChanged(int dropdownIndex)
    {
        int max = GetCurrentPresetMaxPlayers();
        _playerCount = MapPresetPlayerLimits.ClampPlayerCount(dropdownIndex + 2, max);
        RebuildRows();
        RefreshCivilizationWarning();
    }

    void SyncCountFromDropdown()
    {
        if (playerCountDropdown == null) return;
        int max = GetCurrentPresetMaxPlayers();
        _playerCount = MapPresetPlayerLimits.ClampPlayerCount(playerCountDropdown.value + 2, max);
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

        _preservedCivilizationIds.Clear();
        for (int i = 0; i < _rows.Count; i++)
        {
            LobbySlotRowView existing = _rows[i];
            if (existing == null || string.IsNullOrEmpty(existing.CivilizationId))
                continue;
            _preservedCivilizationIds[existing.PlayerId] = existing.CivilizationId;
        }

        // DestroyImmediate so old cards do not linger in the layout for a frame (Destroy is deferred).
        for (int i = slotListRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = slotListRoot.GetChild(i);
            if (slotRowPrefab != null && child.gameObject == slotRowPrefab.gameObject)
                continue;
            DestroyImmediate(child.gameObject);
        }
        _rows.Clear();

        string defaultCivId = civilizationCatalog != null
            ? civilizationCatalog.GetDefaultCivilizationId()
            : "default";

        // Match slots are always playerId 1…N (never 0 — reserved neutral).
        for (int id = 1; id <= _playerCount; id++)
        {
            LobbySlotRowView row = Instantiate(slotRowPrefab, slotListRoot);
            row.gameObject.SetActive(true);
            row.name = $"Player{id}";
            var controller = id == 1 ? PlayerControllerType.Human : PlayerControllerType.AI;
            int paletteCount = colorPalette != null ? colorPalette.Count : 0;
            int colorIndex = paletteCount > 0 ? (id - 1) % paletteCount : id - 1;
            if (!_preservedCivilizationIds.TryGetValue(id, out string civId) || string.IsNullOrEmpty(civId))
                civId = defaultCivId;
            row.Bind(id, controller, colorIndex, colorPalette, civilizationCatalog, civId);
            row.OnChanged = _ => RefreshCivilizationWarning();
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
        ApplyPresetPlayerCap(rebuildRows: true);
        RefreshSeedFieldVisibility();
        RefreshCivilizationWarning();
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
                colorIndex = row.ColorIndex,
                civilizationId = row.CivilizationId
            });
        }
        return cfg;
    }

    void OnStart()
    {
        MatchConfig cfg = BuildConfigFromUi();
        if (!cfg.TryValidate(civilizationCatalog, out string error))
        {
            ShowValidation(error);
            return;
        }

        if (catalog == null || !catalog.TryGet(cfg.mapPresetId, out MapPresetDefinition def) || !def.isPlayable)
        {
            ShowValidation("Selected map is not available yet.");
            return;
        }

        if (!MapPresetPlayerLimits.FitsPlayerCap(cfg.slots.Count, def.ResolveMaxPlayers()))
        {
            ShowValidation($"This map supports at most {def.ResolveMaxPlayers()} players.");
            return;
        }

        if (string.IsNullOrEmpty(def.sceneName))
        {
            ShowValidation("Map scene is missing.");
            return;
        }

        if (def.usesGenerator)
        {
            string seedText = seedInput != null ? seedInput.text : string.Empty;
            cfg.mapSeed = MapSeedResolver.Resolve(seedText, () => new System.Random().Next(), out bool rolled);
            cfg.useRandomSeed = rolled;
            Debug.Log($"[Lobby] Map seed {cfg.mapSeed} ({(rolled ? "random" : "from input")}).");
        }

        GameSession.EnsureExists().SetConfig(cfg);
        SceneManager.LoadScene(def.sceneName);
    }

    void RefreshCivilizationWarning()
    {
        MatchConfig cfg = BuildConfigFromUi();
        string warning = MatchConfig.BuildCivilizationCapWarning(cfg.slots, civilizationCatalog);
        if (string.IsNullOrEmpty(warning))
        {
            ClearValidation();
            return;
        }

        ShowValidation(warning);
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
