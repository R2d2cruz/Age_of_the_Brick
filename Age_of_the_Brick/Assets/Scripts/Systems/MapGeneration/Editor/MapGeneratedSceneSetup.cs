#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using AgeOfTheBrick.MapGeneration;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AgeOfTheBrick.MapGeneration.Editor
{
    /// <summary>
    /// Creates the recipe asset, the Map_Small_Generated scene (copy of Map_Small without starts, plus a generator host),
    /// the catalog entry and the Build Settings entry.
    /// </summary>
    public static class MapGeneratedSceneSetup
    {
        const string SourceScenePath = "Assets/Scenes/Map_Small.unity";
        const string ScenePath = "Assets/Scenes/Map_Small_Generated.unity";
        const string SceneFolder = "Assets/Scenes/Map_Small_Generated";
        const string NavMeshAssetPath = "Assets/Scenes/Map_Small_Generated/NavMesh-Plane.asset";
        const string RecipePath = "Assets/Data/Match/MapRecipe_Small.asset";
        const string CatalogPath = "Assets/Data/Match/MapPresetCatalog.asset";
        const string NexoPath = "Assets/Prefabs/Buildings/Default/ResourcesDropOff/Nexo.prefab";
        const string VillagerPath = "Assets/Prefabs/Units/Default/Villager/Villager (female).prefab";
        const string TreePath = "Assets/Prefabs/Resources/trees/tree.prefab";

        [MenuItem("Age of the Brick/Setup/Create Map_Small_Generated Scene")]
        public static void CreateFromMenu()
        {
            if (!File.Exists(SourceScenePath))
            {
                EditorUtility.DisplayDialog("Map_Small_Generated", "Map_Small.unity is missing; create it first.", "OK");
                return;
            }

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Map_Small_Generated",
                    "Map_Small_Generated.unity already exists. Recreating it discards manual edits. Overwrite?",
                    "Overwrite",
                    "Cancel"))
            {
                return;
            }

            MapRecipe recipe = EnsureRecipe();
            if (recipe == null)
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (File.Exists(ScenePath))
                AssetDatabase.DeleteAsset(ScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, ScenePath))
            {
                EditorUtility.DisplayDialog("Map_Small_Generated", "Could not copy Map_Small.unity.", "OK");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject plane = FindRoot(scene, "Plane");
            GameObject systems = FindRoot(scene, "MatchSystems");
            NavMeshSurface surface = plane != null ? plane.GetComponent<NavMeshSurface>() : null;
            if (plane == null || systems == null || surface == null)
            {
                AbortFailedGeneratedSceneSetup(
                    plane == null || systems == null
                        ? "Plane or MatchSystems not found in the copied scene."
                        : "Ground plane has no NavMeshSurface.");
                return;
            }

            RemoveHandcraftedStarts(scene);

            var hostGo = new GameObject("MapGenerator");
            var spawner = hostGo.AddComponent<MapLayoutSpawner>();
            var host = hostGo.AddComponent<MapGeneratorHost>();

            var hostSo = new SerializedObject(host);
            hostSo.FindProperty("recipe").objectReferenceValue = recipe;
            hostSo.FindProperty("spawner").objectReferenceValue = spawner;
            hostSo.FindProperty("navMeshSurface").objectReferenceValue = surface;
            Transform rig = systems.transform.Find("CameraRig");
            hostSo.FindProperty("cameraRig").objectReferenceValue = rig;
            hostSo.ApplyModifiedPropertiesWithoutUndo();

            ConfigureBootstrap(systems);
            if (!BakeOwnNavMesh(surface))
            {
                AbortFailedGeneratedSceneSetup(
                    surface.navMeshData == null
                        ? "NavMesh bake produced no data."
                        : "Could not save a NavMesh asset for the generated scene.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Map_Small_Generated",
                "Scene saved with its own NavMesh asset and added to Build Settings.\n" +
                "Select 'MapGenerator' and use Generate preview, or press Play.",
                "OK");
        }

        [MenuItem("Age of the Brick/Setup/Add Small (Random) Catalog Entry")]
        public static void AddCatalogEntry()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MapPresetCatalogSO>(CatalogPath);
            if (catalog == null)
            {
                EditorUtility.DisplayDialog("Catalog", "MapPresetCatalog.asset not found at " + CatalogPath, "OK");
                return;
            }

            var so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("presets");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").enumValueIndex == (int)MapPresetId.SmallGenerated)
                {
                    EditorUtility.DisplayDialog("Catalog", "Small (Random) entry already exists.", "OK");
                    return;
                }
            }

            list.arraySize++;
            SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
            entry.FindPropertyRelative("id").enumValueIndex = (int)MapPresetId.SmallGenerated;
            entry.FindPropertyRelative("displayName").stringValue = "Small (Random)";
            entry.FindPropertyRelative("sceneName").stringValue = "Map_Small_Generated";
            entry.FindPropertyRelative("isPlayable").boolValue = true;
            entry.FindPropertyRelative("maxPlayers").intValue = 2;
            entry.FindPropertyRelative("usesGenerator").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("MapGeneratedSceneSetup: added Small (Random) to MapPresetCatalog.");
        }

        static MapRecipe EnsureRecipe()
        {
            var existing = AssetDatabase.LoadAssetAtPath<MapRecipe>(RecipePath);
            if (existing != null)
                return existing;

            var nexo = AssetDatabase.LoadAssetAtPath<GameObject>(NexoPath);
            var villager = AssetDatabase.LoadAssetAtPath<GameObject>(VillagerPath);
            var tree = AssetDatabase.LoadAssetAtPath<GameObject>(TreePath);
            if (nexo == null || villager == null || tree == null)
            {
                EditorUtility.DisplayDialog("Map recipe", "Nexo, villager or tree prefab is missing; check the paths in MapGeneratedSceneSetup.", "OK");
                return null;
            }

            var recipe = ScriptableObject.CreateInstance<MapRecipe>();
            recipe.Settings.resources.Add(new ResourceEntry
            {
                resourceType = ResourceType.TreeBricks,
                prefab = tree,
            });

            var so = new SerializedObject(recipe);
            so.FindProperty("startBuildingPrefab").objectReferenceValue = nexo;
            so.FindProperty("villagerPrefab").objectReferenceValue = villager;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory("Assets/Data/Match");
            AssetDatabase.CreateAsset(recipe, RecipePath);
            AssetDatabase.SaveAssets();
            return recipe;
        }

        /// <summary>
        /// Discards a failed Map_Small_Generated copy so it cannot keep Map_Small's NavMesh reference.
        /// </summary>
        static void AbortFailedGeneratedSceneSetup(string message)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            if (AssetDatabase.LoadAssetAtPath<Object>(NavMeshAssetPath) != null)
                AssetDatabase.DeleteAsset(NavMeshAssetPath);
            if (AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.DeleteAsset(SceneFolder);
            if (AssetDatabase.LoadAssetAtPath<Object>(ScenePath) != null)
                AssetDatabase.DeleteAsset(ScenePath);

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Map_Small_Generated", message, "OK");
        }

        static void RemoveHandcraftedStarts(Scene scene)
        {
            var toDelete = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Start_P1" || root.name == "Start_P2")
                    toDelete.Add(root);
            }

            foreach (GameObject go in toDelete)
                UnityEngine.Object.DestroyImmediate(go);
        }

        static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }

            return null;
        }

        static void ConfigureBootstrap(GameObject systemsRoot)
        {
            var bootstrap = systemsRoot.GetComponentInChildren<MatchBootstrap>(true);
            if (bootstrap == null)
            {
                Debug.LogWarning("MapGeneratedSceneSetup: MatchBootstrap not found under MatchSystems.");
                return;
            }

            var so = new SerializedObject(bootstrap);
            so.FindProperty("editorDefaultSlotCount").intValue = 2;
            so.FindProperty("editorDefaultPreset").enumValueIndex = (int)MapPresetId.SmallGenerated;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Gives the copied scene its own NavMeshData so rebaking never touches Map_Small's asset.</summary>
        /// <returns><c>false</c> when bake or asset creation fails.</returns>
        static bool BakeOwnNavMesh(NavMeshSurface surface)
        {
            if (surface == null)
            {
                Debug.LogError("MapGeneratedSceneSetup: ground plane has no NavMeshSurface.");
                return false;
            }

            surface.collectObjects = CollectObjects.Children;
            surface.RemoveData();
            surface.navMeshData = null;
            surface.BuildNavMesh();

            if (surface.navMeshData == null)
            {
                Debug.LogError("MapGeneratedSceneSetup: NavMesh bake produced no data.");
                return false;
            }

            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets/Scenes", "Map_Small_Generated");
            if (AssetDatabase.LoadAssetAtPath<Object>(NavMeshAssetPath) != null)
                AssetDatabase.DeleteAsset(NavMeshAssetPath);

            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAssetPath);
            EditorUtility.SetDirty(surface);
            return true;
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene s in scenes)
            {
                if (s.path == path)
                    return;
            }

            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif