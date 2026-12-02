using UnityEngine;

/// <summary>
/// Encodes VisionCellState into fog shroud texture pixels (R=explored, G=visible).
/// </summary>
public static class VisionFogTextureEncoder
{
    public static Color Encode(VisionCellState state)
    {
        switch (state)
        {
            case VisionCellState.Visible:
                return new Color(1f, 1f, 0f, 1f);
            case VisionCellState.Explored:
                return new Color(1f, 0f, 0f, 1f);
            default:
                return new Color(0f, 0f, 0f, 1f);
        }
    }
}