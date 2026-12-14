// WhipLashFrames.cs - The keyed whip lash of the custom whip clips (T-013, D-084)

using System;
using System.Collections.Generic;
using System.Globalization;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The keyed whip lash of the custom whip clips (T-013, D-084): per clip and frame (30 fps) the lash nodes in the
///     whip's model space (Unity space of Whip.fbx, metres before the item scale), made in Blender
///     (WhipItUp-Blender/scripts/anim_lash_frames.py) and embedded as whip_lash_frames.txt. Pure logic (no Unity /
///     Valheim types): parsing and sampling are unit-tested. Logging goes through the injected log (null = silent).
/// </summary>
internal sealed class WhipLashFrames
{
    private const int Number22 = 2;

    private const int Number2 = 2;

    private readonly Dictionary<string, Clip> _clips = new(StringComparer.Ordinal);
    internal int Count => _clips.Count;
    internal IEnumerable<string> Names => _clips.Keys;

    /// Parses the text. Bad lines are skipped and logged; a clip with missing frames is dropped. Expected outcome: the
    /// clips read.
    internal static WhipLashFrames Parse(string text, Action<string> log)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"WhipLashFrames.Parse(): text of {text?.Length ?? 0} chars, log set {log != null}");
        }

        var f = new WhipLashFrames();
        if (string.IsNullOrEmpty(text))
        {
            log?.Invoke("WhipLashFrames: no text - no keyed lash");
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"WhipLashFrames.Parse: returns {f.Count} clips (no text)");
            }

            return f;
        }

        var reader = new LashReader(f._clips, log);
        foreach (string raw in text.Split('\n'))
        {
            reader.Feed(raw);
        }

        reader.Close();
        log?.Invoke("WhipLashFrames: " + f._clips.Count + " clip(s) read, " + reader.Skipped + " line(s) skipped");
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"WhipLashFrames.Parse: returns {f.Count} clips, {reader.Skipped} lines skipped");
        }

        return f;
    }

    internal Clip Get(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Clip.Get", LogPace.Often, $"Clip.Get(name={name})");
        }

        Clip c = null;
        Clip getResult = name != null && _clips.TryGetValue(name, out c) ? c : null;
        Clip get = getResult;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("WhipLashFrames.Get:210", LogPace.Often, $"WhipLashFrames.Get: returns {get} (line 210)");
        }

        return get;
    }

    /// Node position at normalized clip time t (0..1, clamped), linear between frames. Expected outcome: false when the
    /// clip / node is unknown.
    internal bool Sample(string clip, float t, int node, out float x, out float y, out float z)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Clip.Sample", LogPace.Often, $"Clip.Sample(clip={clip}, t={t}, node={node})");
        }

        x = y = z = 0f;
        Clip c = Get(clip);
        if (c == null || node < 0 || node >= c.Nodes)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("WhipLashFrames.Sample:233", LogPace.Often,
                    $"WhipLashFrames.Sample: returns false (line 233) - inputs (clip={clip}, t={t}, node={node})");
            }

            return false;
        }

        if (float.IsNaN(t))
        {
            t = 0f;
        }

        float fr = Math.Max(0f, Math.Min(1f, t)) * (c.Frames - 1);
        int a = (int)Math.Floor(fr);
        int b = Math.Min(c.Frames - 1, a + 1);
        float w = fr - a;
        float[] ra = c.Data[a];
        float[] rb = c.Data[b];
        int k = node * 3;
        x = ra[k] + (rb[k] - ra[k]) * w;
        y = ra[k + 1] + (rb[k + 1] - ra[k + 1]) * w;
        z = ra[k + Number2] + (rb[k + Number2] - ra[k + Number2]) * w;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("WhipLashFrames.Sample:258", LogPace.Often,
                $"WhipLashFrames.Sample: returns true (line 258) - inputs (clip={clip}, t={t}, node={node})");
        }

        return true;
    }

    internal sealed class Clip
    {
        /// Frame the lash is fully extended: the crack sound plays there (D-086); -1 = none.
        internal int Crack = -1;

        /// [frame][node * 3 + axis]
        internal float[][] Data;

        internal int Frames;
        internal string Name;
        internal int Nodes;

        /// Crack as normalized clip time (0..1), -1 = none.
        internal float CrackTime => Crack >= 0 && Frames > 1 ? (float)Crack / (Frames - 1) : -1f;
    }
}
