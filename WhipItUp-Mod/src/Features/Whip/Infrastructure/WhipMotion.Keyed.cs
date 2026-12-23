// WhipMotion.Keyed.cs - keyed lash playback

using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

internal sealed partial class WhipMotion : MonoBehaviour, IFallDriver
{
    /// Puts every node on its keyed position of this frame and plays the crack of the lash.
    private void ApplyKeyed(FallChains chains, WhipLashFrames lash, string clip, float t)
    {
        Transform self = transform;
        chains.Override = (c, i) => KeyedPoint(lash, clip, t, self, chains, c, i);
        chains.Pull = KeyedPull;
        chains.GravityScale = 0f;
        chains.Snap = 1f; // exactly on the keys: the lash shape is the animation, not physics
        _crack.Play(lash, clip, t, transform, Holder != null ? Holder.name : "?");
        SetMode("keyed lash " + clip);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.ApplyKeyed", LogPace.Often, $"WhipMotion.ApplyKeyed(): clip {clip}, t {t}");
        }

        if (clip != _keyedClip || Time.time >= _nextKeyedLog)
        {
            LogKeyed(chains, lash, clip, t);
            _nextKeyedLog = Time.time + KeyedLogSeconds;
            _keyedClip = clip;
        }
    }

    /// One node's keyed world position (its own position when the clip has no key for it).
    private static Vector3 KeyedPoint(WhipLashFrames lash, string clip, float t, Transform self, FallChains chains,
        int c, int i)
    {
        float x;
        float y;
        float z;
        Vector3 point = lash.Sample(clip, t, i, out x, out y, out z)
            ? self.TransformPoint(new Vector3(x, y, z))
            : chains.NodePosition(c, i);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.KeyedPoint", LogPace.Often, $"WhipMotion.KeyedPoint: returns {point} (node {i})");
        }

        return point;
    }

    /// The keyed lash's start (checked against the real lash start when the clip changed) and tip, for the log.
    private void LogKeyed(FallChains chains, WhipLashFrames lash, string clip, float t)
    {
        float x;
        float y;
        float z;
        Transform self = transform;
        lash.Sample(clip, t, 0, out x, out y, out z);
        Vector3 start = self.TransformPoint(new Vector3(x, y, z));
        if (clip != _keyedClip && chains.ChainCount > 0)
        {
            ModLog.Check("WhipMotion: keyed lash start vs the real lash start (" + clip + ")",
                (start - chains.RootPosition(0)).magnitude, 0.0, MaxRootGap, "m");
        }

        lash.Sample(clip, t, chains.ChainCount > 0 ? chains.NodeCount(0) - 1 : 0, out x, out y, out z);
        ModLog.Verbose("WhipMotion: keyed lash " + clip + " t " + t.ToString("0.00", CultureInfo.InvariantCulture) +
                       ", tip " +
                       self.TransformPoint(new Vector3(x, y, z)).ToString("F2", CultureInfo.InvariantCulture) +
                       ", lash start " +
                       start.ToString("F2", CultureInfo.InvariantCulture)
                       + ", visual scale " + self.lossyScale.x.ToString("0.00", CultureInfo.InvariantCulture));
    }
}
