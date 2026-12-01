using System.Linq;
using HomuraHimeAP.Core;
using Xunit;

namespace HomuraHimeAP.Tests;

public class PlayedStepsTests
{
    private const string Scene = "Level_4_Area_4_Main";
    private const string Node = "Gameplay_武鬥大賽";

    [Fact]
    public void TheTournamentStepHasARuleOfItsOwnScene()
    {
        Assert.NotNull(PlayedSteps.Find(Scene, Node));
        Assert.Single(PlayedSteps.InScene(Scene));
        Assert.Empty(PlayedSteps.InScene("Level_1_Area_1_Main"));
        Assert.Null(PlayedSteps.Find(Scene, "Gameplay_購買禮物"));
        Assert.Null(PlayedSteps.Find("Level_2_Area_4_Main", Node));
    }

    [Theory]
    [InlineData("NPC_服務台_完成武鬥會", "NPC_服務台_武鬥會", "NPC", true)]    // the finished counter, under the counter's object
    [InlineData("NPC_攤販_蘋果糖攤", "NPC_攤販", "NPC", false)]            // a stall of the same scene is another NPC
    public void OnlyTheTournamentCounterPutsTheStepBack(string touched, string parent, string root, bool counter)
    {
        var rule = PlayedSteps.Find(Scene, Node);
        Assert.Equal(counter, PlayedSteps.IsNpc(rule, new[] { touched, parent, root }));
    }

    [Fact]
    public void TheStepIsPlayedWhileAnyOfItsLocationsIsOpen()
    {
        var rule = PlayedSteps.Find(Scene, Node);
        var checkedKeys = rule.Locations.Skip(1).ToHashSet();

        Assert.True(PlayedSteps.Unplayed(rule, key => !checkedKeys.Contains(key)));   // the first one is still open
        Assert.False(PlayedSteps.Unplayed(rule, _ => false));                         // all checked (or not in the slot)
    }
}
