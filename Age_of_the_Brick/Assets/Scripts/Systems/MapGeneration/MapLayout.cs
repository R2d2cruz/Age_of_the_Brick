using System.Collections.Generic;
using UnityEngine;

namespace AgeOfTheBrick.MapGeneration
{
    /// <summary>Position of one player's start (building + villagers spawn here).</summary>
    public readonly struct StartPlacement
    {
        public readonly int playerId;
        public readonly Vector3 position;

        public StartPlacement(int playerId, Vector3 position)
        {
            this.playerId = playerId;
            this.position = position;
        }
    }

    /// <summary>One resource node. <see cref="startPlayerId"/> is 0 for neutral nodes, 1/2 for start-kit nodes.</summary>
    public readonly struct ResourcePlacement
    {
        public readonly int entryIndex;
        public readonly ResourceType resourceType;
        public readonly Vector3 position;
        public readonly int startPlayerId;

        public ResourcePlacement(int entryIndex, ResourceType resourceType, Vector3 position, int startPlayerId)
        {
            this.entryIndex = entryIndex;
            this.resourceType = resourceType;
            this.position = position;
            this.startPlayerId = startPlayerId;
        }
    }

    /// <summary>Generator output: plain data, no scene objects.</summary>
    public class MapLayout
    {
        public int Seed { get; }
        public readonly List<StartPlacement> starts = new List<StartPlacement>();
        public readonly List<ResourcePlacement> resources = new List<ResourcePlacement>();
        public readonly List<string> warnings = new List<string>();

        public MapLayout(int seed)
        {
            Seed = seed;
        }
    }
}