using UnityEngine;

/// <summary>
/// Pure math for minimap world ↔ UV ↔ MapContent local mapping.
/// </summary>
public static class MinimapProjection
{
    public static Vector2 WorldToUv(float minX, float sizeX, float minZ, float sizeZ, Vector3 world)
    {
        float u = sizeX > 0f ? (world.x - minX) / sizeX : 0f;
        float v = sizeZ > 0f ? (world.z - minZ) / sizeZ : 0f;
        return new Vector2(u, v);
    }

    public static Vector3 UvToWorld(float minX, float sizeX, float minZ, float sizeZ, Vector2 uv, float y)
    {
        return new Vector3(minX + uv.x * sizeX, y, minZ + uv.y * sizeZ);
    }

    public static Vector2 Clamp01(Vector2 uv)
    {
        return new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
    }

    public static Vector2 UvToLocal(Vector2 uv, Rect localRect)
    {
        return new Vector2(
            localRect.xMin + uv.x * localRect.width,
            localRect.yMin + uv.y * localRect.height);
    }

    public static Vector2 LocalToUv(Vector2 local, Rect localRect)
    {
        float u = localRect.width != 0f ? (local.x - localRect.xMin) / localRect.width : 0f;
        float v = localRect.height != 0f ? (local.y - localRect.yMin) / localRect.height : 0f;
        return new Vector2(u, v);
    }

    public static bool IsInsideRect(Vector2 local, Rect localRect)
    {
        return localRect.Contains(local);
    }
}