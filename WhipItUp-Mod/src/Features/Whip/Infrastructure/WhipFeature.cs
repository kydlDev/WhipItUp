// WhipFeature.cs - The seven Whip weapons with their own animations and lash (Whips skill)

using KydlCore.Common;
using KydlCore.Core;
using WhipItUp.Core;
using WhipItUp.Weapons;

namespace WhipItUp.Features.Whip.Infrastructure;

/// <summary>
///     The seven Whip weapons with their own animations and lash (Whips skill). Gate: ModSettings.WhipOn. The items are
///     added to the game once, at startup (a game restart is needed to change a family), so Stop leaves them in place.
/// </summary>
internal sealed class WhipFeature : IFeature
{
    internal const string FeatureId = "whip";
    private static bool _registered;
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabled = ModSettings.WhipOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipFeature.IsEnabled: returns {isEnabled} (line 22)");
        }

        return isEnabled;
    }

    public bool Start()
    {
        if (!_registered)
        {
            new WhipItems().Register(Plugin.Bundle, a => ModSettings.WhipAlignmentChanged += (_, _) => a());
            WhipAnimations.Load(Plugin.Bundle); // T-013 custom whip clips + keyed lash
            MarkRegistered();
        }

        Running = true;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipFeature: started (running {Running})");
        }

        return Running;
    }

    public bool Stop()
    {
        Running = false;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipFeature: stopped (running {Running}; items stay until the next game start)");
        }

        return !Running;
    }

    private static void MarkRegistered()
    {
        _registered = true;
        ModLog.Verbose($"WhipFeature: registered = {_registered}");
    }
}
