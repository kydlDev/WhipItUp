// LogPace.cs - the throttle intervals of the log lines that run every frame

namespace WhipItUp.Core;

/// <summary>
///     How often a hot log line may write (seconds), for ModLog.Every / IsDue and RuleLog.Every / Due. Named so the
///     intervals say what they mean (Sonar S109).
/// </summary>
internal static class LogPace
{
    /// <summary>Twice a second: the quickest pace, for the lines of a jump.</summary>
    internal const double Quick = 0.5d;

    /// <summary>Every 2 s: the default for a per-frame method.</summary>
    internal const double Often = 2d;

    /// <summary>Every 5 s: a condition that holds for a while.</summary>
    internal const double Seldom = 5d;

    /// <summary>Every 10 s: a state that rarely changes.</summary>
    internal const double Rare = 10d;
}
