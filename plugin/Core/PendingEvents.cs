using System;
using System.Collections.Generic;

namespace HomuraHimeAP.Core;

/// <summary>What to do with the event an NPC fires when it has taken an item or says it already did.</summary>
internal enum HandInAction { Nothing, Keep, DeliverNow }

/// <summary>
/// Events that were sent to something that was not listening yet, kept until it is. An NPC that takes the item a quest asks for
/// tells the quest's hand-in step with a single event; when the player hands the item over before the quest has reached that step
/// (they hold it from the start, because the multiworld sent it) nobody hears it, and the quest never goes on. Each event is kept
/// once per target and name, and delivered the moment its target listens for it; one whose target is gone is dropped.
/// <typeparamref name="T"/> is what receives events (a PlayMaker state machine of the game, or a string in the tests).
/// </summary>
internal sealed class PendingEvents<T> where T : class
{
    private readonly List<(T Target, string Name)> _pending = new();

    internal int Count => _pending.Count;

    /// <summary>Keeps an event for later; the same one twice is kept once.</summary>
    internal void Keep(T target, string name)
    {
        foreach (var (kept, keptName) in _pending)
            if (ReferenceEquals(kept, target) && keptName == name) return;
        _pending.Add((target, name));
    }

    /// <summary>
    /// Sends every kept event whose target listens now, forgets the ones whose target is gone, and returns how many were sent.
    /// </summary>
    internal int Deliver(Func<T, bool> exists, Func<T, string, bool> listens, Action<T, string> send)
    {
        var sent = 0;
        for (var i = _pending.Count - 1; i >= 0; i--)
        {
            var (target, name) = _pending[i];
            if (!exists(target)) { _pending.RemoveAt(i); continue; }
            if (!listens(target, name)) continue;
            _pending.RemoveAt(i);
            send(target, name);
            sent++;
        }

        return sent;
    }
}

/// <summary>The decision the hand-in patch makes (no game types, so it can be tested).</summary>
internal static class HandInRules
{
    internal const string TookTheItem = "OnNecessaryItems";
    internal const string AlreadyGave = "OnAlreadyGave";

    /// <summary>
    /// The NPC took the item (<see cref="TookTheItem"/>): the game's own call tells the quest, which is enough when the quest
    /// listens and lost when it does not, so the event is kept. The NPC says it already took it (<see cref="AlreadyGave"/>): the quest
    /// is told again, because it can still be waiting for the event that was lost the first time (a world left stuck by it).
    /// </summary>
    internal static HandInAction Decide(string npcEvent, bool questListens) => npcEvent switch
    {
        TookTheItem => questListens ? HandInAction.Nothing : HandInAction.Keep,
        AlreadyGave => questListens ? HandInAction.DeliverNow : HandInAction.Keep,
        _ => HandInAction.Nothing,
    };
}
