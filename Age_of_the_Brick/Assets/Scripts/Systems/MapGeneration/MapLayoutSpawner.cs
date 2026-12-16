using UnityEngine;

namespace AgeOfTheBrick.MapGeneration
{
    /// <summary>
    /// Instantiates a <see cref="MapLayout"/> under a <c>Generated</c> child root.
    /// Works in Edit mode (keeps prefab links for hand-tweaking) and in Play mode.
    /// </summary>
    public class MapLayoutSpawner : MonoBehaviour
    {
        public const string GeneratedRootName = "Generated";

        /// <summary>Clears any previous output and spawns starts and resources for <paramref name="layout"/>.</summary>
        /// <returns>The new <c>Generated</c> root, or <c>null</c> when inputs are invalid.</returns>
        public Transform Spawn(MapLayout layout, MapRecipe recipe)
        {
            if (layout == null || recipe == null)
            {
                Debug.LogError("[MapLayoutSpawner] Missing layout or recipe.", this);
                return null;
            }

            Clear();

            var root = new GameObject(GeneratedRootName).transform;
            root.SetParent(transform, false);

            for (int i = 0; i < layout.starts.Count; i++)
                SpawnStart(root, layout.starts[i], recipe);

            for (int i = 0; i < layout.resources.Count; i++)
                SpawnResource(root, layout.resources[i], recipe);

#if UNITY_EDITOR
            // Lets the Editor preview be undone; the root carries all its children.
            if (!Application.isPlaying)
                UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Generate map preview");
#endif

            return root;
        }

        /// <summary>Removes the previous <c>Generated</c> root, if any.</summary>
        public void Clear()
        {
            Transform existing = transform.Find(GeneratedRootName);
            if (existing == null)
                return;

            if (Application.isPlaying)
            {
                // Destroy is deferred: rename and deactivate so it cannot clash with the new root or run Start().
                existing.name = GeneratedRootName + " (cleared)";
                existing.gameObject.SetActive(false);
                Destroy(existing.gameObject);
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.Undo.DestroyObjectImmediate(existing.gameObject);
#else
                DestroyImmediate(existing.gameObject);
#endif
            }
        }

        void SpawnStart(Transform generatedRoot, StartPlacement start, MapRecipe recipe)
        {
            var startRoot = new GameObject($"Start_P{start.playerId}").transform;
            startRoot.SetParent(generatedRoot, false);
            startRoot.position = start.position;

            if (recipe.StartBuildingPrefab == null)
                Debug.LogError("[MapLayoutSpawner] Recipe has no start building prefab.", recipe);
            else
            {
                GameObject startBuilding = InstantiatePrefab(recipe.StartBuildingPrefab, startRoot, start.position);
                // Generated starts must behave like Map_Small Nexos (dropoff/production/vision require a finished building).
                foreach (Building building in startBuilding.GetComponentsInChildren<Building>(true))
                    building.startFullyConstructed = true;
                SetOwner(startBuilding, start.playerId);
            }

            if (recipe.VillagerPrefab == null)
            {
                if (recipe.VillagerCount > 0)
                    Debug.LogError("[MapLayoutSpawner] Recipe has no villager prefab.", recipe);
                return;
            }

            for (int i = 0; i < recipe.VillagerCount; i++)
            {
                Vector3 offset = recipe.VillagerFirstOffset + new Vector3(i * recipe.VillagerSpacing, 0f, 0f);
                SetOwner(InstantiatePrefab(recipe.VillagerPrefab, startRoot, start.position + offset), start.playerId);
            }
        }

        void SpawnResource(Transform generatedRoot, ResourcePlacement placement, MapRecipe recipe)
        {
            var entries = recipe.Settings.resources;
            if (placement.entryIndex < 0 || placement.entryIndex >= entries.Count ||
                entries[placement.entryIndex] == null ||
                entries[placement.entryIndex].prefab == null)
            {
                Debug.LogError($"[MapLayoutSpawner] No prefab for resource entry {placement.entryIndex}; skipping node.", recipe);
                return;
            }

            GameObject instance = InstantiatePrefab(entries[placement.entryIndex].prefab, generatedRoot, placement.position);
            SetOwner(instance, 0);
        }

        static GameObject InstantiatePrefab(GameObject prefab, Transform parent, Vector3 position)
        {
            GameObject instance;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                instance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
            else
                instance = Instantiate(prefab, parent);
#else
            instance = Instantiate(prefab, parent);
#endif
            instance.transform.position = position;
            return instance;
        }

        // Owner is set before the first frame, i.e. before Selectable.Start registers with its player.
        static void SetOwner(GameObject go, int playerId)
        {
            foreach (Selectable selectable in go.GetComponentsInChildren<Selectable>(true))
                selectable.ownerPlayerId = playerId;
        }
    }
}