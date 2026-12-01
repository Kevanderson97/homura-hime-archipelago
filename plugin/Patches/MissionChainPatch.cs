using System;
using System.Reflection;
using HarmonyLib;
using HomuraHimeAP.Archipelago;
using HomuraHimeAP.Core;

namespace HomuraHimeAP.Patches;

/// <summary>
/// Completes the missions that a finished mission settles (see <see cref="MissionChain"/>), so a quest done early leaves no
/// objective behind on the screen. Only in a randomizer game: the story's own order is left alone.
/// </summary>
[HarmonyPatch]
internal static class MissionChainPatch
{
    private static readonly Type ManagerType = AccessTools.TypeByName("HonoHime.GameMissionSystem.MissionManager");
    private static readonly MethodInfo IsComplete = AccessTools.Method(ManagerType, "IsMissionComplete", new[] { typeof(string) });
    private static readonly MethodInfo Trigger = AccessTools.Method(ManagerType, "TriggerMission", new[] { typeof(string), typeof(bool) });

    private static MethodBase TargetMethod() => Trigger;

    private static bool Prepare()
    {
        if (Trigger != null && IsComplete != null) return true;
        Plugin.Log.LogWarning("MissionManager.TriggerMission was not found: a quest done early can leave its missions on the screen");
        return false;
    }

    private static void Postfix(object __instance, string _key, bool froceSave)
    {
        if (!ApClient.Active) return;

        foreach (var mission in MissionChain.AlsoCompleted(_key))
        {
            if (IsComplete.Invoke(__instance, new object[] { mission }) is true) continue;
            Plugin.Log.LogInfo($"Mission {_key} is done: {mission} is completed as well");
            Trigger.Invoke(__instance, new object[] { mission, froceSave });
        }
    }
}
