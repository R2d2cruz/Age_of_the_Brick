using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-player vision/exploration cell grid. Mutation is intended for VisionSystem only.
/// </summary>
public class VisionGrid
{
    readonly float _minX;
    readonly float _minZ;
    readonly float _cellSize;
    readonly int _width;
    readonly int _height;
    readonly VisionCellState[] _cells;
    readonly List<int> _visibleIndices = new List<int>(256);

    public int Width => _width;
    public int Height => _height;
    public float CellSize => _cellSize;
    public IReadOnlyList<int> VisibleCellIndices => _visibleIndices;

    public VisionGrid(float minX, float minZ, float sizeX, float sizeZ, float cellSize)
    {
        if (cellSize <= 0f) throw new System.ArgumentOutOfRangeException(nameof(cellSize));
        if (sizeX <= 0f || sizeZ <= 0f) throw new System.ArgumentOutOfRangeException("size");

        _minX = minX;
        _minZ = minZ;
        _cellSize = cellSize;
        _width = Mathf.Max(1, Mathf.CeilToInt(sizeX / cellSize));
        _height = Mathf.Max(1, Mathf.CeilToInt(sizeZ / cellSize));
        _cells = new VisionCellState[_width * _height];
    }

    public bool TryWorldToCell(Vector3 world, out int x, out int z)
    {
        x = Mathf.FloorToInt((world.x - _minX) / _cellSize);
        z = Mathf.FloorToInt((world.z - _minZ) / _cellSize);
        if (x < 0 || z < 0 || x >= _width || z >= _height)
        {
            x = 0;
            z = 0;
            return false;
        }
        return true;
    }

    public Vector3 CellToWorldCenter(int x, int z)
    {
        return new Vector3(
            _minX + (x + 0.5f) * _cellSize,
            0f,
            _minZ + (z + 0.5f) * _cellSize);
    }

    int Index(int x, int z) => z * _width + x;

    /// <summary>
    /// Cell-space state query. Out-of-bounds returns Unexplored.
    /// </summary>
    public VisionCellState GetState(int x, int z)
    {
        if (x < 0 || z < 0 || x >= _width || z >= _height)
            return VisionCellState.Unexplored;
        return _cells[Index(x, z)];
    }

    public VisionCellState GetState(Vector3 worldPos)
    {
        if (!TryWorldToCell(worldPos, out int x, out int z))
            return VisionCellState.Unexplored;
        return _cells[Index(x, z)];
    }

    public bool IsVisible(Vector3 worldPos) => GetState(worldPos) == VisionCellState.Visible;

    public bool IsExplored(Vector3 worldPos)
    {
        VisionCellState s = GetState(worldPos);
        return s == VisionCellState.Explored || s == VisionCellState.Visible;
    }

    /// <summary>
    /// Demotes all cells from the previous visibility pass to Explored and clears the visible list.
    /// </summary>
    public void BeginVisibilityPass()
    {
        for (int i = 0; i < _visibleIndices.Count; i++)
        {
            int idx = _visibleIndices[i];
            if (_cells[idx] == VisionCellState.Visible)
                _cells[idx] = VisionCellState.Explored;
        }
        _visibleIndices.Clear();
    }

    /// <summary>
    /// Marks in-bounds cells inside the XZ circle as Visible and records them for the next demote.
    /// </summary>
    public void StampCircle(Vector3 worldCenter, float radiusWorld)
    {
        if (radiusWorld <= 0f) return;

        float minWX = worldCenter.x - radiusWorld;
        float maxWX = worldCenter.x + radiusWorld;
        float minWZ = worldCenter.z - radiusWorld;
        float maxWZ = worldCenter.z + radiusWorld;

        int x0 = Mathf.FloorToInt((minWX - _minX) / _cellSize);
        int x1 = Mathf.FloorToInt((maxWX - _minX) / _cellSize);
        int z0 = Mathf.FloorToInt((minWZ - _minZ) / _cellSize);
        int z1 = Mathf.FloorToInt((maxWZ - _minZ) / _cellSize);

        x0 = Mathf.Clamp(x0, 0, _width - 1);
        x1 = Mathf.Clamp(x1, 0, _width - 1);
        z0 = Mathf.Clamp(z0, 0, _height - 1);
        z1 = Mathf.Clamp(z1, 0, _height - 1);

        float r2 = radiusWorld * radiusWorld;
        for (int z = z0; z <= z1; z++)
        {
            for (int x = x0; x <= x1; x++)
            {
                Vector3 c = CellToWorldCenter(x, z);
                float dx = c.x - worldCenter.x;
                float dz = c.z - worldCenter.z;
                if (dx * dx + dz * dz > r2) continue;

                int idx = Index(x, z);
                if (_cells[idx] != VisionCellState.Visible)
                {
                    _cells[idx] = VisionCellState.Visible;
                    _visibleIndices.Add(idx);
                }
            }
        }
    }
}