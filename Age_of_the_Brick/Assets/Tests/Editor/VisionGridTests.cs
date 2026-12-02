using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for VisionGrid world mapping, stamp, and demote.
/// </summary>
public class VisionGridTests
{
    static VisionGrid MakeGrid(float cellSize = 2f)
    {
        // 10x10 world meters → 5x5 cells at cellSize 2
        return new VisionGrid(0f, 0f, 10f, 10f, cellSize);
    }

    [Test]
    public void Constructor_ComputesCellCounts()
    {
        VisionGrid g = MakeGrid();
        Assert.AreEqual(5, g.Width);
        Assert.AreEqual(5, g.Height);
        Assert.AreEqual(2f, g.CellSize);
    }

    [Test]
    public void GetState_OutOfBounds_ReturnsUnexplored()
    {
        VisionGrid g = MakeGrid();
        Assert.AreEqual(VisionCellState.Unexplored, g.GetState(new Vector3(-1f, 0f, 5f)));
    }

    [Test]
    public void StampCircle_MarksCenterVisible()
    {
        VisionGrid g = MakeGrid();
        g.BeginVisibilityPass();
        g.StampCircle(new Vector3(5f, 0f, 5f), 1.5f);
        Assert.IsTrue(g.IsVisible(new Vector3(5f, 0f, 5f)));
        Assert.IsTrue(g.IsExplored(new Vector3(5f, 0f, 5f)));
    }

    [Test]
    public void BeginVisibilityPass_DemotesVisibleToExplored()
    {
        VisionGrid g = MakeGrid();
        g.BeginVisibilityPass();
        g.StampCircle(new Vector3(5f, 0f, 5f), 2f);
        Assert.IsTrue(g.IsVisible(new Vector3(5f, 0f, 5f)));

        g.BeginVisibilityPass(); // no new stamps
        Assert.IsFalse(g.IsVisible(new Vector3(5f, 0f, 5f)));
        Assert.IsTrue(g.IsExplored(new Vector3(5f, 0f, 5f)));
        Assert.AreEqual(VisionCellState.Explored, g.GetState(new Vector3(5f, 0f, 5f)));
    }

    [Test]
    public void StampCircle_SkipsOutOfBoundsWithoutThrowing()
    {
        VisionGrid g = MakeGrid();
        g.BeginVisibilityPass();
        Assert.DoesNotThrow(() => g.StampCircle(new Vector3(-50f, 0f, -50f), 5f));
        Assert.AreEqual(VisionCellState.Unexplored, g.GetState(new Vector3(1f, 0f, 1f)));
    }

    [Test]
    public void TryWorldToCell_RejectsOutside()
    {
        VisionGrid g = MakeGrid();
        Assert.IsFalse(g.TryWorldToCell(new Vector3(-1f, 0f, 0f), out _, out _));
    }
}