using System;
using System.Collections.Generic;
using UnityEngine;

namespace AgeOfTheBrick.MapGeneration
{
    /// <summary>
    /// Deterministic, scene-independent map layout generation for two players.
    /// Starts and neutral resources are point-mirrored through the map center so both sides are equal.
    /// </summary>
    public static class MapGenerator
    {
        public const int SupportedPlayerCount = 2;

        /// <summary>Builds a layout for <paramref name="seed"/>; same inputs always give the same layout.</summary>
        /// <exception cref="NotSupportedException">When <paramref name="playerCount"/> is not 2.</exception>
        /// <exception cref="InvalidOperationException">When no valid start can be placed after all retries.</exception>
        public static MapLayout Generate(int seed, MapGenerationSettings settings, int playerCount)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));
            if (playerCount != SupportedPlayerCount)
            {
                throw new NotSupportedException(
                    $"MapGenerator supports exactly {SupportedPlayerCount} players (requested {playerCount}).");
            }

            float limit = settings.mapSize * 0.5f - settings.edgeMargin;
            if (limit <= 0f)
                throw new ArgumentException("edgeMargin leaves no playable area.", nameof(settings));

            for (int attempt = 0; attempt <= settings.maxStartRetries; attempt++)
            {
                int attemptSeed = attempt == 0 ? seed : unchecked(seed * 397 + attempt);
                var rng = new System.Random(attemptSeed);
                if (!TryPickStart(rng, settings, limit, out Vector3 start1))
                    continue;

                var layout = new MapLayout(seed);
                layout.starts.Add(new StartPlacement(1, start1));
                layout.starts.Add(new StartPlacement(2, -start1));
                PlaceResources(rng, settings, limit, start1, layout);
                return layout;
            }

            throw new InvalidOperationException(
                $"MapGenerator could not place valid starts for seed {seed} after {settings.maxStartRetries} retries.");
        }

        /// <summary>
        /// Compares the settings' map (a square centered at the origin) with a scene rectangle.
        /// Returns a human-readable message when they differ, otherwise <c>null</c>.
        /// </summary>
        public static string DescribeBoundsMismatch(
            MapGenerationSettings settings,
            Vector3 boundsCenter,
            float boundsSizeX,
            float boundsSizeZ,
            float tolerance = 0.01f)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            bool sizeMatches = Mathf.Abs(boundsSizeX - settings.mapSize) <= tolerance &&
                               Mathf.Abs(boundsSizeZ - settings.mapSize) <= tolerance;
            bool centered = Mathf.Abs(boundsCenter.x) <= tolerance && Mathf.Abs(boundsCenter.z) <= tolerance;
            if (sizeMatches && centered)
                return null;

            return $"Recipe mapSize is {settings.mapSize} centered at the origin, but the scene MapBounds is " +
                   $"{boundsSizeX}x{boundsSizeZ} centered at ({boundsCenter.x}, {boundsCenter.z}). " +
                   "Generated nodes may fall outside the playable area.";
        }

        static float Next(System.Random rng) => (float)rng.NextDouble();

        static bool InBounds(Vector3 p, float limit) =>
            Mathf.Abs(p.x) <= limit && Mathf.Abs(p.z) <= limit;

        static bool TryPickStart(System.Random rng, MapGenerationSettings s, float limit, out Vector3 start)
        {
            float radius = s.startRadius + (Next(rng) * 2f - 1f) * s.startRadiusJitter;
            float angle = Next(rng) * Mathf.PI * 2f;
            start = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            return radius > 0f && InBounds(start, limit);
        }

        /// <summary>A node already in the layout plus the spacing its own entry requires around it.</summary>
        readonly struct PlacedNode
        {
            public readonly Vector3 position;
            public readonly float spacing;

            public PlacedNode(Vector3 position, float spacing)
            {
                this.position = position;
                this.spacing = spacing;
            }
        }

        /// <summary>
        /// True when <paramref name="p"/> keeps at least the larger of both spacings from every placed node,
        /// so mixed resource types respect each other regardless of placement order.
        /// </summary>
        static bool IsFree(Vector3 p, List<PlacedNode> placed, float spacing)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                float required = Mathf.Max(spacing, placed[i].spacing);
                if ((placed[i].position - p).sqrMagnitude < required * required)
                    return false;
            }

            float sqr = spacing * spacing;

            // The mirrored node (-p) is added together with p, so they must not collide either.
            return (p + p).sqrMagnitude >= sqr;
        }

        static void AddPair(
            MapLayout layout,
            List<PlacedNode> placed,
            int entryIndex,
            ResourceEntry entry,
            Vector3 position,
            int startPlayerForPosition,
            int startPlayerForMirror)
        {
            placed.Add(new PlacedNode(position, entry.minNodeSpacing));
            placed.Add(new PlacedNode(-position, entry.minNodeSpacing));
            layout.resources.Add(new ResourcePlacement(entryIndex, entry.resourceType, position, startPlayerForPosition));
            layout.resources.Add(new ResourcePlacement(entryIndex, entry.resourceType, -position, startPlayerForMirror));
        }

        static void PlaceResources(
            System.Random rng,
            MapGenerationSettings s,
            float limit,
            Vector3 start1,
            MapLayout layout)
        {
            var placed = new List<PlacedNode>();
            var centers = new List<Vector3>();
            Vector3 start2 = -start1;

            // Start kits first so they always get priority over neutral clusters.
            for (int e = 0; e < s.resources.Count; e++)
            {
                ResourceEntry entry = s.resources[e];
                if (entry == null) continue;
                PlaceStartKit(rng, s, limit, start1, layout, placed, e, entry);
            }

            for (int e = 0; e < s.resources.Count; e++)
            {
                ResourceEntry entry = s.resources[e];
                if (entry == null) continue;
                PlaceClusters(rng, s, limit, start1, start2, layout, placed, centers, e, entry);
            }
        }

        static void PlaceStartKit(
            System.Random rng,
            MapGenerationSettings s,
            float limit,
            Vector3 start1,
            MapLayout layout,
            List<PlacedNode> placed,
            int entryIndex,
            ResourceEntry entry)
        {
            for (int k = 0; k < entry.startKitCount; k++)
            {
                bool done = false;
                for (int t = 0; t < s.maxPlacementAttempts && !done; t++)
                {
                    float angle = Next(rng) * Mathf.PI * 2f;
                    float dist = Mathf.Lerp(s.startKitMinDistance, s.startKitMaxDistance, Next(rng));
                    Vector3 pos = start1 + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                    if (!InBounds(pos, limit) || !IsFree(pos, placed, entry.minNodeSpacing))
                        continue;

                    AddPair(layout, placed, entryIndex, entry, pos, 1, 2);
                    done = true;
                }

                if (!done)
                    layout.warnings.Add($"Start-kit node {k} of entry {entryIndex} ({entry.resourceType}) could not be placed.");
            }
        }

        static void PlaceClusters(
            System.Random rng,
            MapGenerationSettings s,
            float limit,
            Vector3 start1,
            Vector3 start2,
            MapLayout layout,
            List<PlacedNode> placed,
            List<Vector3> centers,
            int entryIndex,
            ResourceEntry entry)
        {
            for (int c = 0; c < entry.clusterPairs; c++)
            {
                if (!TryPickClusterCenter(rng, s, limit, start1, start2, entry, centers, out Vector3 center))
                {
                    layout.warnings.Add($"Cluster {c} of entry {entryIndex} ({entry.resourceType}) could not be placed.");
                    continue;
                }

                centers.Add(center);
                centers.Add(-center);

                for (int n = 0; n < entry.nodesPerCluster; n++)
                {
                    bool done = false;
                    for (int t = 0; t < s.maxPlacementAttempts && !done; t++)
                    {
                        float r = entry.clusterRadius * Mathf.Sqrt(Next(rng));
                        float angle = Next(rng) * Mathf.PI * 2f;
                        Vector3 pos = center + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                        if (!InBounds(pos, limit)) continue;
                        if (Vector3.Distance(pos, start1) < s.minDistanceFromStart) continue;
                        if (Vector3.Distance(pos, start2) < s.minDistanceFromStart) continue;
                        if (!IsFree(pos, placed, entry.minNodeSpacing)) continue;

                        AddPair(layout, placed, entryIndex, entry, pos, 0, 0);
                        done = true;
                    }

                    if (!done)
                    {
                        layout.warnings.Add(
                            $"Node {n} of cluster {c} (entry {entryIndex}, {entry.resourceType}) could not be placed.");
                    }
                }
            }
        }

        static bool TryPickClusterCenter(
            System.Random rng,
            MapGenerationSettings s,
            float limit,
            Vector3 start1,
            Vector3 start2,
            ResourceEntry entry,
            List<Vector3> centers,
            out Vector3 center)
        {
            float startClearance = s.minDistanceFromStart + entry.clusterRadius;
            for (int t = 0; t < s.maxPlacementAttempts; t++)
            {
                center = new Vector3(
                    Mathf.Lerp(-limit, limit, Next(rng)),
                    0f,
                    Mathf.Lerp(-limit, limit, Next(rng)));

                if (Vector3.Distance(center, start1) < startClearance) continue;
                if (Vector3.Distance(center, start2) < startClearance) continue;
                if ((center + center).magnitude < s.minClusterSpacing) continue;

                bool tooClose = false;
                for (int i = 0; i < centers.Count && !tooClose; i++)
                    tooClose = Vector3.Distance(centers[i], center) < s.minClusterSpacing;
                if (tooClose) continue;

                return true;
            }

            center = default;
            return false;
        }
    }
}