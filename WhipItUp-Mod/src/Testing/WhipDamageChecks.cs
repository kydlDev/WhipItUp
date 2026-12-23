// WhipDamageChecks.cs - the in-game check of the damage of the whips' second attack

using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Weapons;

namespace WhipItUp.Testing;

/// <summary>Compares attack 2 with attack 1 of every whip rank in the object database (read-only).</summary>
internal static class WhipDamageChecks
{
    private const float RatioTolerance = 0.01f;
    private const int RankCount = 7;

    /// <summary>Expected outcome: PASS when attack 2 does `want` x the damage of attack 1 on every rank.</summary>
    internal static string Run(float want)
    {
        var bad = new List<string>();
        int n = 0;
        for (int rank = 1; rank <= RankCount; rank++)
        {
            string name = WhipItems.FamilyName + "_V" + rank;
            ItemDrop.ItemData.SharedData sh = SharedOf(name);
            if (sh == null || sh.m_attack == null || sh.m_secondaryAttack == null)
            {
                bad.Add(name + " missing");
                continue;
            }

            n++;
            float ratio = sh.m_secondaryAttack.m_damageMultiplier / Mathf.Max(0.0001f, sh.m_attack.m_damageMultiplier);
            if (Mathf.Abs(ratio - want) > RatioTolerance)
            {
                bad.Add(name + " x" + ratio.ToString("0.##", CultureInfo.InvariantCulture));
            }
        }

        string r = bad.Count == 0
            ? "PASS: " + n + " whip(s), attack 2 = x" + want.ToString("0.##", CultureInfo.InvariantCulture) +
              " of attack 1 (Whip.GrabDamage)"
            : "FAIL: attack 2 / attack 1 damage should be x" + want.ToString("0.##", CultureInfo.InvariantCulture) +
              ": " +
              string.Join(", ", bad.ToArray());
        ModLog.Verbose($"WhipDamageChecks.Run({want}): returns {r}");
        return r;
    }

    /// The item's shared data from the object database, or null when the prefab or its ItemDrop is missing.
    private static ItemDrop.ItemData.SharedData SharedOf(string prefabName)
    {
        GameObject go = ObjectDB.instance.GetItemPrefab(prefabName);
        ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
        ModLog.Verbose($"WhipDamageChecks.SharedOf: {prefabName} -> {(drop != null ? "found" : "missing")}");
        return drop != null ? drop.m_itemData.m_shared : null;
    }
}
