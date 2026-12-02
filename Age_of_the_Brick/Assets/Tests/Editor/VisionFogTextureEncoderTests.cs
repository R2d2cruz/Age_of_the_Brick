using NUnit.Framework;
using UnityEngine;

public class VisionFogTextureEncoderTests
{
    [Test]
    public void Encode_Unexplored_RG_Zero()
    {
        Color c = VisionFogTextureEncoder.Encode(VisionCellState.Unexplored);
        Assert.AreEqual(0f, c.r, 0.001f);
        Assert.AreEqual(0f, c.g, 0.001f);
    }

    [Test]
    public void Encode_Explored_R_One_G_Zero()
    {
        Color c = VisionFogTextureEncoder.Encode(VisionCellState.Explored);
        Assert.AreEqual(1f, c.r, 0.001f);
        Assert.AreEqual(0f, c.g, 0.001f);
    }

    [Test]
    public void Encode_Visible_RG_One()
    {
        Color c = VisionFogTextureEncoder.Encode(VisionCellState.Visible);
        Assert.AreEqual(1f, c.r, 0.001f);
        Assert.AreEqual(1f, c.g, 0.001f);
    }

    [Test]
    public void GetState_Cell_OutOfBounds_Unexplored()
    {
        var g = new VisionGrid(0f, 0f, 10f, 10f, 2f);
        Assert.AreEqual(VisionCellState.Unexplored, g.GetState(-1, 0));
        Assert.AreEqual(VisionCellState.Unexplored, g.GetState(0, 99));
    }
}