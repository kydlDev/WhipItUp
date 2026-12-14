// WhipCrack.cs - the crack sound of the keyed lash at its fully extended frame
using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using WhipItUp.Sounds;
using Object = UnityEngine.Object;

namespace WhipItUp.Weapons;

/// <summary>
///     Plays the whip's crack once per swing when the keyed lash reaches its fully extended frame. Split out of
///     WhipMotion (PROJECT_RULES 7).
/// </summary>
internal sealed class WhipCrack
{
    private string _lastKeyedClip;

    private float _lastKeyedT = -1f;

    private float _swingStart = -100f;

    /// D-086: the crack sound when the keyed lash reaches its fully extended frame (whips crack on every swing, not
    /// only on a hit), at the tip. Shares the hit slap's once-per-swing gate, so a hit right after the crack does not
    /// play a second slap. Expected outcome: true when the crack played this frame.
    internal bool Play(WhipLashFrames lash, string clip, float t, Transform visual, string holderName)
    {
        WhipLashFrames.Clip c = lash.Get(clip);
        bool newSwing = clip != _lastKeyedClip || t < _lastKeyedT;
        if (newSwing)
        {
            _swingStart = Time.time;
        }

        float prev = newSwing ? -1f : _lastKeyedT;
        _lastKeyedClip = clip;
        _lastKeyedT = t;
        if (c == null || c.CrackTime < 0f || !(prev < c.CrackTime && t >= c.CrackTime))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipCrack.Crack:285", LogPace.Often,
                    $"WhipCrack.Crack: returns false (line 285) - inputs (lash={lash}, clip={clip}, t={t})");
            }

            return false;
        }

        // one crack per swing: a hit of THIS swing already played its slap (TEST-021: hit 2's slap + its crack 0.26 s
        // later = a double sound)
        float slap = SlapOncePerSwingPatch.LastSlapTime;
        if (slap >= _swingStart)
        {
            ModLog.Verbose("WhipCrack: crack " + clip + " frame " + c.Crack +
                           " skipped - this swing's hit played its slap " + (Time.time - slap).ToString("0.00", CultureInfo.InvariantCulture) +
                           " s ago");
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipCrack.Crack:296", LogPace.Often,
                    $"WhipCrack.Crack: returns false (line 296) - inputs (lash={lash}, clip={clip}, t={t})");
            }

            return false;
        }

        GameObject prefab = WeaponSounds.WhipSlapPrefab;
        float x;
        float y;
        float z;
        lash.Sample(clip, c.CrackTime, c.Nodes - 1, out x, out y, out z);
        Vector3 tip = visual.TransformPoint(new Vector3(x, y, z));
        if (prefab == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("WhipCrack: crack of " + clip + " at frame " + c.Crack + " - no whip slap sound loaded");
            }

            return false;
        }

        if (!SlapOncePerSwingPatch.TryClaim("whip crack " + clip + " frame " + c.Crack + " (t " +
                                            prev.ToString("0.00", CultureInfo.InvariantCulture) + " -> " + t.ToString("0.00", CultureInfo.InvariantCulture) + ")"))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipCrack.Crack:312", LogPace.Often,
                    $"WhipCrack.Crack: returns false (line 312) - inputs (lash={lash}, clip={clip}, t={t})");
            }

            return false;
        }

        Object.Instantiate(prefab, tip, Quaternion.identity);
        ModLog.Verbose("WhipCrack: crack " + clip + " at the tip " + tip.ToString("F2", CultureInfo.InvariantCulture) + " (" +
                       holderName + ")");
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCrack.Crack:318", LogPace.Often,
                $"WhipCrack.Crack: returns true (line 318) - inputs (lash={lash}, clip={clip}, t={t})");
        }

        return true;
    }

    /// Forgets the clip of the last frame: the next keyed clip counts as a new swing.
    internal void Forget()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCrack.Forget", LogPace.Often, $"WhipCrack.Forget(): last clip {_lastKeyedClip ?? "none"}");
        }

        _lastKeyedClip = null;
    }
}
