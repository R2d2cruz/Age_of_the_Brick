/// <summary>
/// Per-cell exploration state for a player's vision grid.
/// </summary>
public enum VisionCellState : byte
{
    Unexplored = 0,
    Explored = 1,
    Visible = 2
}
