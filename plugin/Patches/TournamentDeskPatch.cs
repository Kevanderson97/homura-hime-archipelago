using System.Reflection;
using HarmonyLib;
using HomuraHimeAP.Archipelago;
using HomuraHimeAP.UI;
using UnityEngine;

namespace HomuraHimeAP.Patches;

/// <summary>
/// Talking to the tournament counter of Level 4 Area 4 brings the quest back to the tournament when the tournament's locations are
/// still open (see <see cref="Core.PlayedSteps"/>): its sign-up counter exists only while that step runs, so a quest that has gone
/// past it (an early hand-in of an older version, or a save from one) could not sign up any more. The counter that was talked to
/// is the finished one and is replaced by the sign-up counter at that moment, so this talk ends here and the next one is the sign-up.
/// </summary>
[HarmonyPatch]
internal static class TournamentDeskPatch
{
    private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("NPC_Controller"), "OnActionEnter");

    private static bool Prepare()
    {
        if (TargetMethod() != null) return true;
        Plugin.Log.LogWarning("NPC_Controller.OnActionEnter was not found: a tournament that was skipped cannot be signed up for again");
        return false;
    }

    private static bool Prefix(Component __instance)
    {
        if (!ApClient.Active || !NpcHandInPatch.RestoreUnplayed(__instance.gameObject.scene.name, __instance.transform)) return true;

        Toasts.Show("The tournament is open again: talk to the counter once more to sign up", Color.white);
        return false;
    }
}
