using UnityEngine;

/// <summary>
/// Playable map rectangle on the XZ plane. Used by vision/exploration and later minimap.
/// </summary>
public class MapBounds : MonoBehaviour
{
    [SerializeField] private Vector3 center = Vector3.zero;
    [SerializeField] private Vector2 size = new Vector2(100f, 100f); // X = width, Y = depth (Z)

    public Vector3 Center => center;
    public float SizeX => size.x;
    public float SizeZ => size.y;
    public float MinX => center.x - size.x * 0.5f;
    public float MaxX => center.x + size.x * 0.5f;
    public float MinZ => center.z - size.y * 0.5f;
    public float MaxZ => center.z + size.y * 0.5f;

    /// <summary>True when both axes have positive extent.</summary>
    public bool IsValid => size.x > 0f && size.y > 0f;

    private void OnDrawGizmosSelected()
    {
        if (!IsValid) return;
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
        Vector3 c = new Vector3(center.x, center.y, center.z);
        Gizmos.DrawWireCube(c, new Vector3(size.x, 0.1f, size.y));
    }
}
