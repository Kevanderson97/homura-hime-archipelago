using HomuraHimeAP.Core;
using Xunit;

namespace HomuraHimeAP.Tests;

public class MissionChainTests
{
    [Fact]
    public void TheDollAndFlowerMissionSettlesTheTwoBeforeIt() =>
        Assert.Equal(new[] { "L1_S_PlaceTheDoll", "L1_S_FindFlower" }, MissionChain.AlsoCompleted("L1_S_PlaceTheDollAndFlower"));

    [Theory]
    [InlineData("L1_S_PlaceTheDoll")]   // the earlier missions settle nothing: they cannot loop
    [InlineData("L1_S_FindFlower")]
    [InlineData("L1_S_Investigate")]
    [InlineData("")]
    [InlineData(null)]
    public void OtherMissionsSettleNothing(string mission) => Assert.Empty(MissionChain.AlsoCompleted(mission));
}
