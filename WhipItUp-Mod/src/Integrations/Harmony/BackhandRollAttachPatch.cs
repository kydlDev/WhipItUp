// BackhandRollAttachPatch.cs - backhand roll attach patch

using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace WhipItUp.Weapons;

/// Puts a BackhandRoll on every Player when it is created (local and remote) and prepares its whip clips.
[HarmonyPatch(typeof(Player), "Awake")]
internal static class BackhandRollAttachPatch
{
    [HarmonyPostfix]
    private static void Postfix(Player __instance)
    {
        if (__instance.GetComponent<BackhandRoll>() == null)
        {
            __instance.gameObject.AddComponent<BackhandRoll>();
        }

        WhipAnimations.Prepare(__instance.GetComponentInChildren<Animator>());
        ModLog.Verbose("BackhandRoll: added to a player object (" + __instance.name + ")");
    }
}
