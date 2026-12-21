using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using HomuraHimeAP.Archipelago;
using UnityEngine;

namespace HomuraHimeAP.Patches;

/// <summary>
/// A fight that a quest hand-over skips (see <see cref="NpcHandInPatch"/> and <see cref="QuestFetchPatch"/>) pays its location, so
/// it must not look unfinished in the results screen of the chapter either: a player would think they missed it and go back for it.
/// The results screen reads the chapter's list of skirmish reports (one per fight, "passed" or not); the game itself fills an entry
/// in through <c>StageManager.SetSkirmishReport</c> when a fight's scoring ends. The same call is made here with a perfect report
/// (rank S in everything, the fight's own thresholds for S, no damage taken). An entry that is passed already is left alone.
/// </summary>
internal static class EncounterResult
{
    private static readonly Type ManagerType = AccessTools.TypeByName("StageManager");
    private static readonly Type ReportType = AccessTools.TypeByName("HonoHime.ScoreRankSystem.ScoreReport");
    private static readonly Type RankType = AccessTools.TypeByName("HonoHime.ScoreRankSystem.ScoreRank");
    private static readonly FieldInfo Instance = AccessTools.Field(ManagerType, "ins");
    private static readonly MethodInfo CurrentStage = AccessTools.Method(ManagerType, "GetCurrentStageData");
    private static readonly MethodInfo Record = ReportType == null ? null : AccessTools.Method(ManagerType, "SetSkirmishReport", new[] { ReportType });

    /// <summary>Marks the encounter of a <c>BattleRound</c> as passed with a perfect score in the results screen.</summary>
    internal static void MarkPerfect(Component fight)
    {
        if (!ApClient.Active || Record == null || RankType == null || CurrentStage == null || Instance == null) return;

        try
        {
            var data = Traverse.Create(fight).Field("battleRoundData").GetValue();
            var id = data == null ? null : Traverse.Create(data).Field("ID").GetValue<string>();
            var manager = Instance.GetValue(null);
            if (string.IsNullOrEmpty(id) || manager == null || !IsOpen(manager, id)) return;

            var perfect = Enum.Parse(RankType, "S");
            object report = Activator.CreateInstance(ReportType); // a struct: boxed, so the fields can be set on it
            void Set(string field, object value) => AccessTools.Field(ReportType, field)?.SetValue(report, value);

            var totalScore = Threshold(data, "totalScoreRank", "Score");
            Set("ID", id);
            Set("score", Threshold(data, "battleScoreRank", "Score"));
            Set("clearTimeSecond", Threshold(data, "clearTimeRank", "ClearTime"));
            Set("scoreRank", perfect);
            Set("clearTimeScoreRank", perfect);
            Set("getDamageCountRank", perfect);
            Set("totalScore", totalScore);
            Set("totalScoreRank", perfect);
            Set("totalScoreNoCotainReborn", totalScore);
            Set("totalScoreNoCotainRebornRank", perfect);
            Set("battleEvaluateData", data);
            Set("revivalMultiplier", 1f);

            Record.Invoke(manager, new[] { report });
            Plugin.Log.LogInfo($"Encounter {id} is skipped: it shows as passed with a perfect score in the results");
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Marking the skipped encounter {fight.name} as passed failed: {e.Message}");
        }
    }

    /// <summary>True when the current chapter's results list has an entry for the fight that is not passed yet.</summary>
    private static bool IsOpen(object manager, string id)
    {
        var stage = CurrentStage.Invoke(manager, null);
        if (stage == null || Traverse.Create(stage).Field("skirmishReports").GetValue() is not IList reports) return false;

        foreach (var entry in reports)
        {
            var evaluate = Traverse.Create(entry).Field("evaluateData").GetValue();
            if (evaluate == null || Traverse.Create(evaluate).Field("ID").GetValue<string>() != id) continue;
            return !Traverse.Create(entry).Field("isPass").GetValue<bool>();
        }

        return false;
    }

    /// <summary>The value that earns rank S in one of the fight's scoring tables (0 when the table is not there).</summary>
    private static int Threshold(object data, string table, string field)
    {
        var s = Traverse.Create(data).Field(table).Field("S");
        return s.Field(field).GetValue<int>();
    }
}
