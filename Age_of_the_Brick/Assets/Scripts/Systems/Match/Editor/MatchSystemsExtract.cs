#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor utility: groups match/runtime systems from Map_Standard under MatchSystems and saves the prefab.
/// World content (MapBounds, Plane, lights, units) stays in the scene; MapBounds refs become instance overrides.
/// </summary>
public static class MatchSystemsExtract
{
    const string PrefabPath = "Assets/Prefabs/Match/MatchSystems.prefab";
    const string MapStandardPath = "Assets/Scenes/Map_Standard.unity";

    static readonly string[] RootsToExtract =
    {
        "GameManager",
        "CameraRig",
        "Main Camera",
        "VisionSystem",
        "FogOfWarSystem",
        "FogShroudSystem",
        "Canvas",
        "EventSystem",
        "SelectionBox",
        "UI",
        "VisionOverlay",
        "ShroudPlane"
    };

    [MenuItem("Age of the Brick/Setup/Extract MatchSystems Prefab From Open Scene")]
    public static void ExtractFromOpenScene()
    {
        RunExtract(showDialogs: true);
    }

    /// <summary>Batchmode entry: opens Map_Standard and runs extract without dialogs.</summary>
    public static void ExtractFromMapStandardBatch()
    {
        if (!System.IO.File.Exists(MapStandardPath))
        {
            Debug.LogError($"MatchSystemsExtract: scene not found at {MapStandardPath}");
            EditorApplication.Exit(1);
            return;
        }

        EditorSceneManager.OpenScene(MapStandardPath);
        if (!RunExtract(showDialogs: false))
            EditorApplication.Exit(1);
        else
            EditorApplication.Exit(0);
    }

    static bool RunExtract(bool showDialogs)
    {
        var scene = SceneManager.GetActiveScene();
        var scenePath = scene.path.Replace('\\', '/');
        if (!scene.IsValid() || !scenePath.EndsWith("Map_Standard.unity"))
        {
            const string msg = "Open Map_Standard.unity and run again.";
            if (showDialogs)
                EditorUtility.DisplayDialog("MatchSystems Extract", msg, "OK");
            else
                Debug.LogError("MatchSystemsExtract: " + msg);
            return false;
        }

        var root = GameObject.Find("MatchSystems");
        if (root == null)
        {
            root = new GameObject("MatchSystems");
            Undo.RegisterCreatedObjectUndo(root, "Extract MatchSystems");
        }

        var moved = new List<string>();
        foreach (string name in RootsToExtract)
        {
            var go = GameObject.Find(name);
            if (go == null || go.transform.parent == root.transform)
                continue;
            if (go.scene != scene)
                continue;
            // Only reparent scene roots so nested objects (Main Camera, ShroudPlane, Canvas children) stay put.
            if (go.transform.parent != null)
                continue;

            Undo.SetTransformParent(go.transform, root.transform, "Extract MatchSystems");
            moved.Add(name);
        }

        RebindMapBoundsInHierarchy(root.transform);

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();

        var summary =
            $"Prefab saved to {PrefabPath}. Moved scene roots: {(moved.Count > 0 ? string.Join(", ", moved) : "(none)")}.\n" +
            "MapBounds refs rebound on Vision/Fog/Minimap under MatchSystems. Playtest Map_Standard.";

        if (showDialogs)
            EditorUtility.DisplayDialog("MatchSystems Extract", summary, "OK");
        else
            Debug.Log("MatchSystemsExtract: " + summary);

        return true;
    }

    static void RebindMapBoundsInHierarchy(Transform matchSystemsRoot)
    {
        var mapBounds = Object.FindFirstObjectByType<MapBounds>();
        if (mapBounds == null)
        {
            Debug.LogWarning("MatchSystemsExtract: no MapBounds in scene; skip ref rebind.");
            return;
        }

        foreach (var vision in matchSystemsRoot.GetComponentsInChildren<VisionSystem>(true))
            SetMapBounds(vision, mapBounds);

        foreach (var fog in matchSystemsRoot.GetComponentsInChildren<FogShroudSystem>(true))
            SetMapBounds(fog, mapBounds);

        foreach (var minimap in matchSystemsRoot.GetComponentsInChildren<MinimapController>(true))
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
}
#endif