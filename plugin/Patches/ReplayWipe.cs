using System;
using System.Reflection;
using HarmonyLib;
using HomuraHimeAP.Archipelago;
using HomuraHimeAP.Core;
using UnityEngine.SceneManagement;

namespace HomuraHimeAP.Patches;

/// <summary>
/// The first time the player enters a cleared chapter again from outside it, the chapter's saved data is wiped and a new chapter
/// run starts, which is what the game does for a chapter entry of the Chapter Select (see <see cref="ReplayReset"/>). Called by
/// <see cref="TeleportPatch"/> for every teleport, whatever started it (the Chapter Select, the pause menu's travel list, a door).
/// Without it a replayed area comes up half-played, and its quest rounds can leave the player locked.
/// </summary>
internal static class ReplayWipe
{
    private static readonly Type ControllerType = AccessTools.TypeByName("SaveController");
    private static readonly Type CycleType = AccessTools.TypeByName("HonoHime.DataSystem.SaveDataType");
    private static readonly MethodInfo Wipe = AccessTools.Method(ControllerType, "EndGameClearSave");
    private static readonly MethodInfo NewRun = AccessTools.Method(AccessTools.TypeByName("GameplayRoundHandler"), "StartNewChapterRun");

    /// <param name="portalData">The destination the game is about to teleport to.</param>
    internal static void OnTeleport(object portalData)
    {
        if (!ApClient.Active || ApClient.State is not { } state || portalData == null) return;
        if (Wipe == null || NewRun == null || CycleType == null) return;

        try
        {
            var category = Traverse.Create(portalData).Field("category").GetValue()?.ToString();
            var from = ReplayReset.ChapterOfScene(SceneManager.GetActiveScene().name);
            if (!ReplayReset.Needed(category, from, state.ClearedWorlds, state.ReplayedChapters)) return;

            Wipe.Invoke(null, new object[] { ReplayReset.DataName(category), Enum.Parse(CycleType, "LevelCycle") });
            NewRun.Invoke(null, null);
            state.ReplayedChapters.Add(category);
            state.Save();
            Plugin.Log.LogInfo($"{category} is cleared and entered again: its saved data is wiped and a new chapter run starts");
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Wiping a chapter that is replayed failed: {e.Message}");
        }
    }
}
