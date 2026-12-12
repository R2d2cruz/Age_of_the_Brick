using NUnit.Framework;

public class FogNeutralRevealTests
{
    [Test]
    public void ShouldRevealNeutral_Unexplored_IsHidden()
    {
        Assert.IsFalse(FogOfWarSystem.ShouldRevealNeutral(VisionCellState.Unexplored));
    }

    [TestCase(VisionCellState.Explored)]
    [TestCase(VisionCellState.Visible)]
    public void ShouldRevealNeutral_ExploredOrVisible_IsShown(VisionCellState state)
    {
        Assert.IsTrue(FogOfWarSystem.ShouldRevealNeutral(state));
    }
}
