namespace HomuraHimeAP.Core;

/// <summary>
/// The hub shows the post-mission report and pays the clear reward of the chapter that its story progress points at. The plugin
/// stores the hub progress as "number of cleared worlds" (see <see cref="WorldRules"/>), so after clearing Chapter 3 first
/// the hub asks for the report of Chapter 1. The report and the reward are shown for the world that was just cleared instead.
/// </summary>
internal static class StageReport
{
    /// <summary>Stage categories that are not a chapter (the tutorial, the hub and the like): never replaced.</summary>
    internal static bool IsChapter(string category) =>
        category != null && category.StartsWith("Level") && category != "Level0";

    /// <summary>
    /// True when the clear reward has an entry for the stage category. The game's reward table lists the eight chapters only: the
    /// Climax and the Finale have none (measured in the game, for every rank), and the reward action of the hub only ends when its
    /// reward panel closes, which a category without rewards never opens, so the hub waits for it for good and the player cannot move.
    /// </summary>
    internal static bool HasReward(string category) => IsChapter(category) && category != WorldRules.Climax && category != WorldRules.Finale;

    /// <summary>
    /// The category to show instead of <paramref name="shown"/> (what the hub asked for), or null to leave it. Nothing is
    /// replaced without a world that was just cleared, or for a report that is not a chapter's.
    /// </summary>
    internal static string Replacement(string shown, string justCleared) =>
        IsChapter(shown) && IsChapter(justCleared) && shown != justCleared ? justCleared : null;
}
