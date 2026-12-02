using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws a wireframe quad for the minimap camera viewport.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class MinimapCameraFrameGraphic : MaskableGraphic
{
    [SerializeField] private float thickness = 2f;

    private readonly Vector2[] _corners = new Vector2[4];
    private bool _hasCorners;

    private const float CornerEpsilonSqr = 1e-8f;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    /// <summary>
    /// Sets quad corners in local space: 0=BL, 1=TL, 2=TR, 3=BR.
    /// </summary>
    public void SetCorners(Vector2 bl, Vector2 tl, Vector2 tr, Vector2 br)
    {
        if (_hasCorners
            && (bl - _corners[0]).sqrMagnitude < CornerEpsilonSqr
            && (tl - _corners[1]).sqrMagnitude < CornerEpsilonSqr
            && (tr - _corners[2]).sqrMagnitude < CornerEpsilonSqr
            && (br - _corners[3]).sqrMagnitude < CornerEpsilonSqr)
            return;

        _corners[0] = bl;
        _corners[1] = tl;
        _corners[2] = tr;
        _corners[3] = br;
        _hasCorners = true;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!_hasCorners) return;

        Color32 c = color;
        float half = thickness * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = _corners[i];
            Vector2 b = _corners[(i + 1) % 4];
            Vector2 dir = b - a;
            if (dir.sqrMagnitude < 1e-6f) continue;
            Vector2 n = new Vector2(-dir.y, dir.x).normalized * half;
            int start = vh.currentVertCount;
            vh.AddVert(a - n, c, Vector2.zero);
            vh.AddVert(a + n, c, Vector2.zero);
            vh.AddVert(b + n, c, Vector2.zero);
            vh.AddVert(b - n, c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}