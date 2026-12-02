using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Renders minimap unit/building blips as colored quads in MapContent local space.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class MinimapDotsGraphic : MaskableGraphic
{
    readonly List<MinimapDot> _dots = new List<MinimapDot>(128);

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    /// <summary>
    /// Replaces the dot buffer and marks the mesh dirty for rebuild.
    /// </summary>
    public void SetDots(List<MinimapDot> dots)
    {
        _dots.Clear();
        if (dots != null) _dots.AddRange(dots);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        for (int i = 0; i < _dots.Count; i++)
        {
            MinimapDot d = _dots[i];
            float h = d.halfSize;
            Vector2 c = d.localPos;
            Color32 col = d.color;
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(c.x - h, c.y - h), col, Vector2.zero);
            vh.AddVert(new Vector3(c.x - h, c.y + h), col, Vector2.zero);
            vh.AddVert(new Vector3(c.x + h, c.y + h), col, Vector2.zero);
            vh.AddVert(new Vector3(c.x + h, c.y - h), col, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}