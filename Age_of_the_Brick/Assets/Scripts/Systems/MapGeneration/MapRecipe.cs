using UnityEngine;

namespace AgeOfTheBrick.MapGeneration
{
    /// <summary>Designer-facing generation parameters plus the per-player start kit prefabs.</summary>
    [CreateAssetMenu(menuName = "Age of the Brick/Map Generation/Map Recipe", fileName = "MapRecipe")]
    public class MapRecipe : ScriptableObject
    {
        [SerializeField] private MapGenerationSettings settings = new MapGenerationSettings();

        [Header("Start kit")]
        [SerializeField] private GameObject startBuildingPrefab;
        [SerializeField] private GameObject villagerPrefab;
        [SerializeField, Min(0)] private int villagerCount = 3;
        [SerializeField] private Vector3 villagerFirstOffset = new Vector3(4f, 0f, -6f);
        [SerializeField, Min(0f)] private float villagerSpacing = 2f;

        public MapGenerationSettings Settings => settings;
        public GameObject StartBuildingPrefab => startBuildingPrefab;
        public GameObject VillagerPrefab => villagerPrefab;
        public int VillagerCount => villagerCount;
        public Vector3 VillagerFirstOffset => villagerFirstOffset;
        public float VillagerSpacing => villagerSpacing;
    }
}