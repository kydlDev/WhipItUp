// PaddleFeature.cs - The seven Paddle weapons (Clubs skill)

using KydlCore.Common;
using KydlCore.Core;
using WhipItUp.Core;
using WhipItUp.Weapons;

namespace WhipItUp.Features.Paddle.Infrastructure;

/// <summary>
///     The seven Paddle weapons (Clubs skill). Gate: ModSettings.PaddleOn. The items are added to the game once, at
///     startup (a game restart is needed to change a family), so Stop leaves them in place.
/// </summary>
internal sealed class PaddleFeature : IFeature
{
    internal const string FeatureId = "paddle";
    private static bool _registered;
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabled = ModSettings.PaddleOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PaddleFeature.IsEnabled: returns {isEnabled} (line 22)");
        }

        return isEnabled;
    }

    public bool Start()
    {
        if (!_registered)
        {
            new PaddleItems().Register(Plugin.Bundle, a => ModSettings.PaddleAlignmentChanged += (_, _) => a());

            MarkRegistered();
        }

        Running = true;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PaddleFeature: started (running {Running})");
        }

        return Running;
    }

    public bool Stop()
    {
        Running = false;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PaddleFeature: stopped (running {Running}; items stay until the next game start)");
        }

        return !Running;
    }

    private static void MarkRegistered()
    {
        _registered = true;
        ModLog.Verbose($"PaddleFeature: registered = {_registered}");
    }
}
