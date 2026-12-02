using UnityEngine;

/// <summary>
/// One minimap blip in MapContent local space.
/// </summary>
public struct MinimapDot
{
    public Vector2 localPos;
    public Color color;
    public float halfSize;

    public MinimapDot(Vector2 localPos, Color color, float halfSize)
    {
        this.localPos = localPos;
        this.color = color;
        this.halfSize = halfSize;
    }
}