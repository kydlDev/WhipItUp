// HitStopMath.cs - Pure maths of the whip hit-stop (T-019, WhipHitStopPatch)

using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>Pure maths of the whip hit-stop (T-019, WhipHitStopPatch); no game types, unit-tested.</summary>
internal static class HitStopMath
{
    /// The pause a whip hit gets: the setting, but never longer than the game's own pause and never negative. A vanilla
    /// value of 0 or less is passed through unchanged. Expected outcome: 0..vanilla.
    internal static float Duration(float vanilla, float setting)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HitStopMath.Duration", LogPace.Often,
                $"HitStopMath.Duration(vanilla={vanilla}, setting={setting})");
        }

        // Stryker disable once Equality : for a vanilla value of exactly 0 the clamp below also gives 0
        if (vanilla <= 0f)
        {
            float duration = vanilla;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("HitStopMath.Duration:26", LogPace.Often,
                    $"HitStopMath.Duration: returns {duration} (line 26)");
            }

            return duration;
        }

        // Stryker disable once Equality : at the boundaries (setting == vanilla, setting == 0) both branches return the
        // same number
        {
            float durationResult = setting > vanilla ? vanilla : setting;
            if (setting < 0f)
            {
                durationResult = 0f;
            }

            if (RuleLog.IsOn())
            {
                RuleLog.Every("HitStopMath.Duration:39", LogPace.Often,
                    $"HitStopMath.Duration: returns {durationResult} (line 39)");
            }

            return durationResult;
        }
    }
}
