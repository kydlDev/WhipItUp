// WhipLashState.cs - which keyed lash clip the animator plays now, and the embedded lash data

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The lash clips by animator state (state short name hash -> clip name in whip_lash_frames.txt) and the lookup of
///     the one that plays now. Split out of WhipAnimations (PROJECT_RULES 7).
/// </summary>
internal static class WhipLashState
{
    /// animator state (short name hash) -> lash clip name in whip_lash_frames.txt
    internal static readonly Dictionary<int, string> StateToLash = new()
    {
        { Animator.StringToHash("swing_sword 0"), "W1_SideFlick" },
        { Animator.StringToHash("swing_sword 1"), "W2_Backhand" },
        { Animator.StringToHash("swing_sword 2"), "W3_Overhand" },
        { Animator.StringToHash("spear_throw"), "G_LashGrab" }
    };

    internal static string ReadResource(string name)
    {
        Assembly asm = typeof(WhipLashState).Assembly;
        foreach (string res in asm.GetManifestResourceNames())
        {
            if (res != name && !res.EndsWith("." + name, StringComparison.Ordinal))
            {
                continue;
            }

            using (Stream s = asm.GetManifestResourceStream(res))
            {
                using (var r = new StreamReader(s))
                {
                    string text = r.ReadToEnd();
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose("WhipLashState: resource " + res + " read, " + text.Length + " chars");
                    }

                    return text;
                }
            }
        }

        ModLog.Warn("WhipLashState: embedded resource " + name +
                    " not found - the lash uses the physics swing (no keyed lash)");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipLashState.ReadResource: returns null (line 223) - inputs (name={name})");
        }

        return null;
    }

    /// Keyed lash clip for the animator's current attack state: the lash clip name and the state's normalized time
    /// (0..1). Prefers the next state during a transition. Expected outcome: false when no whip clip state plays (or
    /// the clips are not attached).
    internal static bool Find(Animator animator, WhipLashFrames lash, out string clip, out float t)
    {
        clip = null;
        t = 0f;
        bool found = false;
        for (int l = 0; animator != null && lash != null && l < animator.layerCount && !found; l++)
        {
            found = TryLayer(animator, l, lash, out clip, out t);
        }

        clip = found ? clip : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipLashState.Find", LogPace.Often,
                $"WhipLashState.Find: returns {found} (clip {clip}, t {t}) - inputs (animator={animator})");
        }

        return found;
    }

    /// The keyed lash of one layer: the next state while blending into it, else the current one.
    private static bool TryLayer(Animator animator, int layer, WhipLashFrames lash, out string clip, out float t)
    {
        clip = null;
        t = 0f;
        bool found = false;
        if (animator.IsInTransition(layer))
        {
            AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(layer);
            found = StateToLash.TryGetValue(next.shortNameHash, out clip) && lash.Get(clip) != null;
            t = found ? next.normalizedTime : t;
        }

        if (!found)
        {
            AnimatorStateInfo cur = animator.GetCurrentAnimatorStateInfo(layer);
            found = StateToLash.TryGetValue(cur.shortNameHash, out clip) && lash.Get(clip) != null;
            t = found ? cur.normalizedTime : t;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipLashState.TryLayer", LogPace.Often,
                $"WhipLashState.TryLayer: returns {found} (layer {layer}, clip {clip}, t {t})");
        }

        return found;
    }
}
