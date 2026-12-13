using System;
using System.Collections.Generic;
using UnityEngine;

namespace AgeOfTheBrick.MapGeneration
{
    /// <summary>
    /// One kind of neutral resource the generator places: a few nodes near each start
    /// plus mirrored clusters spread over the map.
    /// </summary>
    [Serializable]
    public class ResourceEntry
    {
        public ResourceType resourceType = ResourceType.TreeBricks;

        [Tooltip("Prefab instantiated by the spawner for every node of this entry.")]
        public GameObject prefab;

        [Min(0)] [Tooltip("Nodes placed near each start (same count for every player).")]
        public int startKitCount = 4;

        [Min(0)] [Tooltip("Clusters generated for one half of the map; the other half is the point mirror.")]
        public int clusterPairs = 3;

        [Min(1)] public int nodesPerCluster = 6;
        [Min(0f)] public float clusterRadius = 14f;
        [Min(0.1f)] public float minNodeSpacing = 3f;
    }

    /// <summary>
    /// Pure generation parameters. Holds no logic so <see cref="MapGenerator"/> stays testable.
    /// </summary>
    [Serializable]
    public class MapGenerationSettings
    {
        [Tooltip("Side length of the square map in world units.")]
        public float mapSize = 480f;

        [Tooltip("Distance kept free from the map edge.")]
        public float edgeMargin = 30f;

        [Tooltip("Distance of each start from the map center (before jitter).")]
        public float startRadius = 150f;

        [Tooltip("Seed-driven +/- variation applied to startRadius (shared by both starts).")]
        public float startRadiusJitter = 20f;

        public float startKitMinDistance = 12f;
        public float startKitMaxDistance = 30f;

        [Tooltip("Minimum distance from any start to neutral resource nodes.")]
        public float minDistanceFromStart = 60f;

        [Tooltip("Minimum distance between cluster centers (including mirrored ones).")]
        public float minClusterSpacing = 40f;

        [Min(1)] public int maxPlacementAttempts = 60;

        [Tooltip("Extra attempts with a derived seed when a start cannot be placed.")]
        [Min(0)] public int maxStartRetries = 5;

        public List<ResourceEntry> resources = new List<ResourceEntry>();
    }
}