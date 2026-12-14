// FlatUpgradePatch.cs - D-105 (user 2026-10-24)

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     D-105 (user 2026-10-24): the rank metal of every WhipItUp weapon costs a FLAT Ladder.MetalAmountPerLevel (2) for
///     each upgrade (quality 2, 3 and 4). The game's Piece.Requirement.GetAmount would charge 1x / 2x / 4x
///     amountPerLevel, so for the metal requirement of our recipes the result becomes amountPerLevel. The other
///     ingredients keep the game's rule. Our requirements are found by scanning ObjectDB's recipes once per ObjectDB
///     (the game makes new Requirement objects per world).
/// </summary>
[HarmonyPatch(typeof(Piece.Requirement), nameof(Piece.Requirement.GetAmount))]
internal static class FlatUpgradePatch
{
    private static readonly HashSet<Piece.Requirement> Flat = new();
    private static ObjectDB _scanned;
    private static int _scannedRecipes = -1;

    [HarmonyPostfix]
    private static void Postfix(Piece.Requirement __instance, int qualityLevel, ref int __result)
    {
        if (qualityLevel <= 1 || !ModSettings.On)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("FlatUpgradePatch.Postfix:35", LogPace.Often,
                    $"FlatUpgradePatch.Postfix: returns (line 35) - inputs (__instance={__instance}, " +
                    $"qualityLevel={qualityLevel}, __result={__result})");
            }

            return;
        }

        Scan();
        if (!Flat.Contains(__instance))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("FlatUpgradePatch.Postfix:48", LogPace.Often,
                    $"FlatUpgradePatch.Postfix: returns (line 48) - inputs (__instance={__instance}, " +
                    $"qualityLevel={qualityLevel}, __result={__result})");
            }

            return;
        }

        int game = __result;
        __result = __instance.m_amountPerLevel;
        if (game != __result)
        {
            ModLog.Verbose("FlatUpgrade: " + (__instance.m_resItem != null ? __instance.m_resItem.name : "?") +
                           " at quality " + qualityLevel + ": " + game + " -> " + __result + " (flat per upgrade)");
        }
    }

    /// Collects the metal requirement of every WhipItUp recipe. Expected outcome: the number of requirements found (21
    /// with all weapons).
    internal static int Scan()
    {
        ObjectDB db = ObjectDB.instance;
        if (db == null || db.m_recipes == null)
        {
            int scan = Flat.Count;
            if (RuleLog.IsOn())
            {
                ModLog.Every("FlatUpgradePatch.Scan:73", LogPace.Often,
                    $"FlatUpgradePatch.Scan: returns {scan} (line 73)");
            }

            return scan;
        }

        if (db == _scanned && db.m_recipes.Count == _scannedRecipes)
        {
            int scanResult = Flat.Count;
            if (RuleLog.IsOn())
            {
                ModLog.Every("FlatUpgradePatch.Scan:84", LogPace.Often, $"FlatUpgradePatch.Scan: returns {scanResult} (line 84)");
            }

            return scanResult;
        }

        Flat.Clear();
        foreach (Recipe r in db.m_recipes)
        {
            if (r == null || r.m_item == null || r.m_resources == null)
            {
                continue;
            }

            int rank = RankOf(r.m_item.name);
            if (rank < 1)
            {
                continue;
            }

            string[] metals = Ladder.MetalIds[Ladder.Index(rank)];
            foreach (Piece.Requirement req in r.m_resources)
            {
                if (req != null && req.m_resItem != null && Array.IndexOf(metals, req.m_resItem.name) >= 0)
                {
                    Flat.Add(req);
                }
            }
        }

        _scanned = db;
        _scannedRecipes = db.m_recipes.Count;
        ModLog.Verbose("FlatUpgrade: " + Flat.Count + " rank-metal requirement(s) of WhipItUp recipes cost a flat " +
                       Ladder.MetalAmountPerLevel + " per upgrade (" + db.m_recipes.Count + " recipes scanned)");
        int scan3 = Flat.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FlatUpgradePatch.Scan:115", LogPace.Often, $"FlatUpgradePatch.Scan: returns {scan3} (line 115)");
        }

        return scan3;
    }

    /// "Whip_V3" -> 3 for our three families, else 0.
    private static int RankOf(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("FlatUpgradePatch.RankOf", LogPace.Often, $"FlatUpgradePatch.RankOf(prefab={prefab})");
        }

        foreach (string fam in new[] { "Paddle", "Flogger", WhipItems.FamilyName })
        {
            string pre = fam + "_V";
            int n;
            if (prefab.StartsWith(pre, StringComparison.Ordinal) && int.TryParse(prefab.Substring(pre.Length), out n) && n >= 1 &&
                n <= Ladder.Ranks)
            {
                int rankOf = n;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("FlatUpgradePatch.RankOf:140", LogPace.Often,
                        $"FlatUpgradePatch.RankOf: returns {rankOf} (line 140)");
                }

                return rankOf;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FlatUpgradePatch.RankOf:151", LogPace.Often,
                $"FlatUpgradePatch.RankOf: returns 0 (line 151) - inputs (prefab={prefab})");
        }

        return 0;
    }
}
