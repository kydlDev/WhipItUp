// GrabPullPatch.cs - Attack 2 of a whip

using System.Globalization;
using System;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     Attack 2 of a whip: before the hit is sent to the target's owner, turn its push into a pull toward the attacker
///     and start the body wrap on the attacker's whip visual. Runs where the attack happens (the attacker's client);
///     the pull travels with the hit.
/// </summary>
[HarmonyPatch(typeof(Character), nameof(Character.Damage))]
internal static class GrabPullPatch
{
    private const float Number0p15 = 0.15f;

    private static readonly AccessTools.FieldRef<Humanoid, bool> SecondaryRef =
        AccessTools.FieldRefAccess<Humanoid, bool>("m_currentAttackIsSecondary");

    [HarmonyPrefix]
    private static void Prefix(Character __instance, HitData hit)
    {
        if (hit == null || __instance == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("GrabPullPatch.Prefix:30", LogPace.Often,
                    $"GrabPullPatch.Prefix: returns (line 30) - inputs (__instance={__instance}, hit={hit})");
            }

            return;
        }

        var attacker = hit.GetAttacker() as Humanoid;
        if (attacker == null || attacker == __instance || !SecondaryRef(attacker))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("GrabPullPatch.Prefix:42", LogPace.Often,
                    $"GrabPullPatch.Prefix: returns (line 42) - inputs (__instance={__instance}, hit={hit})");
            }

            return;
        }

        ItemDrop.ItemData weapon = attacker.GetCurrentWeapon();
        GameObject prefab = weapon != null ? weapon.m_dropPrefab : null;
        if (prefab == null || !prefab.name.StartsWith(WhipItems.FamilyName + "_V", StringComparison.Ordinal))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("GrabPullPatch.Prefix:55", LogPace.Often,
                    $"GrabPullPatch.Prefix: returns (line 55) - inputs (__instance={__instance}, hit={hit})");
            }

            return;
        }

        Vector3 dir = attacker.transform.position - __instance.transform.position;
        dir.y = 0f;
        float dist = dir.magnitude;
        hit.m_dir = (dir.normalized + Vector3.up * Number0p15).normalized;
        hit.m_pushForce = ModSettings.WhipPullForce.Value;
        int wraps = 0;
        foreach (WhipMotion m in attacker.GetComponentsInChildren<WhipMotion>())
        {
            m.StartGrab(__instance);
            wraps++;
        }

        ModLog.Verbose("Whip: attack 2 grabbed " + __instance.name + " at " + dist.ToString("0.0", CultureInfo.InvariantCulture) + " m, pull " +
                       hit.m_pushForce + " toward " + attacker.name + " (" + wraps + " lash visual(s))");
    }
}
