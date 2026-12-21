using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using HomuraHimeAP.Archipelago;
using HomuraHimeAP.Core;
using HomuraHimeAP.Items;
using UnityEngine;

namespace HomuraHimeAP.Patches;

/// <summary>
/// The festival stalls of Level 4 Area 4 take the Inugami Certificate and give a treat for Ann, but their quest step ("pick a
/// present for Ann") only runs after the tournament. A player who holds the certificate early (the multiworld sent it) and talks to
/// a stall before then would run the hand-over with no quest step listening, and the treat and the location would be lost. Until the
/// quest has got to that step, the lines the stall says after "buy" is chosen are replaced by a refusal, and the choice is not
/// counted, so nothing is handed over or taken.
/// </summary>
internal static class StallGate
{
    internal const string Scene = "Level_4_Area_4_Main";
    internal const string Location = "stall/festival";
    internal const string Certificate = "Codex_Important_Level4_ProofOfTheLnugami";
    internal const string PresentStep = "Gameplay_購買禮物";
    internal const string DialogPrefix = "Level4_C1A4_Dialogue_Booth";
    internal const string BuySuffix = "_Outro_Selection01";
    internal const string Message = "I won't accept that certificate. The tournament hasn't taken place yet!";

    /// <summary>True once the first line of the refusal has been shown (the rest of the branch is cut).</summary>
    internal static bool Said;

    /// <summary>The command of the line that says the refusal.</summary>
    internal static object Line;

    internal static void Reset()
    {
        Said = false;
        Line = null;
    }

    /// <summary>
    /// A stall hands over the treat that sits in its HandOver list, but a scene that is entered with that list not filled (the
    /// game fills it only while the NPC's whole inventory is empty, and the stall's shop list is not) leaves the stall with nothing to
    /// give: the hand-over runs on an empty list, the quest goes on and the location is never checked. While the location is open the
    /// treat of the stall's shop list is put in the HandOver list.
    /// </summary>
    internal static void EnsureTreat(Component asker)
    {
        if (asker.gameObject.scene.name != Scene || ApClient.State == null) return;

        var inventory = Traverse.Create(asker).Field("m_Inventory").GetValue<Opsive.UltimateInventorySystem.Core.InventoryCollections.Inventory>();
        var handOver = inventory?.GetItemCollection("HandOver");
        var store = inventory?.GetItemCollection("Store");
        if (handOver == null || store == null || handOver.GetAllItemStacks().Count() > 0) return;

        foreach (var stack in store.GetAllItemStacks().ToList())
        {
            var definition = stack.Item?.ItemDefinition;
            if (definition == null || Catalog.ByVanillaItem(Scene, definition.name) is not { } loc || loc.Key != Location) continue;
            if (ApClient.State.CheckedLocations.Contains(loc.Id)) return;

            handOver.AddItem(definition, 1);
            Plugin.Log.LogInfo($"{asker.name}: its hand-over list was empty, {definition.name} is put in it");
            return;
        }
    }

    /// <summary>True for the scenario label of the lines that follow the choice to buy.</summary>
    internal static bool IsBuyBranch(string label) => label != null && label.StartsWith(DialogPrefix) && label.EndsWith(BuySuffix);

    /// <summary>True while the quest cannot take the certificate: the player holds it and the present step has not been reached.</summary>
    internal static bool Refusing() =>
        ApClient.Active && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Scene
                        && PlayerApi.Has(Certificate) && NpcHandInPatch.StepNotReached(PresentStep);

    /// <summary>What the refusal does to a line of the buy branch: show the message, drop the lines after it, or leave the line.</summary>
    internal static LineAction Decide(bool refusing, string label, bool said) =>
        !refusing || !IsBuyBranch(label) ? LineAction.Keep : said ? LineAction.Cut : LineAction.Replace;
}

public enum LineAction { Keep, Replace, Cut }

/// <summary>Replaces the first line of the stall's buy branch with the refusal and ends the scenario after it (see <see cref="StallGate"/>).</summary>
[HarmonyPatch]
internal static class StallGatePatch
{
    private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("Utage.AdvCommandText"), "DoCommand");

    private static bool Prepare() => TargetMethod() != null && AccessTools.TypeByName("Utage.TextData") != null;

    private static LineAction Action(object engine, out Traverse player)
    {
        player = Traverse.Create(engine).Property("ScenarioPlayer");
        var label = player.Property("MainThread").Field("CurrentLabelData").Property("ScenarioLabel").GetValue<string>();
        return StallGate.IsBuyBranch(label) ? StallGate.Decide(StallGate.Refusing(), label, StallGate.Said) : LineAction.Keep;
    }

    private static bool Prefix(object __instance, object __0)
    {
        switch (Action(__0, out var player))
        {
            case LineAction.Replace:
                StallGate.Said = true;
                StallGate.Line = __instance; // the text this command gives is the refusal (see StallTextPatch)
                Plugin.Log.LogInfo("A stall's line after buying was replaced by its refusal");
                return true;
            case LineAction.Cut:
                player.Property("IsReservedEndScenario").SetValue(true);
                return false;
            default:
                return true;
        }
    }
}

/// <summary>
/// The text of a line is read from its command each time the page is built or rebuilt (the page rebuilds its text after it starts
/// the line), so the refusal is the text the command itself gives (see <see cref="StallGate"/>).
/// </summary>
[HarmonyPatch]
internal static class StallTextPatch
{
    private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("Utage.AdvCommand"), "ParseCellLocalizedText");

    private static bool Prepare() => TargetMethod() != null;

    private static void Postfix(object __instance, ref string __result)
    {
        if (StallGate.Line != null && ReferenceEquals(__instance, StallGate.Line)) __result = StallGate.Message;
    }
}
/// <summary>
/// The stall's state machine compares the choice of the dialog menu in a StringCompare once the dialog is over. A refused buy blanks
/// the choice, so the comparison fails and the stall just ends the talk.
/// </summary>
[HarmonyPatch]
internal static class StallBuyPatch
{
    private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("HutongGames.PlayMaker.Actions.StringCompare"), "OnEnter");

    private static bool Prepare() => TargetMethod() != null;

    private static void Prefix(HutongGames.PlayMaker.FsmStateAction __instance)
    {
        if (!StallGate.Said || __instance.Fsm?.GameObject is not { name: "FSM_CheckProof" }) return;

        if (Traverse.Create(__instance).Field("stringVariable").GetValue() is not HutongGames.PlayMaker.FsmString chosen) return;
        Plugin.Log.LogInfo("A stall refused the certificate until the tournament has taken place");
        chosen.Value = "";
        StallGate.Reset();
    }
}
