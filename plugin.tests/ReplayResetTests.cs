using System.Collections.Generic;
using HomuraHimeAP.Core;
using Xunit;

namespace HomuraHimeAP.Tests;

public class ReplayResetTests
{
    private static readonly HashSet<string> Cleared = new() { "Level1", "Level3", "LevelFinalP1" };

    [Theory]
    [InlineData("Level1", "Level1")]
    [InlineData("Level5", "Level5")]
    [InlineData("LevelFinalP0", "LevelFinalP0")]
    [InlineData("LevelFinalP2", "LevelFinalP2")]
    [InlineData("Level0", null)]        // the tutorial is never wiped
    [InlineData("HubWorld", null)]
    [InlineData("Others", null)]
    [InlineData(null, null)]
    public void OnlyAChaptersDataIsWipedByItsOwnName(string category, string expected) => Assert.Equal(expected, ReplayReset.DataName(category));

    [Theory]
    [InlineData("Level_2_Area_3_Main", "Level2")]
    [InlineData("Level_3_Area_5_Main", "Level3")]
    [InlineData("Level_1_Area_1_Main", "Level1")]
    [InlineData("Level_FinalP1_L2_A5_Main", "LevelFinalP1")]
    [InlineData("Level_FinalP4_Jinguu_Phase2_Main", "LevelFinalP4")]
    [InlineData("Level_0_Main", null)]           // the tutorial
    [InlineData("HubWorld_Main", null)]
    [InlineData("StartScreen", null)]
    [InlineData("Level3_SecretZone_Main", "Level3")] // the secret zone is named without the underscore after "Level"
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ASceneBelongsToTheChapterOfItsName(string scene, string expected) => Assert.Equal(expected, ReplayReset.ChapterOfScene(scene));

    [Theory]
    [InlineData("Level1", true)]         // cleared, not wiped yet
    [InlineData("LevelFinalP1", true)]
    [InlineData("Level2", false)]        // not cleared: its progress is the playthrough's own
    [InlineData("Level0", false)]
    [InlineData("HubWorld", false)]
    [InlineData(null, false)]
    public void AClearedChapterIsWipedWhenItIsEnteredFromTheHub(string category, bool needed) =>
        Assert.Equal(needed, ReplayReset.Needed(category, null, Cleared, new HashSet<string>()));

    [Fact]
    public void MovingBetweenTheAreasOfTheChapterBeingPlayedIsNotANewVisit()
    {
        Assert.False(ReplayReset.Needed("Level3", "Level3", Cleared, new HashSet<string>()));
        Assert.True(ReplayReset.Needed("Level3", "Level1", Cleared, new HashSet<string>())); // from another chapter
        Assert.True(ReplayReset.Needed("Level3", null, Cleared, new HashSet<string>()));     // from the hub
    }

    [Fact]
    public void AChapterIsWipedOnlyOnce()
    {
        var wiped = new HashSet<string> { "Level3" };

        Assert.False(ReplayReset.Needed("Level3", null, Cleared, wiped));
        Assert.True(ReplayReset.Needed("Level1", null, Cleared, wiped));
    }

    [Fact]
    public void TheWipedChaptersBelongToTheSave()
    {
        var state = SessionState.Load("Pen", "seedR");
        state.ReplayedChapters.Add("Level3");

        var saved = state.CapturePlaythrough();
        Assert.Contains("Level3", saved.ReplayedChapters);

        state.ApplyPlaythrough(new Playthrough()); // another save
        Assert.Empty(state.ReplayedChapters);
        state.ApplyPlaythrough(saved);
        Assert.Contains("Level3", state.ReplayedChapters);
    }
}
