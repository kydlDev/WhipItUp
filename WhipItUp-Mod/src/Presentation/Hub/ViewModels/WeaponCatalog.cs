// WeaponCatalog.cs - The menu's list of weapons

using System;
using System.Collections.Generic;
using WhipItUp.Core;
using WhipItUp.Weapons;
using WeaponLadder =
    WhipItUp.Weapons.Ladder; // the game has its own global class Ladder: this alias names the mod's one

namespace WhipItUp.Ui;

/// <summary>
///     The menu's list of weapons: all 21 items (3 families x 7 ranks) with the shown name and description and, when a
///     stats provider is given, the detail blocks of the Details tab (WeaponDetailsBuilder). Pure logic (the text
///     lookup and the stats are passed in), unit-tested.
/// </summary>
internal static class WeaponCatalog
{
    /// `text` turns a localization key into the shown text (game: Loc.T). `log` gets the debug lines (null = silent).
    /// `stats` returns the numbers of a (family, rank) weapon, null for none (game: WeaponStatsReader.Read; null
    /// provider = no details at all). Expected outcome: Families x Ladder.Ranks entries, weakest rank first within each
    /// family.
    internal static List<WeaponInfo> Build(Func<string, string> text, Action<string> log = null,
        Func<string, int, WeaponStats> stats = null, Func<string, bool> familyOn = null)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"WeaponCatalog.Build(text={text}, log={log}, stats={stats}, familyOn={familyOn})");
        }

        var list = new List<WeaponInfo>();
        int withDetails = 0;
        // `WeaponLadder` (alias), not `Ladder`: the game has its own global class named Ladder, which wins over the
        // using-imported one in this namespace
        foreach (string family in WeaponSelection.Families)
        {
            withDetails += AddFamily(list, family, text, log, stats, familyOn);
        }

        if (log != null)
        {
            log("WeaponCatalog: " + list.Count + " weapon(s) built (" + WeaponSelection.Families.Length +
                " families x " + WeaponLadder.Ranks + " ranks, off families left out), " + withDetails +
                " with details");
        }

        List<WeaponInfo> build = list;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"WeaponCatalog.Build: returns {build} (line 45)");
        }

        return build;
    }

    /// Adds the weapons of one family to the list (none when the family is off in the config). Expected outcome: how
    /// many of them have detail blocks.
    private static int AddFamily(List<WeaponInfo> list, string family, Func<string, string> text, Action<string> log,
        Func<string, int, WeaponStats> stats, Func<string, bool> familyOn)
    {
        int withDetails = 0;
        bool listed = familyOn == null || familyOn(family); // [Paddle] / [Flogger] / [Whip] Enable
        if (!listed && log != null)
        {
            log("WeaponCatalog: " + family + " is off, its weapons are not listed");
        }

        for (int rank = 1; listed && rank <= WeaponLadder.Ranks; rank++)
        {
            WeaponInfo info = BuildOne(family, rank, text, log, stats);
            withDetails += info.Groups.Count > 0 ? 1 : 0;
            list.Add(info);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"WeaponCatalog.AddFamily: returns {withDetails} with details ({family}, listed {listed})");
        }

        return withDetails;
    }

    /// One weapon: its shown name and description (a missing text is logged) and, with stats, its detail blocks.
    private static WeaponInfo BuildOne(string family, int rank, Func<string, string> text, Action<string> log,
        Func<string, int, WeaponStats> stats)
    {
        string nameKey = WeaponNames.Key(family, rank);
        string descKey = WeaponNames.DescKey(family, rank);
        string name = text(nameKey) ?? "";
        string desc = text(descKey) ?? "";
        LogMissingText(nameKey, name, log);
        LogMissingText(descKey, desc, log);
        var info = new WeaponInfo(family, rank, name, desc);
        WeaponStats s = stats != null ? stats(family, rank) : null;
        if (stats != null && s == null && log != null)
        {
            log("WeaponCatalog: no stats for " + info + " - its Details tab shows no numbers");
        }

        if (s != null)
        {
            WeaponDetailsBuilder.Fill(info, s, text, log);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"WeaponCatalog.BuildOne: returns {info} (stats {s != null})");
        }

        return info;
    }

    /// An unknown key comes back as the key itself (or "$key"): a text that is still a token means the text table is
    /// missing it.
    private static void LogMissingText(string key, string shown, Action<string> log)
    {
        bool missing = shown == key || shown.StartsWith("$", StringComparison.Ordinal);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"WeaponCatalog.LogMissingText: key {key}, shown '{shown}', missing {missing}");
        }

        if (log != null && missing)
        {
            log("WeaponCatalog: no text for '" + key + "' (got '" + shown + "')");
        }
    }
}
