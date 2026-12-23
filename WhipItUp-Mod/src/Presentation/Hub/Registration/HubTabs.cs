// HubTabs.cs - The mod's menu = tabs in the KY hub of KydlCore (F6)

using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace WhipItUp.Ui;

/// <summary>
///     The mod's menu = tabs in the KY hub of KydlCore (F6). There is NO menu key, window or input lock in this mod:
///     KydlCore owns them (D-040). Row 1 of the hub shows this mod (named by SetModTitle), row 2 shows the tabs
///     registered here: Viewer and Details (the weapon list, shared choice of weapon), added by the Viewer feature's
///     Start and removed by its Stop, and Settings (the player config, with the switches), always there. What a tab
///     shows is built by the views in the Unity project (WhipItUp-Unity/Assets/WhipItUp_UI/Runtime, previewed there);
///     the game side only hands them data. A mod that registers any tab loses the automatic "Settings" tab, so the
///     settings tab is registered on purpose.
/// </summary>
internal static class HubTabs
{
    internal const string ViewerId = "viewer";
    internal const string DetailsId = "details";
    // the chosen weapon survives page switches (and hub reopenings): the list itself is read again every time a page is
    // built
    private static string _family;
    private static int _rank;

    /// The Viewer feature's Start: the weapon list and the details page. Expected outcome: both tabs are registered.
    internal static bool AddWeaponTabs()
    {
        KyTab viewer = KyHub.AddPage(Plugin.ModGuid, ViewerId, Loc.T("whipitup_tab_viewer"), WeaponKyPages.Viewer, 0,
            30);
        KyTab details = KyHub.AddPage(Plugin.ModGuid, DetailsId, Loc.T("whipitup_tab_details"), WeaponKyPages.Details,
            1, 10);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("HubTabs: weapon tabs registered viewer " + (viewer != null) + ", details " +
                           (details != null));
        }

        return viewer != null && details != null;
    }

    /// The Viewer feature's Stop. Expected outcome: both tabs are gone (true also when they were never there).
    internal static bool RemoveWeaponTabs()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HubTabs.RemoveWeaponTabs(): viewer id {ViewerId}, details id {DetailsId}");
        }

        bool viewer = RemoveTab(ViewerId); // both tabs are always removed, so no short-circuit
        bool details = RemoveTab(DetailsId);
        bool removeWeaponTabs = viewer && details;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HubTabs.RemoveWeaponTabs: returns {removeWeaponTabs} (line 66)");
        }

        return removeWeaponTabs;
    }

    private static bool RemoveTab(string id)
    {
        bool removed = KyHub.RemoveTab(Plugin.ModGuid, id);
        bool gone = !KyHub.HasTab(Plugin.ModGuid, id);
        ModLog.Verbose("HubTabs: tab '" + id + "' " + (removed ? "removed" : "was not registered") +
                       (gone ? "" : " - STILL THERE"));
        bool removeTab = gone;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HubTabs.RemoveTab: returns {removeTab} (line 97)");
        }

        return removeTab;
    }

    /// A fresh weapon list (stats are read from the game now) with the weapon chosen last time selected again. Expected
    /// outcome: a selection that remembers its changes.
    internal static WeaponSelection NewSelection()
    {
        List<WeaponInfo> weapons = WeaponCatalog.Build(k => Loc.T(k), s => ModLog.Verbose(s), WeaponStatsReader.Read,
            ModSettings.FamilyOn);
        var selection = new WeaponSelection(weapons, s => ModLog.Verbose(s));
        if (_family != null)
        {
            selection.Set(_family, _rank);
        }

        selection.Changed += (_, _) =>
        {
            _family = selection.Family;
            _rank = selection.Rank;
        };
        WeaponSelection newSelection = selection;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HubTabs.NewSelection: returns {newSelection} (line 124)");
        }

        return newSelection;
    }
}
