// WhipHitStop.cs - T-019 (D-098 / D-099)

using System;
using System.Globalization;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     T-019 (D-098 / D-099): Valheim pauses the attacker's animation for 0.15 s whenever a melee hit lands
///     (Attack.DoMeleeAttack -> Character.FreezeFrame(0.15f) -> Animator.speed ~0). With the whip's long lash that
///     hit-stop looked like a frame drop, so for a player holding a whip the pause becomes [Whip] HitStop seconds (0 =
///     none). Other weapons keep vanilla.
/// </summary>
[HarmonyPatch(typeof(Character), nameof(Character.FreezeFrame))]
internal static class WhipHitStopPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Character __instance, ref float duration)
    {
        if (!ModSettings.On)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipHitStopPatch.Prefix:29", LogPace.Often,
                    $"WhipHitStopPatch.Prefix: returns true (line 29) - inputs (__instance={__instance}, " +
                    $"duration={duration})");
            }

            return true;
        }

        var h = __instance as Humanoid;
        ItemDrop.ItemData weapon = h != null ? h.GetCurrentWeapon() : null;
        GameObject prefab = weapon != null ? weapon.m_dropPrefab : null;
        if (prefab == null || !prefab.name.StartsWith(WhipItems.FamilyName + "_V", StringComparison.Ordinal))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipHitStopPatch.Prefix:44", LogPace.Often,
                    $"WhipHitStopPatch.Prefix: returns true (line 44) - inputs (__instance={__instance}, " +
                    $"duration={duration})");
            }

            return true;
        }

        float vanilla = duration;
        duration = HitStopMath.Duration(vanilla, ModSettings.WhipHitStop.Value);
        ModLog.Verbose("Whip: hit-stop " + vanilla.ToString("0.###", CultureInfo.InvariantCulture) + " s -> " +
                       duration.ToString("0.###", CultureInfo.InvariantCulture) + " s (" +
                       prefab.name + ")");
        bool prefix = duration > 0.0005f;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipHitStopPatch.Prefix:51", LogPace.Often,
                $"WhipHitStopPatch.Prefix: returns {prefix} (line 51)");
        }

        return prefix;
    } // 0 = skip the game's pause (and its RPC) entirely
}
