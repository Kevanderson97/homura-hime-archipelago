using System;
using System.Reflection;
using HarmonyLib;
using HomuraHimeAP.Archipelago;
using HomuraHimeAP.Core;
using UnityEngine;

namespace HomuraHimeAP.Patches;

/// <summary>
/// Releases the player lock when the object that holds it has been switched off (see <see cref="LockWatch"/>). The game's quest
/// rounds take the lock for their intro and give it back when the intro ends; a round that is switched off in between (a save
/// loaded into a level whose rounds the saved progress has passed) never gives it back, and the player cannot move. The holder's own
/// <c>Finish</c> is called, the way the intro would have.
/// </summary>
internal static class InputLockRescue
{
    private const int GraceFrames = 60;

    private static readonly Type ManagerType = AccessTools.TypeByName("InputHUDPermissionManager");
    private static readonly FieldInfo Instance = AccessTools.Field(ManagerType, "ins");
    private static readonly FieldInfo Sender = AccessTools.Field(ManagerType, "currentSender");
    private static readonly FieldInfo Using = AccessTools.Field(ManagerType, "isUsing");
    private static readonly MethodInfo Finish = AccessTools.Method(AccessTools.TypeByName("InputHUDPermissionListener"), "Finish", Type.EmptyTypes);

    private static readonly LockWatch Watch = new(GraceFrames);

    /// <summary>Called every frame (cheap: three field reads while the plugin is connected).</summary>
    internal static void Tick()
    {
        if (!ApClient.Active || Instance == null || Sender == null || Using == null || Finish == null) return;

        var manager = Instance.GetValue(null);
        if (manager == null) return;

        var holder = Sender.GetValue(manager) as Component;
        var held = Using.GetValue(manager) is true && holder != null;
        if (!Watch.ShouldRelease(held, held && !holder.gameObject.activeInHierarchy)) return;

        try
        {
            Plugin.Log.LogInfo($"The player lock is held by {holder.name} ({holder.transform.parent?.name}), which is switched off: released");
            Finish.Invoke(holder, null);
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Releasing the player lock failed: {e.Message}");
        }
    }
}
