#if UNITY_EDITOR
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds <c>Assets/Scenes/Map_Small.unity</c> with ground, NavMesh, MatchSystems, and two player starts.
/// </summary>
public static class MapSmallSceneSetup
{
    const string ScenePath = "Assets/Scenes/Map_Small.unity";
    const string MatchSystemsPath = "Assets/Prefabs/Match/MatchSystems.prefab";
    const string NexoPath = "Assets/Prefabs/Buildings/Default/ResourcesDropOff/Nexo.prefab";
    const string VillagerPath = "Assets/Prefabs/Units/Default/Villager/Villager (female).prefab";
    const string TreePath = "Assets/Prefabs/Resources/trees/tree.prefab";
    const string GroundMaterialGuid = "31321ba15b8f8eb4c954353edc038b1d";

    static readonly Vector3 P1Start = new Vector3(-140f, 0f, -140f);
    static readonly Vector3 P2Start = new Vector3(140f, 0f, 140f);
    static readonly Vector3 CameraRigOffsetFromOrigin = new Vector3(-8.4f, 10f, -48.9f);

    [MenuItem("Age of the Brick/Setup/Create Map_Small Scene")]
    public static void CreateFromMenu() => Create(showDialogs: true);

    /// <summary>Batchmode entry: -executeMethod MapSmallSceneSetup.CreateMapSmallSceneBatch</summary>
    public static void CreateMapSmallSceneBatch()
    {
        if (!Create(showDialogs: false))
            EditorApplication.Exit(1);
        else
            EditorApplication.Exit(0);
    }

    static bool Create(bool showDialogs)
    {
        var systemsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatchSystemsPath);
        if (systemsPrefab == null)
        {
            const string msg = "MatchSystems prefab missing. Run Extract MatchSystems Prefab first.";
            if (showDialogs)
                EditorUtility.DisplayDialog("Map_Small", msg, "OK");
            else
                Debug.LogError("MapSmallSceneSetup: " + msg);
            return false;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Plane";
        plane.layer = LayerMask.NameToLayer("Ground");
        if (plane.layer < 0)
            plane.layer = 6;
        plane.transform.position = Vector3.zero;
        plane.transform.localScale = new Vector3(48f, 1f, 48f);
        ApplyGroundMaterial(plane);

        var boundsGo = new GameObject("MapBounds");
        var bounds = boundsGo.AddComponent<MapBounds>();
        var boundsSo = new SerializedObject(bounds);
        boundsSo.FindProperty("center").vector3Value = Vector3.zero;
        boundsSo.FindProperty("size").vector2Value = new Vector2(480f, 480f);
        boundsSo.ApplyModifiedPropertiesWithoutUndo();

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var systems = (GameObject)PrefabUtility.InstantiatePrefab(systemsPrefab);
        systems.name = "MatchSystems";
        WireMapBounds(systems, bounds);
        ConfigureBootstrap(systems);
        PositionCameraRig(systems.transform, P1Start);

        PlaceStart(1, P1Start);
        PlaceStart(2, P2Start);

        var surface = plane.AddComponent<NavMeshSurface>();
        surface.layerMask = ~0;
        surface.BuildNavMesh();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        const string success =
            "Scene saved to Assets/Scenes/Map_Small.unity. Verify MapBounds refs, NavMesh, and play from scene (no session).";
        if (showDialogs)
            EditorUtility.DisplayDialog("Map_Small", success, "OK");
        else
            Debug.Log("MapSmallSceneSetup: " + success);

        return true;
    }

    static void ApplyGroundMaterial(GameObject plane)
    {
        var path = AssetDatabase.GUIDToAssetPath(GroundMaterialGuid);
        var mat = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
            return;
        var renderer = plane.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = mat;
    }

    static void ConfigureBootstrap(GameObject systemsRoot)
    {
        var bootstrap = systemsRoot.GetComponentInChildren<MatchBootstrap>(true);
        if (bootstrap == null)
        {
            Debug.LogWarning("MapSmallSceneSetup: MatchBootstrap not found under MatchSystems.");
            return;
        }

        var bso = new SerializedObject(bootstrap);
        bso.FindProperty("editorDefaultSlotCount").intValue = 2;
        bso.FindProperty("editorDefaultPreset").enumValueIndex = (int)MapPresetId.Small;
        bso.ApplyModifiedPropertiesWithoutUndo();
    }

    static void PositionCameraRig(Transform matchSystemsRoot, Vector3 p1Start)
    {
        var cameraRig = matchSystemsRoot.Find("CameraRig");
        if (cameraRig == null)
        {
            Debug.LogWarning("MapSmallSceneSetup: CameraRig not found; set camera manually.");
            return;
        }

        cameraRig.position = p1Start + CameraRigOffsetFromOrigin;
    }

    static void WireMapBounds(GameObject systemsRoot, MapBounds mapBounds)
    {
        foreach (var vision in systemsRoot.GetComponentsInChildren<VisionSystem>(true))
            SetMapBounds(vision, mapBounds);

        foreach (var fog in systemsRoot.GetComponentsInChildren<FogShroudSystem>(true))
            SetMapBounds(fog, mapBounds);

        foreach (var minimap in systemsRoot.GetComponentsInChildren<MinimapController>(true))
            SetMapBounds(minimap, mapBounds);
    }

    static void SetMapBounds(Object target, MapBounds mapBounds)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty("mapBounds");
        if (prop == null)
            return;
        prop.objectReferenceValue = mapBounds;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void PlaceStart(int playerId, Vector3 position)
    {
        var nexoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NexoPath);
        var villagerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VillagerPath);
        var treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreePath);

        var root = new GameObject($"Start_P{playerId}");
        root.transform.position = position;

        if (nexoPrefab != null)
        {
            var nexo = (GameObject)PrefabUtility.InstantiatePrefab(nexoPrefab);
            nexo.transform.SetParent(root.transform, false);
            nexo.transform.localPosition = Vector3.zero;
            SetOwner(nexo, playerId);
        }

        if (villagerPrefab != null)
        {
            for (int i = 0; i < 3; i++)
            {
                var villager = (GameObject)PrefabUtility.InstantiatePrefab(villagerPrefab);
                villager.transform.SetParent(root.transform, false);
                villager.transform.localPosition = new Vector3(4f + i * 2f, 0f, -6f);
                SetOwner(villager, playerId);
            }
        }

        if (treePrefab != null)
        {
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
            tree.transform.SetParent(root.transform, false);
            tree.transform.localPosition = new Vector3(-8f, 0f, 8f);
        }
    }

    static void SetOwner(GameObject go, int playerId)
    {
        foreach (var sel in go.GetComponentsInChildren<Selectable>(true))
            sel.ownerPlayerId = playerId;
    }
}
#endif