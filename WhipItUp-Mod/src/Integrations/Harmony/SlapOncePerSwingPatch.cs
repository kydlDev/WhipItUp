// SlapOncePerSwingPatch.cs - The game creates a weapon's hit effect once per object a swing hits, so hitting two
// targets ...

using System.Globalization;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Sounds;

/// <summary>
///     The game creates a weapon's hit effect once per object a swing hits, so hitting two targets (or a target + the
///     ground) would play the slap twice at once. Before EffectList.Create runs a list holding our slap, the slap entry
///     is switched off when a slap played within SameSwingSeconds. Logs whoosh / slap requests with the debug log on.
///     (Ported from RidingCropMod.)
/// </summary>
[HarmonyPatch(typeof(EffectList), nameof(EffectList.Create))]
internal static class SlapOncePerSwingPatch
{
    private const float Number100 = 100f;

    private const float SameSwingSeconds = 0.25f;

    /// The keyed lash's crack (D-086) uses the same gate: true = no slap played within SameSwingSeconds, so it may play
    /// now (and a hit slap of the same swing right after it is dropped). Time.time of the last slap / crack that played
    /// (-100 = none yet).
    internal static float LastSlapTime { get; private set; } = -Number100;

    internal static bool TryClaim(string why)
    {
        float now = Time.time;
        bool duplicate = now >= LastSlapTime && now - LastSlapTime < SameSwingSeconds;
        if (!duplicate)
        {
            LastSlapTime = now;
        }

        ModLog.Verbose("Sound: frame " + Time.frameCount + " " + why + (duplicate
            ? " - a slap played " + (now - LastSlapTime).ToString("0.00", CultureInfo.InvariantCulture) +
              " s ago, not doubled"
            : " - plays"));
        bool tryClaim = !duplicate;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SlapOncePerSwingPatch.TryClaim:36", LogPace.Often,
                $"SlapOncePerSwingPatch.TryClaim: returns {tryClaim} (line 36)");
        }

        return tryClaim;
    }

    [HarmonyPrefix]
    private static void Prefix(EffectList __instance)
    {
        EffectList.EffectData[] entries = __instance != null ? __instance.m_effectPrefabs : null;
        GameObject whoosh = WeaponSounds.WhooshPrefab;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SlapOncePerSwingPatch.Prefix", LogPace.Often,
                $"SlapOncePerSwingPatch.Prefix: {(entries != null ? entries.Length : 0)} entries - inputs " +
                $"(__instance={__instance})");
        }

        foreach (EffectList.EffectData e in entries ?? new EffectList.EffectData[0])
        {
            if (e != null && e.m_prefab != null)
            {
                Judge(e, whoosh);
            }
        }
    }

    /// A whoosh is only logged; a hit slap of the same swing as the last one is switched off.
    private static void Judge(EffectList.EffectData e, GameObject whoosh)
    {
        if (e.m_prefab == whoosh)
        {
            ModLog.Verbose("Sound: frame " + Time.frameCount + " whoosh requested");
        }
        else if (WeaponSounds.IsHitPrefab(e.m_prefab))
        {
            float now = Time.time;
            bool duplicate = now >= LastSlapTime && now - LastSlapTime < SameSwingSeconds;
            e.m_enabled = !duplicate; // EffectList.Create skips disabled entries
            if (!duplicate)
            {
                LastSlapTime = now;
            }

            ModLog.Verbose("Sound: frame " + Time.frameCount +
                           (duplicate ? " duplicate slap of the same swing dropped" : " slap requested"));
        }
        else
        {
            // a sound that is not ours: left alone
        }
    }
}
