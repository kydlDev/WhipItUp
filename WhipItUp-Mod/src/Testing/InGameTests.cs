// InGameTests.cs - In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Weapons;

namespace WhipItUp.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`). Startup_* run when the main menu is reached; World_* run 5 s after a world is loaded, and again
///     whenever the user presses GameProbe's RetestKey (PageDown) - e.g. after equipping a whip for the coil test. Each
///     returns "PASS: ..." / "FAIL: ..." / "SKIP: ..." with the numbers (units) that decided it. Read-only: nothing is
///     changed. Note: outside namespace WhipItUp.Weapons write `Weapons.Ladder` (the game has its own global `Ladder`,
///     MISTAKES 2026-10-22).
/// </summary>
[SuppressMessage("Major Code Smell", "S1200:Classes should not be coupled to too many other classes",
    Justification = "In-game tests touch many game types by design; each test is a small separate method")]
internal static class InGameTests
{
    private const float Number0p01 = 0.01f;
    private const int Number7 = 7;
    private const float Number6 = 6f;

    private static readonly string[] Families = { "Paddle", "Flogger", WhipItems.FamilyName };

    private static readonly AccessTools.FieldRef<Character, Animator> AnimatorRef =
        AccessTools.FieldRefAccess<Character, Animator>("m_animator");

    internal static string Startup_ConfigBound()
    {
        if (ModSettings.EnableMod == null || ModSettings.DebugLog == null)
        {
            return "FAIL: ModSettings.Bind did not run (EnableMod / DebugLog null)";
        }

        string r = ModSettings.On
            ? "PASS: EnableMod on, paddle " + ModSettings.PaddleOn + ", flogger " + ModSettings.FloggerOn + ", whip " +
              ModSettings.WhipOn + ", viewer " + ModSettings.ViewerOn + ", debug log " + ModSettings.DebugLog.Value
            : "SKIP: EnableMod is off in the config";
        ModLog.Verbose("InGameTests: Startup_ConfigBound -> " + r);
        return r;
    }

    internal static string Startup_BundleLoaded()
    {
        AssetBundle b = Plugin.Bundle;
        string r = b != null
            ? "PASS: bundle '" + Plugin.BundleName + "' with " + b.GetAllAssetNames().Length + " asset(s)"
            : "FAIL: Plugin.Bundle is null - no weapon models / sounds";
        ModLog.Verbose("InGameTests: Startup_BundleLoaded -> " + r);
        return r;
    }

    internal static string Startup_WhipSkillRegistered()
    {
        if (!ModSettings.SkillOn)
        {
            return "SKIP: flogger and whip are off, the Whips skill is not registered";
        }

        Skills.SkillType t = WhipSkill.Type;
        string r = t != Skills.SkillType.None
            ? "PASS: skill type " + (int)t
            : "FAIL: the Whips skill is not registered (items fall back to Clubs)";
        ModLog.Verbose("InGameTests: Startup_WhipSkillRegistered -> " + r);
        return r;
    }

    /// Every family x rank prefab (3 x 7 = 21) is in ObjectDB.
    internal static string World_AllWeaponsInObjectDB()
    {
        if (ObjectDB.instance == null)
        {
            return "SKIP: ObjectDB not ready";
        }

        var missing = Expected().Where(n => ObjectDB.instance.GetItemPrefab(n) == null).ToList();
        string r = Result("ObjectDB", missing);
        ModLog.Verbose("InGameTests: World_AllWeaponsInObjectDB -> " + r);
        return r;
    }

    /// Every family x rank prefab is in ZNetScene (needed to drop / sync it).
    internal static string World_AllWeaponsInZNetScene()
    {
        if (ZNetScene.instance == null)
        {
            return "SKIP: ZNetScene not ready";
        }

        var missing = Expected().Where(n => ZNetScene.instance.GetPrefab(n) == null).ToList();
        string r = Result("ZNetScene", missing);
        ModLog.Verbose("InGameTests: World_AllWeaponsInZNetScene -> " + r);
        return r;
    }

    /// The whip in the local player's hand, coiled: bones follow the coil (mismatch ~0) and bend by the chord angle
    /// (WhipMotion.LogCoilHealth).
    internal static string World_WhipCoilHealth()
    {
        if (!ModSettings.WhipOn)
        {
            return "SKIP: the whip is off in the config";
        }

        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "SKIP: no local player";
        }

        WhipMotion held = WhipMotion.Live.FirstOrDefault(w => w != null && w.Holder == player);
        string r;
        if (held == null)
        {
            r = "SKIP: no whip in the hand - equip one, stand still 2 s, press PageDown (GameProbe re-runs the tests)";
        }
        else if (held.Mode != "coiled")
        {
            r = "SKIP: whip not coiled (mode '" + held.Mode + "') - stand still and press PageDown";
        }
        else if (!held.LastCoilOk.HasValue || Time.time - held.LastCoilAt > Number6)
        {
            r = "SKIP: no coil check in the last 6 s (it runs every 3 s while coiled) - press PageDown again";
        }
        else
        {
            r = (held.LastCoilOk.Value ? "PASS: " : "FAIL: ") + held.LastCoilDetail;
        }

        ModLog.Verbose("InGameTests: World_WhipCoilHealth -> " + r);
        return r;
    }

    /// The item's shared data from the object database, or null when the prefab or its ItemDrop is missing.
    private static ItemDrop.ItemData.SharedData SharedOf(string prefabName)
    {
        GameObject go = ObjectDB.instance.GetItemPrefab(prefabName);
        ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
        ModLog.Verbose($"InGameTests.SharedOf: {prefabName} -> {(drop != null ? "found" : "missing")}");
        return drop != null ? drop.m_itemData.m_shared : null;
    }

    /// T-017 (D-061): every whip's attack 2 does Whip.GrabDamage (default 2) x the damage of attack 1 (attack 1
    /// multiplier 1).
    internal static string World_WhipAttack2Damage()
    {
        if (!ModSettings.WhipOn)
        {
            return "SKIP: the whip is off in the config";
        }

        if (ObjectDB.instance == null)
        {
            return "SKIP: ObjectDB not ready";
        }

        float want = ModSettings.WhipGrabDamage.Value;
        var bad = new List<string>();
        int n = 0;
        for (int rank = 1; rank <= Number7; rank++)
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
            if (Mathf.Abs(ratio - want) > Number0p01)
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
        ModLog.Verbose("InGameTests: World_WhipAttack2Damage -> " + r);
        return r;
    }

    /// T-023: the 4 body clips (bundle) and the 4 keyed lash clips are loaded.
    internal static string World_WhipClipsLoaded()
    {
        if (!ModSettings.WhipOn)
        {
            return "SKIP: the whip is off in the config";
        }

        WhipLashFrames lash = WhipAnimations.Lash;
        string r = WhipAnimChecks.Clips(WhipAnimations.BodyClipsLoaded, WhipAnimations.BodyClipsExpected,
            lash != null ? lash.Count : 0, WhipAnimations.LashClipsExpected);
        ModLog.Verbose("InGameTests: World_WhipClipsLoaded -> " + r);
        return r;
    }

    /// T-023: with a whip in hand the local player's animator plays the whip clips (all slots); without one it has the
    /// game's controller back.
    internal static string World_WhipControllerState()
    {
        if (!ModSettings.WhipOn)
        {
            return "SKIP: the whip is off in the config";
        }

        Player player = Player.m_localPlayer;
        string r;
        if (player == null)
        {
            r = "SKIP: no local player";
        }
        else
        {
            Animator a = AnimatorRef(player);
            // a whip VISUAL on the player (in the hand, or sheathed on the back while at a crafting station / weapons
            // hidden): the clips stay on while it exists (TEST-034: E at a workbench hid the whip, GetCurrentWeapon was
            // null but the visual was still on the back)
            bool holds = WhipMotion.Live.Any(m => m != null && m.Holder == player);
            r = a == null
                ? "SKIP: the player has no animator yet"
                : WhipAnimChecks.Controller(ModSettings.WhipCustomAnimations.Value, holds, WhipAnimations.IsAttached(a),
                    a.runtimeAnimatorController is AnimatorOverrideController,
                    WhipAnimations.ReplacedSlots(a), WhipAnimations.BodyClipsExpected);
        }

        ModLog.Verbose("InGameTests: World_WhipControllerState -> " + r);
        return r;
    }

    /// T-023: no controller swap this session lost an animator layer state (TEST-020: lying on the floor after a weapon
    /// switch).
    internal static string World_WhipSwapsKeptState()
    {
        if (!ModSettings.WhipOn)
        {
            return "SKIP: the whip is off in the config";
        }

        string r = WhipAnimChecks.Swaps(WhipAnimations.Swaps, WhipAnimations.SwapsLosingState,
            WhipAnimations.LastSwapLoss);
        ModLog.Verbose("InGameTests: World_WhipSwapsKeptState -> " + r);
        return r;
    }

    /// D-105: every weapon's rank metal costs Ladder.MetalBaseAmount to craft and a flat Ladder.MetalAmountPerLevel for
    /// each upgrade (asked through the game's own Piece.Requirement.GetAmount, so FlatUpgradePatch is part of the
    /// check).
    internal static string World_MetalCostFlat()
    {
        // FlatUpgradePatch does nothing while [General] Enable Mod is off (by design), so the game's own 1x / 2x / 4x
        // cost is what the recipes show then: that is not a bug, and reporting it as FAIL hid real results in every
        // report while the test profile had EnableMod off
        if (!ModSettings.On)
        {
            return "SKIP: EnableMod is off in the config - the flat upgrade cost patch is inert while the mod is off";
        }

        if (OnFamilies().Count == 0)
        {
            return "SKIP: every weapon family is off in the config";
        }

        if (ObjectDB.instance == null)
        {
            return "SKIP: ObjectDB not ready";
        }

        int found = FlatUpgradePatch.Scan();
        int checkedN = 0;
        var bad = new List<string>();
        foreach (Recipe r in ObjectDB.instance.m_recipes)
        {
            checkedN += r != null && r.m_item != null && Expected().Contains(r.m_item.name)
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

        ModLog.Verbose("InGameTests: World_MetalCostFlat -> " + r2);
        return r2;
    }

    /// The rank's own metal requirements of one recipe cost Ladder.MetalBaseAmount / MetalAmountPerLevel x3 at quality
    /// 1..4; a wrong one is added to `bad`. Expected outcome: how many requirements were checked.
    private static int CheckMetals(Recipe r, List<string> bad)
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
            $"InGameTests.CheckMetals: {r.m_item.name}: {checkedHere} metal requirement(s) checked, {bad.Count} " +
            $"wrong so far");
        return checkedHere;
    }

    /// The prefab names of the families that are on ([Paddle] / [Flogger] / [Whip] Enable): a family that is off is not
    /// registered, so it is not expected.
    private static IEnumerable<string> Expected()
    {
        foreach (string f in OnFamilies())
        {
            for (int rank = 1; rank <= Weapons.Ladder.Ranks; rank++)
            {
                yield return Weapons.Ladder.PrefabName(f, rank);
            }
        }
    }

    private static List<string> OnFamilies()
    {
        return Families.Where(ModSettings.FamilyOn).ToList();
    }

    private static string Result(string where, List<string> missing)
    {
        List<string> on = OnFamilies();
        if (on.Count == 0)
        {
            return "SKIP: every weapon family is off in the config";
        }

        int expected = on.Count * Weapons.Ladder.Ranks;
        return missing.Count == 0
            ? "PASS: all " + expected + " weapons (" + string.Join(", ", on.ToArray()) + " V1-V" +
              Weapons.Ladder.Ranks + ") in " + where
            : "FAIL: " + missing.Count + " of " + expected + " missing in " + where + ": " +
              string.Join(", ", missing.ToArray());
    }
}
