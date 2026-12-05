using System.Collections.Generic;
using Newtonsoft.Json;

namespace HomuraHimeAP.Core;

/// <summary>
/// The part of a session that belongs to one game save rather than to the Archipelago slot: what this save has received,
/// which worlds it has cleared, where it is in the tutorial. It is kept next to the save (see <see cref="SaveBinding"/>) and
/// written whenever the game writes the save, so loading an older save also brings back the older progress, and items that
/// arrived after that point are granted again.
/// </summary>
internal sealed class Playthrough
{
    [JsonProperty] public int ReceivedIndex;
    [JsonProperty] public int BankedUltimateCharge;
    [JsonProperty] public HashSet<string> UnlockedChapters = new();
    [JsonProperty] public int ProgressiveKeys;
    [JsonProperty] public HashSet<string> ClearedWorlds = new();
    [JsonProperty] public string PendingReport;
    [JsonProperty] public bool TutorialDone;
    [JsonProperty] public HashSet<string> CompletedSubChapters = new();

    /// <summary>Cleared chapters whose saved data was wiped when one of their areas was entered again (see <see cref="ReplayReset"/>).</summary>
    [JsonProperty] public HashSet<string> ReplayedChapters = new();

    /// <summary>Received items the game could not take (see ItemGranter); tried again after the next load.</summary>
    [JsonProperty] public List<UnresolvedItem> Unresolved = new();

    /// <summary>True when the worlds the Finale needs (all eight chapters and the Climax, or Chapters 6-8 with the Soul Core goal) have been cleared, so the save can stand before the ending's choice.</summary>
    internal bool ReachedFinale(WorldRules rules) => rules.FinaleOpen(ClearedWorlds);
}

/// <summary>A received item that could not be granted, and why.</summary>
internal sealed class UnresolvedItem
{
    [JsonProperty] public long ItemId;
    [JsonProperty] public string Name;
    [JsonProperty] public string Reason;
}
