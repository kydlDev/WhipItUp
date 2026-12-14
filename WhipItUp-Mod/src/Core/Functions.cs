// Functions.cs - Which functionalities of WhipItUp are on (PROJECT_RULES 11, user 2026-10-30)

using System;
using WhipItUp.Core;

namespace WhipItUp;

/// <summary>
///     Which functionalities of WhipItUp are on (PROJECT_RULES 11, user 2026-10-30). Pure: no game types, unit tested.
///     A functionality works only when [General] Enable Mod AND its own [Section] Enable are on. Off = it is not added
///     to the game / not shown. Functionalities: Paddle, Flogger, Whip (weapon families) and Viewer (the weapon viewer
///     + details tabs in the KY hub).
/// </summary>
internal static class Functions
{
    /// Expected outcome: true only when both switches are on.
    internal static bool IsOn(bool enableAll, bool own)
    {
        bool isOn = enableAll && own;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Functions.IsOn:18", LogPace.Often, $"Functions.IsOn: returns {isOn} (line 18)");
        }

        return isOn;
    }

    /// The Whips skill is shared by the flogger and the whip: it is needed when at least one of them is on. Expected
    /// outcome: false only when both are off.
    internal static bool SkillNeeded(bool flogger, bool whip)
    {
        bool skillNeeded = flogger || whip;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Functions.SkillNeeded: returns {skillNeeded} (line 26)");
        }

        return skillNeeded;
    }

    /// Is the weapon family (Paddle / Flogger / Whip, case ignored) on? Unknown names are off. Expected outcome: the
    /// matching flag, false for an unknown name.
    internal static bool FamilyOn(string family, bool paddle, bool flogger, bool whip)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Functions.FamilyOn(family={family}, paddle={paddle}, flogger={flogger}, whip={whip})");
        }

        if (string.Equals(family, "Paddle", StringComparison.OrdinalIgnoreCase))
        {
            bool familyOn = paddle;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"Functions.FamilyOn: returns {familyOn} (line 46)");
            }

            return familyOn;
        }

        if (string.Equals(family, "Flogger", StringComparison.OrdinalIgnoreCase))
        {
            bool familyOnResult = flogger;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"Functions.FamilyOn: returns {familyOnResult} (line 57)");
            }

            return familyOnResult;
        }

        if (string.Equals(family, "Whip", StringComparison.OrdinalIgnoreCase))
        {
            bool familyOnValue = whip;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"Functions.FamilyOn: returns {familyOnValue} (line 68)");
            }

            return familyOnValue;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"Functions.FamilyOn: returns false (line 79) - inputs (family={family}, paddle={paddle}, " +
                $"flogger={flogger}, whip={whip})");
        }

        return false;
    }

    /// The viewer / details tabs show weapons, so they are shown when the viewer is on AND at least one family is on.
    internal static bool ViewerShown(bool viewer, bool paddle, bool flogger, bool whip)
    {
        bool viewerShown = viewer && (paddle || flogger || whip);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Functions.ViewerShown: returns {viewerShown} (line 87)");
        }

        return viewerShown;
    }
}
