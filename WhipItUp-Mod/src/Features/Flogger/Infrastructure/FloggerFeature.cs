// FloggerFeature.cs - The seven Flogger weapons (Whips skill)

using KydlCore.Common;
using KydlCore.Core;
using WhipItUp.Core;
using WhipItUp.Weapons;

namespace WhipItUp.Features.Flogger.Infrastructure;

/// <summary>
///     The seven Flogger weapons (Whips skill). Gate: ModSettings.FloggerOn. The items are added to the game once, at
///     startup (a game restart is needed to change a family), so Stop leaves them in place.
/// </summary>
internal sealed class FloggerFeature : IFeature
{
    internal const string FeatureId = "flogger";
    private static bool _registered;
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabled = ModSettings.FloggerOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FloggerFeature.IsEnabled: returns {isEnabled} (line 22)");
        }

        return isEnabled;
    }

    public bool Start()
    {
        if (!_registered)
        {
            new FloggerItems().Register(Plugin.Bundle, a => ModSettings.FloggerAlignmentChanged += (_, _) => a());

            MarkRegistered();
        }

        Running = true;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FloggerFeature: started (running {Running})");
        }

        return Running;
    }

    public bool Stop()
    {
        Running = false;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FloggerFeature: stopped (running {Running}; items stay until the next game start)");
        }

        return !Running;
    }

    private static void MarkRegistered()
    {
        _registered = true;
        ModLog.Verbose($"FloggerFeature: registered = {_registered}");
    }
}
