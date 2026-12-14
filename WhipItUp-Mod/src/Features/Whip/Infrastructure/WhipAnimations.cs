// WhipAnimations.cs - The custom whip clips (T-013, D-084)

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The custom whip clips (T-013, D-084). Body: four Humanoid clips from the bundle (WhipAnim_Body.fbx:
///     Body_W1_SideFlick, Body_W2_Backhand, Body_W3_Overhand, Body_G_LashGrab) replace the vanilla clips the whip's
///     attacks play (Attack1_2 / Attack2 / Attack3 of the sword combo 'swing_longsword', throw_spear of attack 2)
///     through an AnimatorOverrideController - ONLY on a character that holds a whip: the whip visual (WhipMotion)
///     attaches it while it exists and puts the original controller back when it goes, on every client, so swords,
///     clubs and spears keep their attacks. Lash: whip_lash_frames.txt (embedded) = the keyed lash, sampled by
///     WhipMotion by the state's time. Tunable Whip CustomAnimations switches both off (applies the next time a whip is
///     equipped).
/// </summary>
internal static class WhipAnimations
{
    private const string LashResource = "whip_lash_frames.txt";

    private static readonly Dictionary<Animator, Holder> Attached = new();

    private static readonly Dictionary<int, float> FloatParams = new();
    private static readonly Dictionary<int, int> IntParams = new();
    private static readonly Dictionary<int, bool> BoolParams = new();

    internal static WhipLashFrames Lash { get; private set; }

    // --- read-only state for the in-game tests (T-023, Testing/InGameTests + WhipAnimChecks) ---
    internal static int BodyClipsLoaded => WhipClipSlots.Clips.Count;
    internal static int BodyClipsExpected => WhipClipSlots.ClipMap.Length;
    internal static int LashClipsExpected => WhipLashState.StateToLash.Count;

    /// Controller swaps this session and how many of them could NOT put every layer back in its state (the lying /
    /// sitting bug).
    internal static int Swaps { get; private set; }

    internal static int SwapsLosingState { get; private set; }
    internal static string LastSwapLoss { get; private set; }

    /// True while this animator plays the whip clips (attached and not waiting for its release).
    internal static bool IsAttached(Animator a)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipAnimations.IsAttached(a={a})");
        }

        Holder h;
        bool isAttached = a != null && Attached.TryGetValue(a, out h) && h.ReleaseFrame < 0;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipAnimations.IsAttached: returns {isAttached} (line 113)");
        }

        return isAttached;
    }

    /// Number of the game's clip slots on this animator's current controller that play one of our Body_* clips (0 =
    /// vanilla controller).
    internal static int ReplacedSlots(Animator a)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Holder.ReplacedSlots(a={a})");
        }

        AnimatorOverrideController aoc = a != null ? a.runtimeAnimatorController as AnimatorOverrideController : null;
        if (aoc == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"WhipAnimations.ReplacedSlots: returns 0 (line 133) - inputs (a={a})");
            }

            return 0;
        }

        var list = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
        aoc.GetOverrides(list);
        int n = 0;
        foreach (KeyValuePair<AnimationClip, AnimationClip> kv in list)
        {
            if (kv.Value != null && kv.Value.name.StartsWith("Body_", StringComparison.Ordinal))
            {
                n++;
            }
        }

        int replacedSlots = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipAnimations.ReplacedSlots: returns {replacedSlots} (line 154)");
        }

        return replacedSlots;
    }

    /// Plugin.Awake. Expected outcome: all 4 body clips and all 4 lash clips are loaded (returns that check).
    internal static bool Load(AssetBundle bundle)
    {
        WhipClipSlots.Clips.Clear();
        if (bundle != null)
        {
            foreach (AnimationClip c in bundle.LoadAllAssets<AnimationClip>())
            {
                if (c != null && c.name.StartsWith("Body_", StringComparison.Ordinal))
                {
                    WhipClipSlots.Clips[c.name] = c;
                }
            }
        }

        foreach (WhipClipSlots.Slot slot in WhipClipSlots.ClipMap)
        {
            AnimationClip c;
            if (WhipClipSlots.Clips.TryGetValue(slot.Ours, out c))
            {
                ModLog.Verbose("WhipAnimations: clip " + slot.Ours + " (replaces " + slot.Key + " s): " +
                               c.length.ToString("0.000", CultureInfo.InvariantCulture) + " s, " + c.frameRate + " fps, humanMotion " + c.humanMotion
                               + ", " + c.events.Length + " event(s) [" + string.Join(", ",
                                   Array.ConvertAll(c.events, e => e.functionName + "@" + e.time.ToString("0.000", CultureInfo.InvariantCulture))) +
                               "]");
            }
            else
            {
                ModLog.Warn("WhipAnimations: clip " + slot.Ours + " is not in the bundle (" +
                            (bundle != null
                                ? "rebuild it in Unity: Valheim > Set up WhipItUp animations, then Build AssetBundles"
                                : "no bundle") + ") - " + slot.Key + " stays vanilla for the whip");
            }
        }

        Lash = WhipLashFrames.Parse(WhipLashState.ReadResource(LashResource), s => ModLog.Verbose(s));
        ModLog.Verbose("WhipAnimations: loaded " + WhipClipSlots.Clips.Count + " body clip(s) of " + WhipClipSlots.ClipMap.Length + ", " +
                       Lash.Count + " lash clip(s) of " + WhipLashState.StateToLash.Count + ", enabled " +
                       ModSettings.WhipCustomAnimations.Value);
        bool load = WhipClipSlots.Clips.Count == WhipClipSlots.ClipMap.Length && Lash.Count == WhipLashState.StateToLash.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipAnimations.Load: returns {load} (line 197)");
        }

        return load;
    }

    /// A whip visual appeared in this character's hand. Expected outcome: true when the whip clips are active on its
    /// animator.
    internal static bool Attach(Animator animator, string who)
    {
        if (animator == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("WhipAnimations: attach for " + who + " - no animator");
            }

            return false;
        }

        if (!ModSettings.WhipCustomAnimations.Value || WhipClipSlots.Clips.Count == 0)
        {
            ModLog.Verbose("WhipAnimations: attach for " + who + " skipped (enabled " +
                           ModSettings.WhipCustomAnimations.Value + ", clips " + WhipClipSlots.Clips.Count + ")");
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipAnimations.Attach:240", LogPace.Often,
                    $"WhipAnimations.Attach: returns false (line 240) - inputs (animator={animator}, who={who})");
            }

            return false;
        }

        Holder h;
        if (Attached.TryGetValue(animator, out h))
        {
            bool wasReleasing = h.ReleaseFrame >= 0;
            h.Count++;
            h.ReleaseFrame = -1;
            ModLog.Verbose("WhipAnimations: " + who +
                           (wasReleasing
                               ? " got a new whip visual before the old one's release ran - controller kept, no swap"
                               : " already uses the whip clips") + " (holders " + h.Count + ")");
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipAnimations.Attach:253", LogPace.Often,
                    $"WhipAnimations.Attach: returns true (line 253) - inputs (animator={animator}, who={who})");
            }

            return true;
        }

        RuntimeAnimatorController original = animator.runtimeAnimatorController;
        if (original == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("WhipAnimations: " + who + " has no controller - not attached");
            }

            return false;
        }

        AnimatorOverrideController aoc = WhipClipSlots.OverrideFor(original);
        if (aoc == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipAnimations.Attach:272", LogPace.Often,
                    $"WhipAnimations.Attach: returns false (line 272) - inputs (animator={animator}, who={who})");
            }

            return false;
        }

        Swap(animator, aoc, who);
        Attached[animator] = new Holder { Original = original, Count = 1 };
        ModLog.Verbose("WhipAnimations: " + who + " now plays the whip clips (controller '" + original.name +
                       "' -> override, " + Attached.Count + " character(s) attached)");
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.Attach:279", LogPace.Often,
                $"WhipAnimations.Attach: returns true (line 279) - inputs (animator={animator}, who={who})");
        }

        return true;
    }

    /// The whip visual of this character went away. The original controller comes back on the NEXT frame (Tick) unless
    /// a new whip visual attaches first: the game rebuilds the visual now and then (fights, re-equips), and a
    /// controller swap restarts the animator (TEST-020: the player lay on the floor / sat). Expected outcome: true when
    /// a release is scheduled (or nothing was attached).
    internal static bool Detach(Animator animator, string who)
    {
        Holder h;
        if (animator == null || !Attached.TryGetValue(animator, out h))
        {
            CleanDead();
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"WhipAnimations.Detach: returns true (line 298) - inputs (animator={animator}, " +
                    $"who={who})");
            }

            return true;
        }

        if (--h.Count > 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("WhipAnimations: " + who + " still holds a whip (holders " + h.Count + ")");
            }

            return false;
        }

        h.Count = 0;
        h.ReleaseFrame = Time.frameCount;
        ModLog.Verbose("WhipAnimations: " + who + " let go of the whip visual (frame " + h.ReleaseFrame +
                       ") - original controller back next frame unless a new whip visual attaches");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"WhipAnimations.Detach: returns true (line 312) - inputs (animator={animator}, who={who})");
        }

        return true;
    }

    /// Every frame (Plugin.Update): puts the original controller back on characters whose whip release is at least one
    /// frame old. Expected outcome: the number of characters restored this frame.
    internal static int Tick()
    {
        if (Attached.Count == 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipAnimations.Tick:327", LogPace.Often,
                    $"WhipAnimations.Tick: returns 0 (line 327): Attached.Count={Attached.Count}");
            }

            return 0;
        }

        List<Animator> done = null;
        foreach (KeyValuePair<Animator, Holder> kv in Attached)
        {
            Holder h = kv.Value;
            if (h.ReleaseFrame < 0 || Time.frameCount <= h.ReleaseFrame)
            {
                continue;
            }

            if (done == null)
            {
                done = new List<Animator>();
            }

            done.Add(kv.Key);
        }

        if (done == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipAnimations.Tick:355", LogPace.Often,
                    $"WhipAnimations.Tick: returns 0 (line 355): done={done}");
            }

            return 0;
        }

        foreach (Animator a in done)
        {
            Holder h = Attached[a];
            Attached.Remove(a);
            if (a == null)
            {
                ModLog.Verbose(
                    $"WhipAnimations: released animator was destroyed - nothing to put back (still " +
                    $"attached: {Attached.Count})");
                continue;
            }

            string who = a.transform.root != null ? a.transform.root.name : a.name;
            if (a.runtimeAnimatorController is AnimatorOverrideController)
            {
                Swap(a, h.Original, who);
            }

            ModLog.Verbose("WhipAnimations: " + who + " back to '" + (h.Original != null ? h.Original.name : "null") +
                           "' (" + Attached.Count + " character(s) still attached)");
        }

        int tick = done.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.Tick:387", LogPace.Often,
                $"WhipAnimations.Tick: returns {tick} (line 387)");
        }

        return tick;
    }

    /// Sets another controller WITHOUT restarting the animator in its default state: the state of every layer (with its
    /// time) and every float / int / bool parameter are carried over. Expected outcome: true when the controller was
    /// set.
    private static bool Swap(Animator a, RuntimeAnimatorController controller, string who)
    {
        if (a == null || controller == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipAnimations.Swap:404", LogPace.Often,
                    $"WhipAnimations.Swap: returns false (line 404) - inputs (a={a}, controller={controller}, " +
                    $"who={who})");
            }

            return false;
        }

        int layers = a.isInitialized ? a.layerCount : 0;
        int[] hashes = new int[layers];
        float[] times = new float[layers];
        for (int l = 0; l < layers; l++)
        {
            AnimatorStateInfo st = a.IsInTransition(l)
                ? a.GetNextAnimatorStateInfo(l)
                : a.GetCurrentAnimatorStateInfo(l);
            hashes[l] = st.fullPathHash;
            times[l] = st.normalizedTime;
        }

        FloatParams.Clear();
        IntParams.Clear();
        BoolParams.Clear();
        if (a.isInitialized)
        {
            foreach (AnimatorControllerParameter p in a.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Float)
                {
                    FloatParams[p.nameHash] = a.GetFloat(p.nameHash);
                }
                else if (p.type == AnimatorControllerParameterType.Int)
                {
                    IntParams[p.nameHash] = a.GetInteger(p.nameHash);
                }
                else if (p.type == AnimatorControllerParameterType.Bool)
                {
                    BoolParams[p.nameHash] = a.GetBool(p.nameHash);
                }
            }
        }

        float speed = a.speed;
        a.runtimeAnimatorController = controller;
        foreach (KeyValuePair<int, float> kv in FloatParams)
        {
            a.SetFloat(kv.Key, kv.Value);
        }

        foreach (KeyValuePair<int, int> kv in IntParams)
        {
            a.SetInteger(kv.Key, kv.Value);
        }

        foreach (KeyValuePair<int, bool> kv in BoolParams)
        {
            a.SetBool(kv.Key, kv.Value);
        }

        int restored = 0;
        for (int l = 0; l < layers && l < a.layerCount; l++)
        {
            if (a.HasState(l, hashes[l]))
            {
                a.Play(hashes[l], l, times[l] - (float)Math.Floor(times[l]));
                restored++;
            }
        }

        a.speed = speed;
        a.Update(0f);
        Swaps++;
        if (restored < layers)
        {
            SwapsLosingState++;
            LastSwapLoss = who + " -> '" + controller.name + "': " + restored + " of " + layers + " layer state(s)";
        }

        ModLog.Verbose("WhipAnimations: " + who + " controller -> '" + controller.name + "', " + restored + " of " +
                       layers + " layer state(s) and "
                       + (FloatParams.Count + IntParams.Count + BoolParams.Count) +
                       " parameter(s) carried over (layer 0 state " + (layers > 0 ? hashes[0].ToString() : "-") + ")");
        bool swapResult = a.runtimeAnimatorController == controller;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.Swap:488", LogPace.Often, $"WhipAnimations.Swap: returns {swapResult} (line 488)");
        }

        return swapResult;
    }

    private static void CleanDead()
    {
        var dead = new List<Animator>();
        foreach (Animator a in Attached.Keys)
        {
            if (a == null)
            {
                dead.Add(a);
            }
        }

        foreach (Animator a in dead)
        {
            Attached.Remove(a);
        }

        if (dead.Count > 0)
        {
            ModLog.Verbose("WhipAnimations: dropped " + dead.Count + " destroyed animator(s)");
        }
    }

    /// Keyed lash clip for the animator's current attack state: the lash clip name and the state's normalized time
    /// (0..1). Prefers the next state during a transition. Expected outcome: false when no whip clip state plays (or
    /// the clips are not attached).
    internal static bool CurrentLash(Animator animator, out string clip, out float t)
    {
        bool attached = animator != null && Attached.ContainsKey(animator);
        bool found = WhipLashState.Find(attached ? animator : null, Lash, out clip, out t);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.CurrentLash", LogPace.Often,
                $"WhipAnimations.CurrentLash: returns {found} (attached {attached}, clip {clip ?? "none"})");
        }

        return found;
    }

    private sealed class Holder
    {
        public int Count;
        public RuntimeAnimatorController Original;
        public int ReleaseFrame = -1;
    }
}
