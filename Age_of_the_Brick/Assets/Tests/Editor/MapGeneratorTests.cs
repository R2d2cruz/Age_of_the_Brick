using System;
using System.Collections.Generic;
using AgeOfTheBrick.MapGeneration;
using NUnit.Framework;
using UnityEngine;

public class MapGeneratorTests
{
    const float Eps = 0.001f;

    static MapGenerationSettings CreateSettings()
    {
        return new MapGenerationSettings
        {
            resources = new List<ResourceEntry>
            {
                new ResourceEntry
                {
                    resourceType = ResourceType.TreeBricks,
                    startKitCount = 4,
                    clusterPairs = 3,
                    nodesPerCluster = 6,
                    clusterRadius = 14f,
                    minNodeSpacing = 3f
                }
            }
        };
    }

    static IEnumerable<int> Seeds()
    {
        for (int i = 0; i < 40; i++)
            yield return i * 7919 + 1;
    }

    [Test]
    public void Generate_SameInputs_ProducesIdenticalLayout()
    {
        MapGenerationSettings settings = CreateSettings();
        MapLayout a = MapGenerator.Generate(1234, settings, 2);
        MapLayout b = MapGenerator.Generate(1234, settings, 2);

        Assert.AreEqual(a.starts.Count, b.starts.Count);
        Assert.AreEqual(a.resources.Count, b.resources.Count);
        for (int i = 0; i < a.starts.Count; i++)
            Assert.AreEqual(a.starts[i].position, b.starts[i].position);
        for (int i = 0; i < a.resources.Count; i++)
        {
            Assert.AreEqual(a.resources[i].position, b.resources[i].position);
            Assert.AreEqual(a.resources[i].startPlayerId, b.resources[i].startPlayerId);
        }
    }

    [Test]
    public void Generate_DifferentSeeds_ProduceDifferentStarts()
    {
        MapGenerationSettings settings = CreateSettings();
        MapLayout a = MapGenerator.Generate(1, settings, 2);
        MapLayout b = MapGenerator.Generate(2, settings, 2);
        Assert.AreNotEqual(a.starts[0].position, b.starts[0].position);
    }

    [Test]
    public void Generate_AllPlacementsInsideBoundsMinusMargin()
    {
        MapGenerationSettings settings = CreateSettings();
        float limit = settings.mapSize * 0.5f - settings.edgeMargin + Eps;
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            foreach (StartPlacement s in layout.starts)
            {
                Assert.LessOrEqual(Mathf.Abs(s.position.x), limit, $"seed {seed}");
                Assert.LessOrEqual(Mathf.Abs(s.position.z), limit, $"seed {seed}");
            }
            foreach (ResourcePlacement r in layout.resources)
            {
                Assert.LessOrEqual(Mathf.Abs(r.position.x), limit, $"seed {seed}");
                Assert.LessOrEqual(Mathf.Abs(r.position.z), limit, $"seed {seed}");
            }
        }
    }

    [Test]
    public void Generate_StartsAreMirroredAndFarApart()
    {
        MapGenerationSettings settings = CreateSettings();
        float minRadius = settings.startRadius - settings.startRadiusJitter;
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            Vector3 p1 = layout.starts[0].position;
            Vector3 p2 = layout.starts[1].position;
            Assert.AreEqual(1, layout.starts[0].playerId);
            Assert.AreEqual(2, layout.starts[1].playerId);
            Assert.AreEqual(p1.magnitude, p2.magnitude, Eps, $"seed {seed}");
            Assert.AreEqual(0f, (p1 + p2).magnitude, Eps, $"seed {seed}");
            Assert.GreaterOrEqual(Vector3.Distance(p1, p2), minRadius * 2f - Eps, $"seed {seed}");
        }
    }

    [Test]
    public void Generate_ResourcesRespectMinSpacing()
    {
        MapGenerationSettings settings = CreateSettings();
        float spacing = settings.resources[0].minNodeSpacing;
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            for (int i = 0; i < layout.resources.Count; i++)
            {
                for (int j = i + 1; j < layout.resources.Count; j++)
                {
                    float d = Vector3.Distance(layout.resources[i].position, layout.resources[j].position);
                    Assert.GreaterOrEqual(d, spacing - Eps, $"seed {seed}: nodes {i} and {j}");
                }
            }
        }
    }

    [Test]
    public void Generate_NeutralResourcesStayAwayFromStarts()
    {
        MapGenerationSettings settings = CreateSettings();
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            foreach (ResourcePlacement r in layout.resources)
            {
                if (r.startPlayerId != 0) continue;
                foreach (StartPlacement s in layout.starts)
                {
                    Assert.GreaterOrEqual(
                        Vector3.Distance(r.position, s.position),
                        settings.minDistanceFromStart - Eps,
                        $"seed {seed}");
                }
            }
        }
    }

    [Test]
    public void Generate_StartKitResourcesAreNearTheirOwnStart()
    {
        MapGenerationSettings settings = CreateSettings();
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            foreach (ResourcePlacement r in layout.resources)
            {
                if (r.startPlayerId == 0) continue;
                Vector3 start = layout.starts[r.startPlayerId - 1].position;
                float d = Vector3.Distance(r.position, start);
                Assert.GreaterOrEqual(d, settings.startKitMinDistance - Eps, $"seed {seed}");
                Assert.LessOrEqual(d, settings.startKitMaxDistance + Eps, $"seed {seed}");
            }
        }
    }

    [Test]
    public void Generate_BothPlayersGetTheSameStartKitCount()
    {
        MapGenerationSettings settings = CreateSettings();
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            int p1 = 0;
            int p2 = 0;
            foreach (ResourcePlacement r in layout.resources)
            {
                if (r.startPlayerId == 1) p1++;
                else if (r.startPlayerId == 2) p2++;
            }
            Assert.AreEqual(p1, p2, $"seed {seed}");
            Assert.AreEqual(settings.resources[0].startKitCount, p1, $"seed {seed}");
        }
    }

    [Test]
    public void Generate_NeutralResourcesAreMirroredAcrossTheCenter()
    {
        MapGenerationSettings settings = CreateSettings();
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            var neutral = new List<Vector3>();
            foreach (ResourcePlacement r in layout.resources)
            {
                if (r.startPlayerId == 0) neutral.Add(r.position);
            }

            foreach (Vector3 p in neutral)
            {
                bool hasMirror = false;
                foreach (Vector3 q in neutral)
                {
                    if ((p + q).magnitude <= Eps) { hasMirror = true; break; }
                }
                Assert.IsTrue(hasMirror, $"seed {seed}: no mirror for {p}");
            }
        }
    }

    [Test]
    public void Generate_PlacesAllRequestedResourcesWithDefaultSettings()
    {
        MapGenerationSettings settings = CreateSettings();
        ResourceEntry e = settings.resources[0];
        int expected = e.startKitCount * 2 + e.clusterPairs * e.nodesPerCluster * 2;
        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            Assert.AreEqual(expected, layout.resources.Count, $"seed {seed}");
            Assert.AreEqual(0, layout.warnings.Count, $"seed {seed}");
        }
    }

    [Test]
    public void Generate_UnsupportedPlayerCount_Throws()
    {
        MapGenerationSettings settings = CreateSettings();
        Assert.Throws<NotSupportedException>(() => MapGenerator.Generate(1, settings, 3));
        Assert.Throws<NotSupportedException>(() => MapGenerator.Generate(1, settings, 1));
    }

    [Test]
    public void Generate_ImpossibleStartRadius_ThrowsAfterRetries()
    {
        MapGenerationSettings settings = CreateSettings();
        settings.startRadius = 5000f;
        Assert.Throws<InvalidOperationException>(() => MapGenerator.Generate(1, settings, 2));
    }

    [Test]
    public void Generate_ResourceThatCannotFit_IsSkippedWithWarning()
    {
        MapGenerationSettings settings = CreateSettings();
        settings.resources[0].clusterRadius = 1f;
        settings.resources[0].nodesPerCluster = 50;
        MapLayout layout = MapGenerator.Generate(1, settings, 2);

        ResourceEntry e = settings.resources[0];
        int requested = e.startKitCount * 2 + e.clusterPairs * e.nodesPerCluster * 2;
        Assert.Greater(layout.warnings.Count, 0);
        Assert.Less(layout.resources.Count, requested, "unplaceable nodes must be skipped, not forced");
        foreach (string warning in layout.warnings)
            StringAssert.Contains("could not be placed", warning);
    }

    [Test]
    public void Generate_MixedEntries_RespectTheLargerSpacingInEitherPlacementOrder()
    {
        MapGenerationSettings settings = CreateSettings();
        // Wide-spacing entry first, tight-spacing entry second: the second must still honor the first's spacing.
        settings.resources.Clear();
        settings.resources.Add(new ResourceEntry
        {
            resourceType = ResourceType.RoyalCoins,
            startKitCount = 2,
            clusterPairs = 2,
            nodesPerCluster = 4,
            clusterRadius = 20f,
            minNodeSpacing = 10f
        });
        settings.resources.Add(new ResourceEntry
        {
            resourceType = ResourceType.TreeBricks,
            startKitCount = 4,
            clusterPairs = 3,
            nodesPerCluster = 8,
            clusterRadius = 20f,
            minNodeSpacing = 3f
        });

        foreach (int seed in Seeds())
        {
            MapLayout layout = MapGenerator.Generate(seed, settings, 2);
            for (int i = 0; i < layout.resources.Count; i++)
            {
                for (int j = i + 1; j < layout.resources.Count; j++)
                {
                    float required = Mathf.Max(
                        settings.resources[layout.resources[i].entryIndex].minNodeSpacing,
                        settings.resources[layout.resources[j].entryIndex].minNodeSpacing);
                    float d = Vector3.Distance(layout.resources[i].position, layout.resources[j].position);
                    Assert.GreaterOrEqual(d, required - Eps, $"seed {seed}: nodes {i} and {j}");
                }
            }
        }
    }

    [Test]
    public void DescribeBoundsMismatch_MatchingBounds_ReturnsNull()
    {
        MapGenerationSettings settings = CreateSettings();
        Assert.IsNull(MapGenerator.DescribeBoundsMismatch(
            settings, Vector3.zero, settings.mapSize, settings.mapSize));
    }

    [Test]
    public void DescribeBoundsMismatch_DifferentSizeOrOffCenter_ReturnsMessage()
    {
        MapGenerationSettings settings = CreateSettings();
        Assert.IsNotNull(MapGenerator.DescribeBoundsMismatch(
            settings, Vector3.zero, settings.mapSize * 2f, settings.mapSize));
        Assert.IsNotNull(MapGenerator.DescribeBoundsMismatch(
            settings, new Vector3(50f, 0f, 0f), settings.mapSize, settings.mapSize));
    }

    [Test]
    public void DescribeBoundsMismatch_NullSettings_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            MapGenerator.DescribeBoundsMismatch(null, Vector3.zero, 480f, 480f));
    }

    [Test]
    public void TryGetSessionSeed_SmallGeneratedConfig_ReturnsItsSeed()
    {
        MatchConfig config = MatchConfig.CreateDefault(2, MapPresetId.SmallGenerated);
        config.mapSeed = 4242;

        Assert.IsTrue(MapSeedResolver.TryGetSessionSeed(config, out int seed));
        Assert.AreEqual(4242, seed);
    }

    [Test]
    public void TryGetSessionSeed_OtherPresetOrNullConfig_ReturnsFalse()
    {
        MatchConfig standard = MatchConfig.CreateDefault(2, MapPresetId.Standard);
        standard.mapSeed = 99;

        Assert.IsFalse(MapSeedResolver.TryGetSessionSeed(standard, out int a));
        Assert.AreEqual(0, a);
        Assert.IsFalse(MapSeedResolver.TryGetSessionSeed(null, out int b));
        Assert.AreEqual(0, b);
    }
}
