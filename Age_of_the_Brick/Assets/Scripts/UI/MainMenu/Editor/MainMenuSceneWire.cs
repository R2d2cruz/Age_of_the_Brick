#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Wires the hand-authored MainMenu skeleton to MenuNavigator / controllers.
/// </summary>
public static class MainMenuSceneWire
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string CatalogPath = "Assets/Data/Match/MapPresetCatalog.asset";
    const string CivilizationCatalogPath = "Assets/Data/Civilizations/CivilizationCatalog.asset";
    const string ColorPalettePath = "Assets/Data/Match/PlayerColorPalette.asset";

    [MenuItem("Age of the Brick/Setup/Wire Main Menu Scene")]
    public static void WireFromMenu()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        WireOpenScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MainMenuSceneWire: MainMenu wired and saved.");
    }

    public static void WireOpenScene()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("MainMenuSceneWire: Canvas not found.");
            return;
        }

        Transform principal = FindDeep(canvas.transform, "Principal");
        Transform lobby = FindDeep(canvas.transform, "Lobby");
        Transform settings = FindDeep(canvas.transform, "Settings");
        if (principal == null || lobby == null || settings == null)
        {
            Debug.LogError("MainMenuSceneWire: Principal/Lobby/Settings panels missing.");
            return;
        }

        GameObject systemsGo = GameObject.Find("MenuSystems");
        if (systemsGo == null)
            systemsGo = new GameObject("MenuSystems");

        var navigator = systemsGo.GetComponent<MenuNavigator>() ?? systemsGo.AddComponent<MenuNavigator>();
        var mainMenu = systemsGo.GetComponent<MainMenuController>() ?? systemsGo.AddComponent<MainMenuController>();
        var lobbyPanel = systemsGo.GetComponent<LobbyPanelController>() ?? systemsGo.AddComponent<LobbyPanelController>();

        // Panels
        var navSo = new SerializedObject(navigator);
        var panels = navSo.FindProperty("panels");
        panels.arraySize = 3;
        SetPanel(panels.GetArrayElementAtIndex(0), "Principal", principal.gameObject);
        SetPanel(panels.GetArrayElementAtIndex(1), "Lobby", lobby.gameObject);
        SetPanel(panels.GetArrayElementAtIndex(2), "Settings", settings.gameObject);
        navSo.FindProperty("initialPanelId").stringValue = "Principal";
        navSo.ApplyModifiedPropertiesWithoutUndo();

        var mainSo = new SerializedObject(mainMenu);
        mainSo.FindProperty("navigator").objectReferenceValue = navigator;
        mainSo.ApplyModifiedPropertiesWithoutUndo();

        // Principal buttons
        WireButton(FindDeep(principal, "PlayButton"), mainMenu, nameof(MainMenuController.OnPlayPressed));
        WireButton(FindDeep(principal, "SettingsButton"), mainMenu, nameof(MainMenuController.OnSettingsPressed));
        WireButton(FindDeep(principal, "ExitButton"), mainMenu, nameof(MainMenuController.OnExitPressed));

        // Settings back
        WireButton(FindDeep(settings, "BackButton"), mainMenu, nameof(MainMenuController.OnBackToPrincipal));

        // Lobby slot template
        Transform playersContainers = FindDeep(lobby, "PlayersContainers");
        Transform player1 = FindDeep(lobby, "Player1");
        if (player1 == null)
        {
            Debug.LogError("MainMenuSceneWire: Player1 template missing.");
            return;
        }

        var rowView = player1.GetComponent<LobbySlotRowView>() ?? player1.gameObject.AddComponent<LobbySlotRowView>();
        TMP_Dropdown colorDropdown = FindDeep(player1, "Colors")?.GetComponent<TMP_Dropdown>();
        TMP_Dropdown civilizationDropdown = EnsureCivilizationDropdown(player1, colorDropdown);
        var rowSo = new SerializedObject(rowView);
        rowSo.FindProperty("label").objectReferenceValue = FindDeep(player1, "PlayerId")?.GetComponent<TextMeshProUGUI>();
        rowSo.FindProperty("colorDropdown").objectReferenceValue = colorDropdown;
        rowSo.FindProperty("civilizationDropdown").objectReferenceValue = civilizationDropdown;
        // Optional future Human/AI widgets (null if absent)
        rowSo.FindProperty("controllerToggle").objectReferenceValue = FindDeep(player1, "ControllerToggle")?.GetComponent<Button>();
        rowSo.FindProperty("controllerLabel").objectReferenceValue = FindDeep(player1, "ControllerLabel")?.GetComponent<TextMeshProUGUI>();
        rowSo.FindProperty("controllerDropdown").objectReferenceValue =
            FindDeep(player1, "Controller")?.GetComponent<TMP_Dropdown>()
            ?? FindDeep(player1, "ControllerType")?.GetComponent<TMP_Dropdown>();
        rowSo.ApplyModifiedPropertiesWithoutUndo();
        // Keep template under MenuSystems so PlayersContainers only holds live 1…N cards.
        player1.SetParent(systemsGo.transform, false);
        player1.gameObject.SetActive(false);

        var lobbySo = new SerializedObject(lobbyPanel);
        lobbySo.FindProperty("navigator").objectReferenceValue = navigator;
        lobbySo.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MapPresetCatalogSO>(CatalogPath);
        lobbySo.FindProperty("civilizationCatalog").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<CivilizationCatalogSO>(CivilizationCatalogPath);
        lobbySo.FindProperty("colorPalette").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<PlayerColorPaletteSO>(ColorPalettePath);
        lobbySo.FindProperty("slotListRoot").objectReferenceValue = playersContainers;
        lobbySo.FindProperty("slotRowPrefab").objectReferenceValue = rowView;
        lobbySo.FindProperty("mapDropdown").objectReferenceValue = FindDeep(lobby, "MapSize")?.GetComponent<TMP_Dropdown>();
        lobbySo.FindProperty("playerCountDropdown").objectReferenceValue = FindDeep(lobby, "PlayerNumber")?.GetComponent<TMP_Dropdown>();
        lobbySo.FindProperty("startButton").objectReferenceValue = FindDeep(lobby, "Jugar")?.GetComponent<Button>();
        lobbySo.FindProperty("backButton").objectReferenceValue = FindDeep(lobby, "BackButton")?.GetComponent<Button>();
        Transform validation = FindDeep(lobby, "Validation");
        if (validation != null)
            lobbySo.FindProperty("validationLabel").objectReferenceValue = validation.GetComponent<TextMeshProUGUI>();
        lobbySo.ApplyModifiedPropertiesWithoutUndo();

        // Ensure starting visibility
        principal.gameObject.SetActive(true);
        lobby.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);

        Debug.Log("MainMenuSceneWire: references assigned. Note: Human/AI defaults to P1 Human / others AI until you add Controller dropdown on the row.");
    }

    static void SetPanel(SerializedProperty entry, string id, GameObject root)
    {
        entry.FindPropertyRelative("id").stringValue = id;
        entry.FindPropertyRelative("root").objectReferenceValue = root;
    }

    static void WireButton(Transform buttonTf, Object target, string methodName)
    {
        if (buttonTf == null)
        {
            Debug.LogWarning($"MainMenuSceneWire: button for {methodName} not found.");
            return;
        }

        var button = buttonTf.GetComponent<Button>();
        if (button == null) return;

        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);

        var method = target.GetType().GetMethod(methodName);
        if (method == null)
        {
            Debug.LogError($"MainMenuSceneWire: method {methodName} missing on {target}.");
            return;
        }

        var action = (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
            typeof(UnityEngine.Events.UnityAction), target, method);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    static TMP_Dropdown EnsureCivilizationDropdown(Transform player1, TMP_Dropdown colorDropdown)
    {
        Transform existing = FindDeep(player1, "Civilization");
        if (existing != null)
            return existing.GetComponent<TMP_Dropdown>();

        if (colorDropdown == null)
            return null;

        GameObject clone = Object.Instantiate(colorDropdown.gameObject, player1);
        clone.name = "Civilization";
        var civRt = clone.transform as RectTransform;
        var colorRt = colorDropdown.transform as RectTransform;
        if (civRt != null && colorRt != null)
        {
            civRt.anchorMin = colorRt.anchorMin;
            civRt.anchorMax = colorRt.anchorMax;
            civRt.pivot = colorRt.pivot;
            civRt.sizeDelta = colorRt.sizeDelta;
            float width = Mathf.Abs(colorRt.rect.width);
            if (width < 1f)
                width = Mathf.Abs(colorRt.sizeDelta.x);
            if (width < 1f)
                width = 160f;
            civRt.anchoredPosition = new Vector2(colorRt.anchoredPosition.x - width - 12f, colorRt.anchoredPosition.y);
        }

        return clone.GetComponent<TMP_Dropdown>();
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}
#endif
