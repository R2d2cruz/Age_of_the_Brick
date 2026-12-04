#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds <c>Assets/Scenes/MainMenu.unity</c>, <c>LobbySlotRow</c> prefab, and wires menu controllers.
/// </summary>
public static class MainMenuSceneSetup
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string SlotRowPrefabPath = "Assets/Prefabs/UI/LobbySlotRow.prefab";
    const string CatalogPath = "Assets/Data/Match/MapPresetCatalog.asset";

    [MenuItem("Age of the Brick/Setup/Create Main Menu Scene")]
    public static void CreateMainMenuSceneFromMenu() => CreateMainMenuScene();

    /// <summary>Entry point for Unity batchmode: -executeMethod MainMenuSceneSetup.CreateMainMenuSceneBatch</summary>
    public static void CreateMainMenuSceneBatch()
    {
        CreateMainMenuScene();
        EditorApplication.Exit(0);
    }

    public static void CreateMainMenuScene()
    {
        EnsureFolders();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraGo.tag = "MainCamera";
        var cam = cameraGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.14f, 0.18f, 1f);
        cam.orthographic = false;
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);

        _ = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var systemsGo = new GameObject("MenuSystems");
        var navigator = systemsGo.AddComponent<MenuNavigator>();
        var mainMenuController = systemsGo.AddComponent<MainMenuController>();
        var lobbyController = systemsGo.AddComponent<LobbyPanelController>();

        var principal = CreatePanel(canvasGo.transform, "Principal", true);
        var lobby = CreatePanel(canvasGo.transform, "Lobby", false);
        var settings = CreatePanel(canvasGo.transform, "Settings", false);
        CreateCenteredLabel(settings.transform, "Settings — Not implemented", 28);

        CreatePrincipalUi(principal.transform, mainMenuController);
        var slotRowPrefab = CreateOrUpdateSlotRowPrefab();
        CreateLobbyUi(lobby.transform, lobbyController, navigator, slotRowPrefab);

        WireNavigator(navigator, principal, lobby, settings);
        WireMainMenuController(mainMenuController, navigator);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"MainMenuSceneSetup: saved {ScenePath} and {SlotRowPrefabPath}.");
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Match"))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Match");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        }
    }

    static GameObject CreatePanel(Transform parent, string name, bool active)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        var img = go.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.55f);
        go.SetActive(active);
        return go;
    }

    static void CreatePrincipalUi(Transform parent, MainMenuController controller)
    {
        CreateCenteredLabel(parent, "Age of the Brick", 42);
        var play = CreateButton(parent, "Play", new Vector2(0f, 40f));
        var settings = CreateButton(parent, "Settings", new Vector2(0f, -30f));
        var exit = CreateButton(parent, "Exit", new Vector2(0f, -100f));
        UnityEventTools.AddPersistentListener(play.onClick, controller.OnPlayPressed);
        UnityEventTools.AddPersistentListener(settings.onClick, controller.OnSettingsPressed);
        UnityEventTools.AddPersistentListener(exit.onClick, controller.OnExitPressed);
    }

    static void CreateLobbyUi(Transform parent, LobbyPanelController lobby, MenuNavigator navigator, LobbySlotRowView slotPrefab)
    {
        CreateCenteredLabel(parent, "Lobby", 36, new Vector2(0f, 420f));

        var minus = CreateButton(parent, "-", new Vector2(-120f, 320f), new Vector2(60f, 40f));
        var plus = CreateButton(parent, "+", new Vector2(120f, 320f), new Vector2(60f, 40f));
        var countLabel = CreateCenteredLabel(parent, "3", 24, new Vector2(0f, 320f));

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

        var mapDropdownGo = new GameObject("MapDropdown", typeof(RectTransform), typeof(TMP_Dropdown), typeof(Image));
        mapDropdownGo.transform.SetParent(parent, false);
        var mapRt = (RectTransform)mapDropdownGo.transform;
        mapRt.sizeDelta = new Vector2(400f, 40f);
        mapRt.anchorMin = new Vector2(0.5f, 0.5f);
        mapRt.anchorMax = new Vector2(0.5f, 0.5f);
        mapRt.anchoredPosition = new Vector2(0f, -180f);
        mapDropdownGo.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.25f, 1f);

        var validation = CreateCenteredLabel(parent, "", 20, new Vector2(0f, -240f));
        validation.color = new Color(1f, 0.4f, 0.4f, 1f);
        validation.gameObject.SetActive(false);

        var start = CreateButton(parent, "Start", new Vector2(-80f, -320f));
        var back = CreateButton(parent, "Back", new Vector2(80f, -320f));

        var so = new SerializedObject(lobby);
        so.FindProperty("navigator").objectReferenceValue = navigator;
        so.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MapPresetCatalogSO>(CatalogPath);
        so.FindProperty("slotListRoot").objectReferenceValue = slotListGo.transform;
        so.FindProperty("slotRowPrefab").objectReferenceValue = slotPrefab;
        so.FindProperty("mapDropdown").objectReferenceValue = mapDropdownGo.GetComponent<TMP_Dropdown>();
        so.FindProperty("plusPlayersButton").objectReferenceValue = plus;
        so.FindProperty("minusPlayersButton").objectReferenceValue = minus;
        so.FindProperty("playerCountLabel").objectReferenceValue = countLabel;
        so.FindProperty("validationLabel").objectReferenceValue = validation;
        so.FindProperty("startButton").objectReferenceValue = start;
        so.FindProperty("backButton").objectReferenceValue = back;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static LobbySlotRowView CreateOrUpdateSlotRowPrefab()
    {
        var root = new GameObject("LobbySlotRow", typeof(RectTransform), typeof(LayoutElement), typeof(LobbySlotRowView));
        var layout = root.GetComponent<LayoutElement>();
        layout.preferredHeight = 44f;
        layout.minHeight = 44f;

        var label = CreateChildText(root.transform, "PlayerLabel", "Player 1", TextAlignmentOptions.MidlineLeft);
        var labelRt = (RectTransform)label.transform;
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
        var controllerLabel = CreateChildText(toggleGo.transform, "Label", "Human", TextAlignmentOptions.Center);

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
        var swatch = swatchGo.GetComponent<Image>();
        swatch.color = Color.blue;

        var rowSo = new SerializedObject(root.GetComponent<LobbySlotRowView>());
        rowSo.FindProperty("label").objectReferenceValue = label;
        rowSo.FindProperty("controllerToggle").objectReferenceValue = toggleGo.GetComponent<Button>();
        rowSo.FindProperty("controllerLabel").objectReferenceValue = controllerLabel;
        rowSo.FindProperty("colorButton").objectReferenceValue = colorGo.GetComponent<Button>();
        rowSo.FindProperty("colorSwatch").objectReferenceValue = swatch;
        rowSo.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, SlotRowPrefabPath);
        Object.DestroyImmediate(root);
        return prefab.GetComponent<LobbySlotRowView>();
    }

    static void WireNavigator(MenuNavigator navigator, GameObject principal, GameObject lobby, GameObject settings)
    {
        var so = new SerializedObject(navigator);
        var panels = so.FindProperty("panels");
        panels.arraySize = 3;
        SetPanelEntry(panels.GetArrayElementAtIndex(0), "Principal", principal);
        SetPanelEntry(panels.GetArrayElementAtIndex(1), "Lobby", lobby);
        SetPanelEntry(panels.GetArrayElementAtIndex(2), "Settings", settings);
        so.FindProperty("initialPanelId").stringValue = "Principal";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetPanelEntry(SerializedProperty entry, string id, GameObject root)
    {
        entry.FindPropertyRelative("id").stringValue = id;
        entry.FindPropertyRelative("root").objectReferenceValue = root;
    }

    static void WireMainMenuController(MainMenuController controller, MenuNavigator navigator)
    {
        var so = new SerializedObject(controller);
        so.FindProperty("navigator").objectReferenceValue = navigator;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static TextMeshProUGUI CreateCenteredLabel(Transform parent, string text, int fontSize, Vector2? position = null)
    {
        var label = CreateChildText(parent, "Label", text, TextAlignmentOptions.Center, fontSize);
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
        var sizeDelta = size ?? new Vector2(220f, 48f);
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
#endif