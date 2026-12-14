// SkillFeature.cs - The Whips skill, shared by the flogger and the whip

using KydlCore.Common;
using KydlCore.Core;
using WhipItUp.Core;
using WhipItUp.Weapons;

namespace WhipItUp.Features.Skill.Infrastructure;

/// <summary>
///     The Whips skill, shared by the flogger and the whip. Gate: ModSettings.SkillOn (flogger or whip on). Registered
///     once, before the game creates the player's Skills.
/// </summary>
internal sealed class SkillFeature : IFeature
{
    internal const string FeatureId = "skill";
    private static bool _registered;
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabled = ModSettings.SkillOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SkillFeature.IsEnabled: returns {isEnabled} (line 22)");
        }

        return isEnabled;
    }

    public bool Start()
    {
        if (!_registered)
        {
            WhipSkill.Register();
            MarkRegistered();
        }

        Running = true;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SkillFeature: started (running {Running})");
        }

        return Running;
    }

    public bool Stop()
    {
        Running = false;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SkillFeature: stopped (running {Running}; the skill stays until the next game start)");
        }

        return !Running;
    }

    private static void MarkRegistered()
    {
        _registered = true;
        ModLog.Verbose($"SkillFeature: registered = {_registered}");
    }
}
