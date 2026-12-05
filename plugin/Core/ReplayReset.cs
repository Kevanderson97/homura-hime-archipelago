using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HomuraHimeAP.Core;

/// <summary>
/// Replaying a chapter that is already cleared must start it from scratch. The game does that when the story has been beaten: the
/// ending wipes the saved data of every chapter, and the Chapter Select's chapter entries wipe it again
/// (<c>ChapterPortalDataItemAction</c>: <c>SaveController.EndGameClearSave</c> with the chapter's name, then a new chapter run).
/// An area entry of that list, the travel list of the pause menu and every door only teleport. In a randomizer game the chapters
/// are cleared long before the ending, so a replayed area came up with its quest rounds as they were left (the player lock of its
/// intro still taken by a round that was switched off, quest steps already done, hand-overs already made) and the level could not
/// be played properly. The saved data of a cleared chapter is wiped the first time the player enters the chapter again from outside.
/// </summary>
internal static class ReplayReset
{
    private static readonly Regex SceneOfLevel = new(@"^Level_?(\d)_", RegexOptions.Compiled);
    private static readonly Regex SceneOfFinalLevel = new(@"^Level_FinalP(\d)_", RegexOptions.Compiled);

    /// <summary>The name that the game's data of a chapter is wiped by (the portal category), or null for what is not a chapter's.</summary>
    internal static string DataName(string category) => category switch
    {
        "Level1" or "Level2" or "Level3" or "Level4" or "Level5" => category,
        "LevelFinalP0" or "LevelFinalP1" or "LevelFinalP2" or "LevelFinalP3" or "LevelFinalP4" => category,
        _ => null,
    };

    /// <summary>The chapter a scene belongs to ("Level_2_Area_3_Main" is "Level2"), or null for the hub, the title and the like.</summary>
    internal static string ChapterOfScene(string scene)
    {
        if (string.IsNullOrEmpty(scene)) return null;
        var level = SceneOfLevel.Match(scene);
        if (level.Success) return DataName("Level" + level.Groups[1].Value);
        var final = SceneOfFinalLevel.Match(scene);
        return final.Success ? DataName("LevelFinalP" + final.Groups[1].Value) : null;
    }

    /// <summary>
    /// True when a teleport to <paramref name="category"/> from a scene of <paramref name="fromChapter"/> must wipe the chapter first:
    /// it is a chapter, it is cleared, its data has not been wiped for a replay yet, and the player comes from outside it (moving
    /// between the areas of the chapter being played is not a new visit).
    /// </summary>
    internal static bool Needed(string category, string fromChapter, ICollection<string> cleared, ICollection<string> alreadyWiped) =>
        DataName(category) != null && category != fromChapter && cleared.Contains(category) && !alreadyWiped.Contains(category);
}
