using System.Collections.Generic;

namespace HomuraHimeAP.Core;

/// <summary>
/// Missions (the objectives on the left of the screen) that finishing another mission settles for good. The story completes a
/// quest's missions one after the other (bring the doll, find the flower, bring both); a player who already holds the item the
/// multiworld sent skips the early steps, and the missions of those steps would stay on the screen after the quest is done.
/// </summary>
internal static class MissionChain
{
    private static readonly Dictionary<string, string[]> Settles = new()
    {
        // Level 1 Area 1: handing over the doll and the flower together settles "bring the doll" and "find the flower"
        ["L1_S_PlaceTheDollAndFlower"] = new[] { "L1_S_PlaceTheDoll", "L1_S_FindFlower" },
    };

    /// <summary>The missions to complete as well when <paramref name="completed"/> is (none for most missions).</summary>
    internal static IReadOnlyList<string> AlsoCompleted(string completed) =>
        completed != null && Settles.TryGetValue(completed, out var missions) ? missions : System.Array.Empty<string>();
}
