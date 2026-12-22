// Bleed.cs - The bleeding of the flogger / whip ranks: the shared effect of KydlCore, one per weapon

using System.Globalization;
using KydlCore.Common;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The bleeding of the flogger / whip ranks: KydlCore's shared effect, one per weapon (its own damage).
/// </summary>
internal static class Bleed
{
    /// One registered effect per item (unique name = unique hash). Returns null (and logs) if KyStatusEffects refuses
    /// it.
    internal static KyBleed Create(string itemName, float damagePerSecond, float seconds)
    {
        var se = KyBleed.Create("SE_" + itemName + "_Bleed", damagePerSecond, seconds);
        se.m_name = Loc.Token("whipitup_status_bleeding");
        se.m_tooltip = Loc.T("whipitup_status_bleeding_tooltip",
            damagePerSecond.ToString("0.#", CultureInfo.InvariantCulture),
            seconds.ToString("0.#", CultureInfo.InvariantCulture));
        if (!KyStatusEffects.Add(se))
        {
            ModLog.Warn("Bleed: KyStatusEffects did not accept '" + se.name + "' - " + itemName +
                        " will not make targets bleed");
            if (RuleLog.IsOn())
            {
                ModLog.Every("Bleed.Create:155", LogPace.Often,
                    $"Bleed.Create: returns null (line 155) - inputs (itemName={itemName}, " +
                    $"damagePerSecond={damagePerSecond}, seconds={seconds})");
            }

            return null;
        }

        ModLog.Verbose("Bleed: '" + se.name + "' registered (" +
                       damagePerSecond.ToString("0.#", CultureInfo.InvariantCulture) + "/s x " + seconds +
                       " s)");
        KyBleed create = se;
        if (RuleLog.IsOn())
        {
            ModLog.Every("Bleed.Create:160", LogPace.Often, $"Bleed.Create: returns {create} (line 160)");
        }

        return create;
    }
}
