// WhipLashState.cs - which keyed lash clip the animator plays now, and the embedded lash data
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System;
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
        var asm = Assembly.GetExecutingAssembly();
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
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipLashState.Find", LogPace.Often, $"WhipLashState.Find(animator={animator})");
        }

        clip = null;
        t = 0f;
        if (animator == null || lash == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipLashState.CurrentLash:619", LogPace.Often,
                    $"WhipLashState.CurrentLash: returns false (line 619) - inputs (animator={animator})");
            }

            return false;
        }

        for (int l = 0; l < animator.layerCount; l++)
        {
            if (animator.IsInTransition(l))
            {
                AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(l);
                if (StateToLash.TryGetValue(next.shortNameHash, out clip) && lash.Get(clip) != null)
                {
                    t = next.normalizedTime;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("WhipLashState.CurrentLash:637", LogPace.Often,
                            $"WhipLashState.CurrentLash: returns true (line 637) - inputs " +
                            $"(animator={animator})");
                    }

                    return true;
                }
            }

            AnimatorStateInfo cur = animator.GetCurrentAnimatorStateInfo(l);
            if (StateToLash.TryGetValue(cur.shortNameHash, out clip) && lash.Get(clip) != null)
            {
                t = cur.normalizedTime;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("WhipLashState.CurrentLash:653", LogPace.Often,
                        $"WhipLashState.CurrentLash: returns true (line 653) - inputs (animator={animator})");
                }

                return true;
            }
        }

        clip = null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipLashState.CurrentLash:666", LogPace.Often,
                $"WhipLashState.CurrentLash: returns false (line 666) - inputs (animator={animator})");
        }

        return false;
    }
}
