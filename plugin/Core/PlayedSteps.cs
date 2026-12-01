using System;
using System.Collections.Generic;
using System.Linq;

namespace HomuraHimeAP.Core;

/// <summary>
/// Quest steps that are never skipped while the locations they pay are still open. Handing an item over early finishes the quest
/// (see NpcHandInPatch) by jumping over the steps in between, which is right for a step whose work is only the item, and wrong
/// for one that is a fight of its own: the Level 4 Area 4 tournament. Its sign-up counter exists only while the step runs, so a
/// jump over it would leave the tournament and its rewards out of reach.
/// </summary>
internal static class PlayedSteps
{
    internal sealed class Rule
    {
        internal string Scene;
        /// <summary>The name of the story node (<c>Gameplay</c>) that must be played.</summary>
        internal string Node;
        /// <summary>The locations it pays: the step is skipped only when all of them are checked (or not part of the slot).</summary>
        internal string[] Locations;
        /// <summary>Talking to the NPC with this name (the NPC or a parent of the object talked to) puts a passed step back.</summary>
        internal string Npc;
    }

    private static readonly Rule[] Rules =
    {
        new() { Scene = "Level_4_Area_4_Main", Node = "Gameplay_武鬥大賽", Npc = "NPC_服務台_武鬥會",
                Locations = new[] { "tournament/reward", "tournament/reward#2", "tournament/reward#3" } },
    };

    /// <summary>True when one of the names (an object and its parents) is the rule's NPC.</summary>
    internal static bool IsNpc(Rule rule, IEnumerable<string> names) => names.Contains(rule.Npc);

    /// <summary>The rule of this story node, if it has one.</summary>
    internal static Rule Find(string scene, string node) => Rules.FirstOrDefault(rule => rule.Scene == scene && rule.Node == node);

    /// <summary>The rules of a scene.</summary>
    internal static IEnumerable<Rule> InScene(string scene) => Rules.Where(rule => rule.Scene == scene);

    /// <summary>True when one of the rule's locations is still open, so the step has to be played.</summary>
    internal static bool Unplayed(Rule rule, Func<string, bool> isOpen) => rule.Locations.Any(isOpen);
}
