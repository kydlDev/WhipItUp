// MetalCostChecks.cs - the flat metal cost check of the in-game test World_MetalCostFlat (split from InGameTests)

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using WhipItUp.Weapons;

namespace WhipItUp.Testing;

/// <summary>
///     D-105: every weapon's rank metal costs Ladder.MetalBaseAmount to craft and a flat Ladder.MetalAmountPerLevel for
///     each upgrade (asked through the game's own Piece.Requirement.GetAmount, so FlatUpgradePatch is part of the
///     check). Split from <see cref="InGameTests" /> to keep its type couplings under the limit.
/// </summary>
internal static class MetalCostChecks
{
    /// <summary>Checks every recipe of the expected prefabs. Expected outcome: the PASS / FAIL line.</summary>
    internal static string Run(IEnumerable<string> expectedList)
    {
        var expected = expectedList.ToList();
        int found = FlatUpgradePatch.Scan();
        int checkedN = 0;
        var bad = new List<string>();
        foreach (Recipe r in ObjectDB.instance.m_recipes)
        {
            checkedN += r != null && r.m_item != null && expected.Contains(r.m_item.name)
                ? CheckMetals(r, bad)
                : 0;
        }

        string pass = "PASS: " + checkedN + " recipe(s), metal q1..q4 = " + Weapons.Ladder.MetalBaseAmount + "/" +
                      Weapons.Ladder.MetalAmountPerLevel + "/" + Weapons.Ladder.MetalAmountPerLevel + "/" +
                      Weapons.Ladder.MetalAmountPerLevel + " (" + found + " flat requirement(s))";
        string wrong = "FAIL: " + bad.Count + " of " + checkedN + " wrong (q1/q2/q3/q4): " +
                       string.Join(", ", bad.Take(5).ToArray());
        string r2 = bad.Count == 0 ? pass : wrong;
        if (checkedN == 0)
        {
            r2 = "FAIL: no rank metal found in the WhipItUp recipes";
        }

        ModLog.Verbose("MetalCostChecks.Run: " + r2);
        return r2;
    }

    /// The rank's own metal requirements of one recipe cost Ladder.MetalBaseAmount / MetalAmountPerLevel x3 at quality
    /// 1..4; a wrong one is added to `bad`. Expected outcome: how many requirements were checked.
    internal static int CheckMetals(Recipe r, List<string> bad)
    {
        int rank;
        int checkedHere = 0;
        if (int.TryParse(r.m_item.name.Substring(r.m_item.name.LastIndexOf('V') + 1), out rank))
        {
            // the rank's OWN metal (V2 also uses 2 Bronze as a normal ingredient)
            string[] metals = Weapons.Ladder.MetalIds[Weapons.Ladder.Index(rank)];
            string want = Weapons.Ladder.MetalBaseAmount + "/" + Weapons.Ladder.MetalAmountPerLevel + "/" +
                          Weapons.Ladder.MetalAmountPerLevel + "/" + Weapons.Ladder.MetalAmountPerLevel;
            foreach (Piece.Requirement req in r.m_resources.Where(q => q != null && q.m_resItem != null &&
                                                                       metals.Contains(q.m_resItem.name)))
            {
                checkedHere++;
                string got = req.GetAmount(1) + "/" + req.GetAmount(2) + "/" + req.GetAmount(3) + "/" +
                             req.GetAmount(4);
                if (got != want)
                {
                    bad.Add(r.m_item.name + " " + req.m_resItem.name + " " + got);
                }
            }
        }

        ModLog.Verbose(
            $"MetalCostChecks.CheckMetals: {r.m_item.name}: {checkedHere} metal requirement(s) checked, {bad.Count} " +
            $"wrong so far");
        return checkedHere;
    }
}
