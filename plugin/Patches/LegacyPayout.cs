using HomuraHimeAP.Archipelago;
using HomuraHimeAP.Core;
using UnityEngine;

namespace HomuraHimeAP.Patches;

/// <summary>
/// Pays the legacy locations of a seed that still has them (see <see cref="LocationRecord.Legacy"/>): the rooms of Chapter 3's
/// Demonic Realms, which are not fights of their own, so most of them could never be checked. A seed made before that was known
/// holds them, so they are sent once the fight of the realm that they are in is cleared, whether that happens now or
/// happened before. A new seed has none of them and this finds nothing to do.
/// </summary>
internal static class LegacyPayout
{
    private const float CheckEverySeconds = 2f;

    private static float _next;

    /// <summary>Called every frame; looks at the catalog every couple of seconds while the plugin is connected.</summary>
    internal static void Tick()
    {
        if (!ApClient.Active || ApClient.State is not { } state) return;

        var now = Time.unscaledTime;
        if (now < _next) return;
        _next = now + CheckEverySeconds;

        var due = Catalog.LegacyDue(id => state.CheckedLocations.Contains(id));
        if (due.Count == 0) return;

        Plugin.Log.LogInfo($"{due.Count} location(s) of this seed that no longer exist in the game are sent with the fight that pays them");
        foreach (var loc in due) LocationHooks.Report(loc);
    }
}
