using NUnit.Framework;
using UnityEngine;

public class MinimapProjectionTests
{
    const float MinX = -50f;
    const float SizeX = 100f;
    const float MinZ = -50f;
    const float SizeZ = 100f;

    [Test]
    public void WorldToUv_Center_IsHalf()
    {
        Vector2 uv = MinimapProjection.WorldToUv(MinX, SizeX, MinZ, SizeZ, Vector3.zero);
        Assert.AreEqual(0.5f, uv.x, 0.001f);
        Assert.AreEqual(0.5f, uv.y, 0.001f);
    }

    [Test]
    public void WorldToUv_MinCorner_IsZero()
    {
        Vector2 uv = MinimapProjection.WorldToUv(MinX, SizeX, MinZ, SizeZ, new Vector3(MinX, 0f, MinZ));
        Assert.AreEqual(0f, uv.x, 0.001f);
        Assert.AreEqual(0f, uv.y, 0.001f);
    }

    [Test]
    public void UvToWorld_RoundTrip_Center()
    {
        Vector3 w = MinimapProjection.UvToWorld(MinX, SizeX, MinZ, SizeZ, new Vector2(0.5f, 0.5f), 0f);
        Assert.AreEqual(0f, w.x, 0.001f);
        Assert.AreEqual(0f, w.z, 0.001f);
        Assert.AreEqual(0f, w.y, 0.001f);
    }

    [Test]
    public void Clamp01_ClampsOutOfRange()
    {
        Vector2 c = MinimapProjection.Clamp01(new Vector2(-0.2f, 1.5f));
        Assert.AreEqual(0f, c.x, 0.001f);
        Assert.AreEqual(1f, c.y, 0.001f);
    }

    [Test]
    public void UvLocal_RoundTrip()
    {
        var rect = new Rect(-50f, -50f, 100f, 100f);
        Vector2 local = MinimapProjection.UvToLocal(new Vector2(0.25f, 0.75f), rect);
        Vector2 uv = MinimapProjection.LocalToUv(local, rect);
        Assert.AreEqual(0.25f, uv.x, 0.001f);
        Assert.AreEqual(0.75f, uv.y, 0.001f);
    }

    [Test]
    public void IsInsideRect_RejectsOutside()
    {
        var rect = new Rect(-50f, -50f, 100f, 100f);
        Assert.IsTrue(MinimapProjection.IsInsideRect(Vector2.zero, rect));
        Assert.IsFalse(MinimapProjection.IsInsideRect(new Vector2(60f, 0f), rect));
    }
}