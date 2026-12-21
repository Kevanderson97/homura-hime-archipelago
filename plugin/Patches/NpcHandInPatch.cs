using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using HomuraHimeAP.Archipelago;
using HomuraHimeAP.Core;
using UnityEngine;
using UnityEngine.Events;

namespace HomuraHimeAP.Patches;

/// <summary>
/// An NPC that asks for an item (the guard of the Level 2 Area 1 elevator, the Nurikabes) tells the quest step that waits for the
/// hand-in with one PlayMaker event, sent through its <c>PlaymakerEventBridge</c> ("OnNecessaryItems", which a UnityEvent turns into
/// the quest's "OnSubmit"). The NPC only looks at what the player holds, not at whether the quest has got that far. A player who
/// already holds the item (the multiworld sent it) can hand it over early: the event reaches a step that is not running yet and is
/// lost, the NPC counts the item as given, and the quest never goes on (the elevator never works).
/// <list type="bullet">
/// <item>An item handed over before the quest has reached its hand-in step completes the quest on the spot: the round jumps to the
/// hand-in step (the game's own <c>StopAndUseGameplay</c>, skipping what lies between, such as the fight for the item, whose
/// locations are checked as the fetch skip does) and the event is delivered as soon as the step listens (<see cref="PendingEvents{T}"/>).</item>
/// <item>When the NPC says it already took the item, the quest is told again (and brought to the step if it is not there yet), which
/// frees a world that is stuck this way: the saved round waits at the hand-in step for an event that was lost.</item>
/// </list>
/// </summary>
[HarmonyPatch]
internal static class NpcHandInPatch
{
    private static readonly Type BridgeType = AccessTools.TypeByName("PlaymakerEventBridge");
    private static readonly Type StepType = AccessTools.TypeByName("Gameplay");
    private static readonly Type RoundType = AccessTools.TypeByName("GameplayRound");
    private static readonly Type BattleType = AccessTools.TypeByName("BattleRound");
    private static readonly Type ListenType = AccessTools.TypeByName("ListenTriggerAction");
    private static readonly FieldInfo ListenTarget = AccessTools.Field(ListenType, "triggerAction");
    private static readonly FieldInfo Events = AccessTools.Field(BridgeType, "EventDictionary");
    private static readonly FieldInfo PersistentCalls = AccessTools.Field(typeof(UnityEventBase), "m_PersistentCalls");
    private static readonly FieldInfo RoundIndex = AccessTools.Field(RoundType, "currentGameplayIndex");
    private static readonly FieldInfo RoundSteps = AccessTools.Field(RoundType, "gameplayList");
    private static readonly MethodInfo JumpToStep = AccessTools.Method(RoundType, "StopAndUseGameplay", new[] { typeof(int) });

    private static readonly PendingEvents<PlayMakerFSM> Pending = new();

    private static MethodBase TargetMethod() => AccessTools.Method(BridgeType, "TriggerEvent", new[] { typeof(string) });

    private static bool Prepare()
    {
        if (TargetMethod() != null && Events != null && PersistentCalls != null) return true;
        Plugin.Log.LogWarning("PlaymakerEventBridge.TriggerEvent was not found: an item handed to an NPC too early can leave its quest stuck");
        return false;
    }

    private static void Prefix(Component __instance, string _key)
    {
        if (_key is not (HandInRules.TookTheItem or HandInRules.AlreadyGave) || !ApClient.Active) return;
        if (QuestEventOf(__instance) is not { } quest) return;

        var listens = Listens(quest.Target, quest.Name);
        switch (HandInRules.Decide(_key, listens))
        {
            case HandInAction.Keep:
                if (StepIsPast(quest.Target)) break; // the quest is beyond its hand-in step: nothing is waiting for the event
                Pending.Keep(quest.Target, quest.Name);
                var jumped = JumpToHandIn(quest.Target);
                Plugin.Log.LogInfo($"{__instance.name}: {quest.Name} comes before its quest step listens ({_key}): " +
                                   (jumped ? "the quest goes on to its hand-in step" : "kept until it does"));
                break;
            case HandInAction.DeliverNow:
                Plugin.Log.LogInfo($"{__instance.name}: the NPC took its item before: {quest.Name} is sent to its quest step again");
                quest.Target.SendEvent(quest.Name);
                break;
        }
    }

    /// <summary>Called every frame (cheap: it only looks at a list that is nearly always empty).</summary>
    internal static void Tick()
    {
        if (Pending.Count == 0) return;
        var sent = Pending.Deliver(fsm => fsm != null, Listens, (fsm, name) => fsm.SendEvent(name));
        if (sent > 0) Plugin.Log.LogInfo($"{sent} kept hand-in event(s) sent: their quest step is listening now");
    }

    /// <summary>True when a location of the step's rule is part of this slot and not checked yet.</summary>
    private static bool Unplayed(PlayedSteps.Rule rule) =>
        PlayedSteps.Unplayed(rule, key => Catalog.Location(key) is { } loc && ApClient.State != null && !ApClient.State.CheckedLocations.Contains(loc.Id));

    /// <summary>
    /// The NPC <paramref name="npc"/> was talked to: a round that is past a step that this NPC stands for (see
    /// <see cref="PlayedSteps"/>) while the step's locations are open is put back on it (a quest finished early by an older version,
    /// or a save that went on without the fight, can play it again). Returns true when a round was moved.
    /// </summary>
    internal static bool RestoreUnplayed(string scene, Transform npc)
    {
        var moved = false;
        if (RoundType == null || RoundIndex == null || RoundSteps == null || JumpToStep == null) return false;
        foreach (var rule in PlayedSteps.InScene(scene))
        {
            if (!PlayedSteps.IsNpc(rule, NamesAbove(npc)) || !Unplayed(rule)) continue;
            foreach (var found in UnityEngine.Object.FindObjectsByType(RoundType, FindObjectsSortMode.None))
            {
                if (found is not MonoBehaviour round || RoundSteps.GetValue(round) is not IList steps) continue;
                for (var i = 0; i < steps.Count; i++)
                {
                    if (steps[i] is not MonoBehaviour step || step.name != rule.Node) continue;
                    if ((int)RoundIndex.GetValue(round) <= i) break;
                    Plugin.Log.LogInfo($"{round.name}: {rule.Node} is played again (its locations are open): step {RoundIndex.GetValue(round)} -> {i}");
                    JumpToStep.Invoke(round, new object[] { i });
                    moved = true;
                    break;
                }
            }
        }

        return moved;
    }

    /// <summary>True when a quest round of the scene has the step <paramref name="stepName"/> and has not reached it yet.</summary>
    internal static bool StepNotReached(string stepName)
    {
        if (RoundType == null || RoundIndex == null || RoundSteps == null) return false;
        foreach (var found in UnityEngine.Object.FindObjectsByType(RoundType, FindObjectsSortMode.None))
        {
            if (found is not MonoBehaviour round || RoundSteps.GetValue(round) is not IList steps) continue;
            for (var i = 0; i < steps.Count; i++)
                if (steps[i] is MonoBehaviour step && step.name == stepName)
                    return (int)RoundIndex.GetValue(round) < i;
        }

        return false;
    }

    private static System.Collections.Generic.IEnumerable<string> NamesAbove(Transform t)
    {
        for (; t != null; t = t.parent) yield return t.name;
    }

    /// <summary>Whether the state machine is in a state that reacts to the event (it does nothing, and drops it, otherwise).</summary>
    private static bool Listens(PlayMakerFSM fsm, string name)
    {
        var state = fsm.Fsm?.ActiveState;
        if (state != null)
            foreach (var transition in state.Transitions)
                if (transition.EventName == name) return true;
        foreach (var transition in fsm.FsmGlobalTransitions)
            if (transition.EventName == name) return true;
        return false;
    }

    /// <summary>The step of a quest round that the state machine belongs to, and the round: (null, null) for one that is not part of a round.</summary>
    private static (MonoBehaviour Step, MonoBehaviour Round) RoundOf(PlayMakerFSM fsm) =>
        StepType == null || RoundType == null ? (null, null)
            : (fsm.GetComponentInParent(StepType) as MonoBehaviour, fsm.GetComponentInParent(RoundType) as MonoBehaviour);

    /// <summary>
    /// Where the step sits in its round's list, which is what the round's current index counts. (The step's own <c>orderIndex</c>
    /// is a number over all the rounds of the scene, so it differs from the list position in all but the first round.)
    /// </summary>
    private static int ListIndex(MonoBehaviour round, MonoBehaviour step) =>
        RoundSteps?.GetValue(round) is IList steps ? steps.IndexOf(step) : -1;

    /// <summary>True when the round has gone beyond the hand-in step already.</summary>
    private static bool StepIsPast(PlayMakerFSM fsm)
    {
        var (step, round) = RoundOf(fsm);
        if (step == null || round == null || RoundIndex == null) return false;
        var target = ListIndex(round, step);
        return target >= 0 && (int)RoundIndex.GetValue(round) > target;
    }

    /// <summary>
    /// A step the round jumps over still does what finishing it would do: its missions (the objectives on the screen) are shown and
    /// completed by the start and finish events of the step. <paramref name="started"/> is true when the step is the one that was
    /// running (its start event has fired already).
    /// </summary>
    private static void SettleSkipped(MonoBehaviour skipped, bool started)
    {
        ReportPaidBy(skipped);
        ReportFights(skipped);
        if (!started) Fire(skipped, "OnStartGameplayEvent");
        Fire(skipped, "OnFinishGameplayEvent");
    }

    /// <summary>
    /// The fights of a step that is jumped over never start (the quest is done), so the locations they pay are checked now, as when
    /// each of their battle rounds finishes (see <see cref="EncounterClearPatch"/>).
    /// </summary>
    private static void ReportFights(MonoBehaviour skipped)
    {
        if (BattleType == null) return;
        foreach (var fight in skipped.GetComponentsInChildren(BattleType, true))
        {
            EncounterResult.MarkPerfect(fight);
            var chain = Hierarchy.Chain(fight.transform, 5);
            if (Catalog.Encounter(fight.gameObject.scene.name, chain) is { } loc
                && ApClient.State != null && !ApClient.State.CheckedLocations.Contains(loc.Id))
                LocationHooks.Report(loc);
        }
    }

    private static void Fire(MonoBehaviour step, string eventName)
    {
        try { (AccessTools.Field(StepType, eventName)?.GetValue(step) as UnityEvent)?.Invoke(); }
        catch (Exception e) { Plugin.Log.LogWarning($"{step.name}: {eventName} of a skipped step failed: {e.Message}"); }
    }

    /// <summary>
    /// Brings the round to the hand-in step when it is on an earlier one, so the quest completes: the locations that the skipped
    /// steps would have paid are checked, and the game's own <c>StopAndUseGameplay</c> starts the step. False when the round is
    /// there already (or the game's classes are not as expected).
    /// </summary>
    private static bool JumpToHandIn(PlayMakerFSM fsm)
    {
        var (step, round) = RoundOf(fsm);
        return JumpTo(step, round);
    }

    /// <summary>
    /// The NPC whose state machine <paramref name="fsm"/> is has just found the item it asks for in the player's inventory. Some
    /// NPCs (the Nurikabe of Level 3 Area 5) tell their quest nothing: the quest step that waits for the hand-in listens for the
    /// NPC's own interaction to end (<c>ListenTriggerAction</c>). The step is found by what it listens to, and the round is brought to
    /// the last such step, so that the interaction that is running now completes the quest.
    /// </summary>
    internal static void ItemAccepted(Transform fsm)
    {
        if (ListenType == null || ListenTarget == null || StepType == null || RoundType == null || RoundSteps == null) return;

        var mine = new System.Collections.Generic.HashSet<Transform>();
        for (var t = fsm; t != null; t = t.parent) mine.Add(t);

        // the last step of each round that listens to this NPC
        var last = new System.Collections.Generic.Dictionary<MonoBehaviour, MonoBehaviour>();
        foreach (var found in UnityEngine.Object.FindObjectsByType(StepType, FindObjectsSortMode.None))
        {
            if (found is not MonoBehaviour step || !ListensToNpc(step, mine)) continue;
            if (step.GetComponentInParent(RoundType) is not MonoBehaviour round) continue;
            if (!last.TryGetValue(round, out var kept) || ListIndex(round, step) > ListIndex(round, kept)) last[round] = step;
        }

        foreach (var pair in last)
            if (JumpTo(pair.Value, pair.Key))
                Plugin.Log.LogInfo($"{fsm.name}: the item is accepted before the quest step that waits for the NPC: the quest goes on to it");
    }

    private static bool ListensToNpc(MonoBehaviour step, System.Collections.Generic.ICollection<Transform> npc)
    {
        foreach (var fsm in step.GetComponentsInChildren<PlayMakerFSM>(true))
            foreach (var state in fsm.FsmStates)
                foreach (var action in state.Actions)
                    if (action.GetType() == ListenType && ListenTarget.GetValue(action) is Component target && npc.Contains(target.transform))
                        return true;
        return false;
    }

    private static bool JumpTo(MonoBehaviour step, MonoBehaviour round)
    {
        if (step == null || round == null || RoundIndex == null || JumpToStep == null) return false;

        var target = ListIndex(round, step);
        var current = (int)RoundIndex.GetValue(round);
        if (target < 0 || current >= target) return false;

        try
        {
            var steps = (IList)RoundSteps.GetValue(round);
            for (var i = current; i < target; i++)
            {
                // a step that is a fight of its own (the tournament) is not jumped over while its locations are open
                if (steps[i] is MonoBehaviour must && PlayedSteps.Find(must.gameObject.scene.name, must.name) is { } rule && Unplayed(rule))
                {
                    Plugin.Log.LogInfo($"{round.name}: {must.name} is played first (its locations are open)");
                    return false;
                }
            }

            Plugin.Log.LogInfo($"{round.name}: step {current} -> {target} ({steps[target]})");
            for (var i = current; i < target; i++)
                if (steps[i] is MonoBehaviour skipped) SettleSkipped(skipped, started: i == current);

            JumpToStep.Invoke(round, new object[] { target });
            return true;
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Could not bring the quest to its hand-in step: {e.Message}");
            return false;
        }
    }

    /// <summary>The locations of a fetch step that is skipped (see <see cref="QuestFetch"/>) are checked, as when the step is finished by the fetch skip.</summary>
    private static void ReportPaidBy(MonoBehaviour skipped)
    {
        if (QuestFetch.Find(skipped.gameObject.scene.name, skipped.name) is not { } fetch) return;
        foreach (var key in fetch.Locations)
            if (Catalog.Location(key) is { } loc && ApClient.State != null && !ApClient.State.CheckedLocations.Contains(loc.Id))
                LocationHooks.Report(loc);
    }

    /// <summary>
    /// The quest's state machine and the event that the NPC's "OnNecessaryItems" sends it: the bridge's UnityEvent calls
    /// <c>PlayMakerFSM.SendEvent</c> on it with the event's name as its string argument. Null for an NPC wired some other way.
    /// </summary>
    private static (PlayMakerFSM Target, string Name)? QuestEventOf(Component bridge)
    {
        if (Events.GetValue(bridge) is not IDictionary events || !events.Contains(HandInRules.TookTheItem)) return null;
        if (events[HandInRules.TookTheItem] is not UnityEventBase unityEvent) return null;

        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        for (var i = 0; i < unityEvent.GetPersistentEventCount(); i++)
        {
            if (unityEvent.GetPersistentMethodName(i) != "SendEvent" || unityEvent.GetPersistentTarget(i) is not PlayMakerFSM fsm) continue;

            // the string argument of the call: UnityEventBase keeps its calls and their arguments in private fields
            var calls = PersistentCalls.GetValue(unityEvent);
            var list = calls?.GetType().GetField("m_Calls", any)?.GetValue(calls) as IList;
            var call = list?[i];
            var arguments = call?.GetType().GetField("m_Arguments", any)?.GetValue(call);
            var name = arguments?.GetType().GetField("m_StringArgument", any)?.GetValue(arguments) as string;
            if (!string.IsNullOrEmpty(name)) return (fsm, name);
        }

        return null;
    }
}
