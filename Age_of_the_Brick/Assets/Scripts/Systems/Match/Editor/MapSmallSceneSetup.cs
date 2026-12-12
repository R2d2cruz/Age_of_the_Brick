#if UNITY_EDITOR
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Builds <c>Assets/Scenes/Map_Small.unity</c> with ground, NavMesh, MatchSystems, and two player starts.
/// </summary>
public static class MapSmallSceneSetup
{
    const string ScenePath = "Assets/Scenes/Map_Small.unity";
    const string NavMeshAssetPath = "Assets/Scenes/Map_Small/NavMesh-Plane.asset";
    const string MatchSystemsPath = "Assets/Prefabs/Match/MatchSystems.prefab";
    const string NexoPath = "Assets/Prefabs/Buildings/Default/ResourcesDropOff/Nexo.prefab";
    const string VillagerPath = "Assets/Prefabs/Units/Default/Villager/Villager (female).prefab";
    const string TreePath = "Assets/Prefabs/Resources/trees/tree.prefab";
    const string GroundMaterialGuid = "31321ba15b8f8eb4c954353edc038b1d";
    const string GroundLayerName = "GroundMask";

    static readonly Vector3 P1Start = new Vector3(-140f, 0f, -140f);
    static readonly Vector3 P2Start = new Vector3(140f, 0f, 140f);
    static readonly Vector3 CameraRigOffsetFromOrigin = new Vector3(-8.4f, 10f, -48.9f);

    /// <summary>Creates (or recreates) Map_Small from the Editor menu, with confirmation dialogs.</summary>
    [MenuItem("Age of the Brick/Setup/Create Map_Small Scene")]
    public static void CreateFromMenu() => Create(showDialogs: true);

    /// <summary>
    /// Re-bakes and persists NavMesh for an existing Map_Small (fixes agents that cannot move).
    /// </summary>
    [MenuItem("Age of the Brick/Setup/Bake Map_Small NavMesh")]
    public static void BakeExistingMapSmallNavMesh()
    {
        if (!File.Exists(ScenePath))
        {
            EditorUtility.DisplayDialog("Map_Small", "Scene missing. Run Create Map_Small Scene first.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var plane = FindGroundPlane(scene);
        if (plane == null)
        {
            EditorUtility.DisplayDialog("Map_Small", "No root-level Plane found in Map_Small.", "OK");
            return;
        }

        EnsureGroundLayer(plane);
        var surface = plane.GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = plane.AddComponent<NavMeshSurface>();

        ConfigureGroundSurface(surface);
        BakeAndPersistNavMesh(surface);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "Map_Small",
            "NavMesh baked and saved to Assets/Scenes/Map_Small/NavMesh-Plane.asset.\n" +
            "Enter Play Mode and try a villager move order.",
            "OK");
    }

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

        if (showDialogs && File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog(
                "Map_Small",
                "Map_Small.unity already exists. Recreating it discards manual edits (unit positions, overrides). Overwrite?",
                "Overwrite",
                "Cancel"))
        {
            return false;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Plane";
        EnsureGroundLayer(plane);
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

        // Scene must exist on disk before NavMeshData can be stored as a sibling asset.
        EditorSceneManager.SaveScene(scene, ScenePath);

        var surface = plane.AddComponent<NavMeshSurface>();
        ConfigureGroundSurface(surface);
        BakeAndPersistNavMesh(surface);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        const string success =
            "Scene saved to Assets/Scenes/Map_Small.unity with NavMesh-Plane.asset. " +
            "Verify MapBounds refs and play from scene (no session).";
        if (showDialogs)
            EditorUtility.DisplayDialog("Map_Small", success, "OK");
        else
            Debug.Log("MapSmallSceneSetup: " + success);

        return true;
    }

    /// <summary>
    /// Restricts the bake to the ground plane hierarchy so unit and building meshes
    /// placed in the scene do not carve holes into the walkable surface.
    /// </summary>
    static void ConfigureGroundSurface(NavMeshSurface surface)
    {
        surface.collectObjects = CollectObjects.Children;
        surface.layerMask = ~0;
    }

    /// <summary>
    /// Builds NavMesh and persists <see cref="NavMeshData"/> like the Inspector Bake button
    /// (<c>NavMeshAssetManager</c>). Plain <see cref="NavMeshSurface.BuildNavMesh"/> alone
    /// leaves in-memory data that does not survive play/reload — agents then never move.
    /// </summary>
    static void BakeAndPersistNavMesh(NavMeshSurface surface)
    {
        surface.RemoveData();
        surface.BuildNavMesh();

        if (surface.navMeshData == null)
        {
            Debug.LogError("MapSmallSceneSetup: NavMesh bake produced no data.");
            return;
        }

        EnsureFolder("Assets/Scenes", "Map_Small");

        string existingPath = AssetDatabase.GetAssetPath(surface.navMeshData);
        if (!string.IsNullOrEmpty(existingPath))
        {
            if (existingPath != NavMeshAssetPath)
            {
                string moveError = AssetDatabase.MoveAsset(existingPath, NavMeshAssetPath);
                if (!string.IsNullOrEmpty(moveError))
                    Debug.LogWarning("MapSmallSceneSetup: could not move NavMesh asset: " + moveError);
            }
        }
        else
        {
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath) != null)
                AssetDatabase.DeleteAsset(NavMeshAssetPath);

            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAssetPath);
        }

        EditorUtility.SetDirty(surface);
        Debug.Log("MapSmallSceneSetup: NavMesh saved to " + NavMeshAssetPath);
    }

    /// <summary>
    /// Finds the ground plane among scene roots only. <c>GameObject.Find("Plane")</c> can match
    /// the villager prefab's child named "Plane" (a target-selection collider) instead.
    /// </summary>
    static GameObject FindGroundPlane(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Plane")
                return root;
        }

        return null;
    }

    static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, name);
    }

    static void EnsureGroundLayer(GameObject plane)
    {
        int ground = LayerMask.NameToLayer(GroundLayerName);
        plane.layer = ground >= 0 ? ground : 6; // 6 == GroundMask in TagManager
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