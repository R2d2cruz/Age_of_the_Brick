using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds the main-menu Canvas/panels at runtime when the scene is still a stub
/// (or when Editor setup has not been run). Open <c>MainMenu</c> and press Play.
/// </summary>
public class MainMenuRuntimeBootstrap : MonoBehaviour
{
    [SerializeField] private MapPresetCatalogSO catalog;
    [SerializeField] private bool rebuildIfCanvasExists;

    bool _built;

    void Awake()
    {
        if (_built) return;
        if (!rebuildIfCanvasExists && FindFirstObjectByType<Canvas>() != null
            && FindFirstObjectByType<MenuNavigator>() != null)
            return;

        Build();
        _built = true;
    }

    void Build()
    {
        if (catalog == null)
            catalog = Resources.Load<MapPresetCatalogSO>("MapPresetCatalog");

        EnsureEventSystem();

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var systemsGo = new GameObject("MenuSystems");
        var navigator = systemsGo.AddComponent<MenuNavigator>();
        var mainMenu = systemsGo.AddComponent<MainMenuController>();
        var lobby = systemsGo.AddComponent<LobbyPanelController>();

        GameObject principal = CreatePanel(canvasGo.transform, "Principal", true);
        GameObject lobbyPanel = CreatePanel(canvasGo.transform, "Lobby", false);
        GameObject settings = CreatePanel(canvasGo.transform, "Settings", false);
        CreateCenteredLabel(settings.transform, "Settings — Not implemented", 28);

        CreatePrincipalUi(principal.transform, mainMenu);
        LobbySlotRowView rowPrefab = CreateSlotRowTemplate(systemsGo.transform);
        CreateLobbyUi(lobbyPanel.transform, lobby, navigator, rowPrefab);

        mainMenu.SetNavigator(navigator);
        navigator.Configure(new List<MenuNavigator.PanelEntry>
        {
            new MenuNavigator.PanelEntry { id = "Principal", root = principal },
            new MenuNavigator.PanelEntry { id = "Lobby", root = lobbyPanel },
            new MenuNavigator.PanelEntry { id = "Settings", root = settings }
        }, "Principal");

        if (catalog == null)
            Debug.LogWarning("[MainMenuRuntimeBootstrap] MapPresetCatalog not assigned; Start Match will fail until catalog is set.");
        else
            Debug.Log("[MainMenuRuntimeBootstrap] Main menu UI built.");
    }

    static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        _ = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static GameObject CreatePanel(Transform parent, string name, bool active)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        go.SetActive(active);
        return go;
    }

    static void CreatePrincipalUi(Transform parent, MainMenuController controller)
    {
        CreateCenteredLabel(parent, "Age of the Brick", 42);
        Button play = CreateButton(parent, "Play", new Vector2(0f, 40f));
        Button settings = CreateButton(parent, "Settings", new Vector2(0f, -30f));
        Button exit = CreateButton(parent, "Exit", new Vector2(0f, -100f));
        play.onClick.AddListener(controller.OnPlayPressed);
        settings.onClick.AddListener(controller.OnSettingsPressed);
        exit.onClick.AddListener(controller.OnExitPressed);
    }

    void CreateLobbyUi(Transform parent, LobbyPanelController lobby, MenuNavigator navigator, LobbySlotRowView slotPrefab)
    {
        CreateCenteredLabel(parent, "Lobby", 36, new Vector2(0f, 420f));

        Button minus = CreateButton(parent, "-", new Vector2(-120f, 320f), new Vector2(60f, 40f));
        Button plus = CreateButton(parent, "+", new Vector2(120f, 320f), new Vector2(60f, 40f));
        TextMeshProUGUI countLabel = CreateCenteredLabel(parent, "3", 24, new Vector2(0f, 320f));

        var slotListGo = new GameObject("SlotList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        slotListGo.transform.SetParent(parent, false);
        var slotRt = (RectTransform)slotListGo.transform;
        slotRt.sizeDelta = new Vector2(520f, 280f);
        slotRt.anchorMin = new Vector2(0.5f, 0.5f);
        slotRt.anchorMax = new Vector2(0.5f, 0.5f);
        slotRt.anchoredPosition = new Vector2(0f, 80f);
        var vlg = slotListGo.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 6f;
        vlg.childControlHeight = true;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;

        var mapDropdownGo = new GameObject("MapDropdown", typeof(RectTransform), typeof(TMP_Dropdown), typeof(Image));
        mapDropdownGo.transform.SetParent(parent, false);
        var mapRt = (RectTransform)mapDropdownGo.transform;
        mapRt.sizeDelta = new Vector2(400f, 40f);
        mapRt.anchorMin = new Vector2(0.5f, 0.5f);
        mapRt.anchorMax = new Vector2(0.5f, 0.5f);
        mapRt.anchoredPosition = new Vector2(0f, -180f);
        mapDropdownGo.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.25f, 1f);
        EnsureDropdownTemplate(mapDropdownGo);

        TextMeshProUGUI validation = CreateCenteredLabel(parent, "", 20, new Vector2(0f, -240f));
        validation.color = new Color(1f, 0.4f, 0.4f, 1f);
        validation.gameObject.SetActive(false);

        Button start = CreateButton(parent, "Start", new Vector2(-80f, -320f));
        Button back = CreateButton(parent, "Back", new Vector2(80f, -320f));

        lobby.Wire(
            navigator,
            catalog,
            slotListGo.transform,
            slotPrefab,
            mapDropdownGo.GetComponent<TMP_Dropdown>(),
            plus,
            minus,
            countLabel,
            validation,
            start,
            back);
        // OnEnable ran at AddComponent before Wire; refresh once refs exist.
        lobby.RefreshAfterWire();
    }

    static void EnsureDropdownTemplate(GameObject dropdownGo)
    {
        // Minimal TMP_Dropdown hierarchy so options can populate without NRE.
        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(dropdownGo.transform, false);
        Stretch((RectTransform)labelGo.transform);
        var label = labelGo.GetComponent<TextMeshProUGUI>();
        label.text = "Map";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 20;
        label.color = Color.white;

        var template = new GameObject("Template", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        template.transform.SetParent(dropdownGo.transform, false);
        template.SetActive(false);
        var templateRt = (RectTransform)template.transform;
        templateRt.anchorMin = new Vector2(0f, 0f);
        templateRt.anchorMax = new Vector2(1f, 0f);
        templateRt.pivot = new Vector2(0.5f, 1f);
        templateRt.sizeDelta = new Vector2(0f, 150f);
        template.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.18f, 1f);

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(template.transform, false);
        Stretch((RectTransform)viewport.transform);
        viewport.GetComponent<Image>().color = Color.white;
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        var contentRt = (RectTransform)content.transform;
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.sizeDelta = new Vector2(0f, 28f);

        var item = new GameObject("Item", typeof(RectTransform), typeof(Toggle));
        item.transform.SetParent(content.transform, false);
        var itemRt = (RectTransform)item.transform;
        itemRt.anchorMin = new Vector2(0f, 0.5f);
        itemRt.anchorMax = new Vector2(1f, 0.5f);
        itemRt.sizeDelta = new Vector2(0f, 28f);

        var itemLabel = new GameObject("Item Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        itemLabel.transform.SetParent(item.transform, false);
        Stretch((RectTransform)itemLabel.transform);
        var itemTmp = itemLabel.GetComponent<TextMeshProUGUI>();
        itemTmp.fontSize = 18;
        itemTmp.color = Color.white;
        itemTmp.alignment = TextAlignmentOptions.Left;

        var scroll = template.GetComponent<ScrollRect>();
        scroll.content = contentRt;
        scroll.viewport = (RectTransform)viewport.transform;

        var dropdown = dropdownGo.GetComponent<TMP_Dropdown>();
        dropdown.captionText = label;
        dropdown.itemText = itemTmp;
        dropdown.template = templateRt;
    }

    static LobbySlotRowView CreateSlotRowTemplate(Transform hideUnder)
    {
        var root = new GameObject("LobbySlotRowTemplate", typeof(RectTransform), typeof(LayoutElement), typeof(LobbySlotRowView));
        root.transform.SetParent(hideUnder, false);
        root.SetActive(false);
        var layout = root.GetComponent<LayoutElement>();
        layout.preferredHeight = 44f;
        layout.minHeight = 44f;

        TextMeshProUGUI nameLabel = CreateChildText(root.transform, "PlayerLabel", "Player 1", TextAlignmentOptions.MidlineLeft);
        var labelRt = (RectTransform)nameLabel.transform;
        labelRt.anchorMin = new Vector2(0f, 0.5f);
        labelRt.anchorMax = new Vector2(0.35f, 0.5f);
        labelRt.offsetMin = new Vector2(8f, -18f);
        labelRt.offsetMax = new Vector2(0f, 18f);

        var toggleGo = new GameObject("ControllerToggle", typeof(RectTransform), typeof(Image), typeof(Button));
        toggleGo.transform.SetParent(root.transform, false);
        var toggleRt = (RectTransform)toggleGo.transform;
        toggleRt.anchorMin = new Vector2(0.38f, 0.5f);
        toggleRt.anchorMax = new Vector2(0.62f, 0.5f);
        toggleRt.offsetMin = new Vector2(0f, -18f);
        toggleRt.offsetMax = new Vector2(0f, 18f);
        toggleGo.GetComponent<Image>().color = new Color(0.25f, 0.3f, 0.35f, 1f);
        TextMeshProUGUI controllerLabel = CreateChildText(toggleGo.transform, "Label", "Human", TextAlignmentOptions.Center);

        var colorGo = new GameObject("ColorButton", typeof(RectTransform), typeof(Image), typeof(Button));
        colorGo.transform.SetParent(root.transform, false);
        var colorRt = (RectTransform)colorGo.transform;
        colorRt.anchorMin = new Vector2(0.65f, 0.5f);
        colorRt.anchorMax = new Vector2(0.95f, 0.5f);
        colorRt.offsetMin = new Vector2(0f, -18f);
        colorRt.offsetMax = new Vector2(0f, 18f);
        colorGo.GetComponent<Image>().color = new Color(0.25f, 0.3f, 0.35f, 1f);
        var swatchGo = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
        swatchGo.transform.SetParent(colorGo.transform, false);
        Stretch((RectTransform)swatchGo.transform);
        Image swatch = swatchGo.GetComponent<Image>();
        swatch.color = Color.blue;

        var row = root.GetComponent<LobbySlotRowView>();
        row.WireWidgets(
            nameLabel,
            toggleGo.GetComponent<Button>(),
            controllerLabel,
            colorGo.GetComponent<Button>(),
            swatch);
        return row;
    }

    static TextMeshProUGUI CreateCenteredLabel(Transform parent, string text, int fontSize, Vector2? position = null)
    {
        TextMeshProUGUI label = CreateChildText(parent, "Label", text, TextAlignmentOptions.Center, fontSize);
        var rt = (RectTransform)label.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(800f, 80f);
        rt.anchoredPosition = position ?? Vector2.zero;
        return label;
    }

    static TextMeshProUGUI CreateChildText(Transform parent, string name, string text, TextAlignmentOptions align, int fontSize = 22)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        return tmp;
    }

    static Button CreateButton(Transform parent, string label, Vector2 position, Vector2? size = null)
    {
        Vector2 sizeDelta = size ?? new Vector2(220f, 48f);
        var go = new GameObject($"{label}Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = position;
        go.GetComponent<Image>().color = new Color(0.22f, 0.38f, 0.55f, 1f);
        CreateChildText(go.transform, "Text", label, TextAlignmentOptions.Center);
        return go.GetComponent<Button>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
