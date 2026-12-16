using System;
using Unity.AI.Navigation;
using UnityEngine;

namespace AgeOfTheBrick.MapGeneration
{
    /// <summary>
    /// Scene entry point: in Play mode generates the map from the session seed (or the Inspector seed);
    /// in the Editor offers a preview that leaves editable objects in the scene.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class MapGeneratorHost : MonoBehaviour
    {
        [SerializeField] private MapRecipe recipe;
        [SerializeField] private MapLayoutSpawner spawner;
        [SerializeField] private NavMeshSurface navMeshSurface;
        [SerializeField] private Transform cameraRig;
        [SerializeField] private Vector3 cameraRigOffsetFromStart = new Vector3(-8.4f, 10f, -48.9f);

        [Header("Play")]
        [Tooltip("Turn off to keep a hand-tweaked saved map instead of generating a new one.")]
        [SerializeField] private bool generateOnPlay = true;
        [SerializeField] private bool bakeNavMesh = true;

        [Header("Editor / no-session")]
        [Tooltip("Empty = random. Integer = that seed. Other text = hashed.")]
        [SerializeField] private string editorSeed = string.Empty;
        [SerializeField] private int editorPlayerCount = MapGenerator.SupportedPlayerCount;

        void Awake()
        {
            if (!generateOnPlay)
                return;

            int seed = ResolveRuntimeSeed(out int playerCount);
            try
            {
                Generate(seed, playerCount);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MapGeneratorHost] Generation failed: {ex.Message}", this);
                ClearGenerated();
            }
        }

        /// <summary>Generates a layout for <paramref name="seed"/>; in Play mode bakes the NavMesh before spawning units.</summary>
        public MapLayout Generate(int seed, int playerCount)
        {
            if (recipe == null || spawner == null)
            {
                Debug.LogError("[MapGeneratorHost] Recipe or spawner is not assigned.", this);
                return null;
            }

            WarnIfBoundsMismatch();
            MapLayout layout = MapGenerator.Generate(seed, recipe.Settings, playerCount);
            foreach (string warning in layout.warnings)
                Debug.LogWarning($"[MapGeneratorHost] {warning}", this);

            if (Application.isPlaying && bakeNavMesh)
                BakeNavMesh();

            spawner.Spawn(layout, recipe);
            Debug.Log($"[MapGeneratorHost] Generated map with seed {seed} ({layout.resources.Count} resource nodes).", this);

            if (Application.isPlaying)
                FocusCameraOnPlayerOne(layout);

            return layout;
        }

        /// <summary>Editor preview using <see cref="editorSeed"/>; leaves the objects editable in the scene.</summary>
        public void GeneratePreview()
        {
            int seed = MapSeedResolver.Resolve(editorSeed, RollRandomSeed, out _);
            try
            {
                Generate(seed, editorPlayerCount);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MapGeneratorHost] Preview failed: {ex.Message}", this);
            }
        }

        /// <summary>Removes the generated objects.</summary>
        public void ClearGenerated()
        {
            if (spawner != null)
                spawner.Clear();
        }

        int ResolveRuntimeSeed(out int playerCount)
        {
            playerCount = MapGenerator.SupportedPlayerCount;

            if (GameSession.HasSession)
            {
                if (MapSeedResolver.TryGetSessionSeed(GameSession.Instance.CurrentConfig, out int sessionSeed))
                    return sessionSeed;

                Debug.LogWarning(
                    "[MapGeneratorHost] Active session is not Small (Random); using Inspector seed instead of session config.",
                    this);
            }

            return MapSeedResolver.Resolve(editorSeed, RollRandomSeed, out _);
        }

        static int RollRandomSeed() => new System.Random().Next();

        /// <summary>Warns when the recipe's map size/center differs from the scene <see cref="MapBounds"/>.</summary>
        void WarnIfBoundsMismatch()
        {
            MapBounds bounds = FindFirstObjectByType<MapBounds>();
            if (bounds == null || !bounds.IsValid)
                return;

            string message = MapGenerator.DescribeBoundsMismatch(
                recipe.Settings, bounds.Center, bounds.SizeX, bounds.SizeZ);
            if (message != null)
                Debug.LogWarning($"[MapGeneratorHost] {message}", this);
        }

        void BakeNavMesh()
        {
            if (navMeshSurface == null)
            {
                Debug.LogWarning("[MapGeneratorHost] No NavMeshSurface assigned; skipping bake.", this);
                return;
            }

            navMeshSurface.BuildNavMesh();
        }

        void FocusCameraOnPlayerOne(MapLayout layout)
        {
            if (cameraRig == null || layout.starts.Count == 0)
                return;

            cameraRig.position = layout.starts[0].position + cameraRigOffsetFromStart;
        }
    }
}