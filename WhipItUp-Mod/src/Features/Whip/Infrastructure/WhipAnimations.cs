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
        LoadBodyClips(bundle);
        foreach (WhipClipSlots.Slot slot in WhipClipSlots.ClipMap)
        {
            LogSlot(slot, bundle != null);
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

    /// The Body_* clips of the bundle, by name (none without a bundle).
    private static void LoadBodyClips(AssetBundle bundle)
    {
        int found = 0;
        foreach (AnimationClip c in bundle != null ? bundle.LoadAllAssets<AnimationClip>() : new AnimationClip[0])
        {
            if (c != null && c.name.StartsWith("Body_", StringComparison.Ordinal))
            {
                WhipClipSlots.Clips[c.name] = c;
                found++;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipAnimations.LoadBodyClips: {found} Body_* clip(s) (bundle {bundle != null})");
        }
    }

    /// One log line per clip slot: the clip's numbers, or a warning that the bundle lacks it.
    private static void LogSlot(WhipClipSlots.Slot slot, bool hasBundle)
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
                        (hasBundle
                            ? "rebuild it in Unity: Valheim > Set up WhipItUp animations, then Build AssetBundles"
                            : "no bundle") + ") - " + slot.Key + " stays vanilla for the whip");
        }
    }

    /// A whip visual appeared in this character's hand. Expected outcome: true when the whip clips are active on its
    /// animator.
    internal static bool Attach(Animator animator, string who)
    {
        bool attached;
        Holder h;
        if (animator == null)
        {
            ModLog.Verbose("WhipAnimations: attach for " + who + " - no animator");
            attached = false;
        }
        else if (!ModSettings.WhipCustomAnimations.Value || WhipClipSlots.Clips.Count == 0)
        {
            ModLog.Verbose("WhipAnimations: attach for " + who + " skipped (enabled " +
                           ModSettings.WhipCustomAnimations.Value + ", clips " + WhipClipSlots.Clips.Count + ")");
            attached = false;
        }
        else if (Attached.TryGetValue(animator, out h))
        {
            bool wasReleasing = h.ReleaseFrame >= 0;
            h.Count++;
            h.ReleaseFrame = -1;
            ModLog.Verbose("WhipAnimations: " + who +
                           (wasReleasing
                               ? " got a new whip visual before the old one's release ran - controller kept, no swap"
                               : " already uses the whip clips") + " (holders " + h.Count + ")");
            attached = true;
        }
        else
        {
            attached = AttachNew(animator, who);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.Attach", LogPace.Often,
                $"WhipAnimations.Attach: returns {attached} - inputs (animator={animator}, who={who})");
        }

        return attached;
    }

    /// First whip visual on this animator: the override controller replaces the original (state kept).
    private static bool AttachNew(Animator animator, string who)
    {
        RuntimeAnimatorController original = animator.runtimeAnimatorController;
        AnimatorOverrideController aoc = original != null ? WhipClipSlots.OverrideFor(original) : null;
        if (original == null)
        {
            ModLog.Verbose("WhipAnimations: " + who + " has no controller - not attached");
        }

        bool attached = aoc != null;
        if (attached)
        {
            Swap(animator, aoc, who);
            Attached[animator] = new Holder { Original = original, Count = 1 };
            ModLog.Verbose("WhipAnimations: " + who + " now plays the whip clips (controller '" + original.name +
                           "' -> override, " + Attached.Count + " character(s) attached)");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.AttachNew", LogPace.Often,
                $"WhipAnimations.AttachNew: returns {attached} - inputs (animator={animator}, who={who})");
        }

        return attached;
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
        List<Animator> done = ReleasedAnimators();
        foreach (Animator a in done)
        {
            Restore(a);
        }

        int tick = done.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.Tick", LogPace.Often,
                $"WhipAnimations.Tick: returns {tick} (attached {Attached.Count})");
        }

        return tick;
    }

    /// The animators whose whip was released at least one frame ago.
    private static List<Animator> ReleasedAnimators()
    {
        var done = new List<Animator>();
        foreach (KeyValuePair<Animator, Holder> kv in Attached)
        {
            if (kv.Value.ReleaseFrame >= 0 && Time.frameCount > kv.Value.ReleaseFrame)
            {
                done.Add(kv.Key);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.ReleasedAnimators", LogPace.Often,
                $"WhipAnimations.ReleasedAnimators: returns {done.Count} of {Attached.Count} attached");
        }

        return done;
    }

    /// The original controller goes back on a released animator (nothing to do when it was destroyed).
    private static void Restore(Animator a)
    {
        Holder h = Attached[a];
        Attached.Remove(a);
        if (a == null)
        {
            ModLog.Verbose(
                $"WhipAnimations: released animator was destroyed - nothing to put back (still " +
                $"attached: {Attached.Count})");
        }
        else
        {
            string who = a.transform.root != null ? a.transform.root.name : a.name;
            if (a.runtimeAnimatorController is AnimatorOverrideController)
            {
                Swap(a, h.Original, who);
            }

            ModLog.Verbose("WhipAnimations: " + who + " back to '" + (h.Original != null ? h.Original.name : "null") +
                           "' (" + Attached.Count + " character(s) still attached)");
        }
    }

    /// Sets another controller WITHOUT restarting the animator in its default state: the state of every layer (with its
    /// time) and every float / int / bool parameter are carried over. Expected outcome: true when the controller was
    /// set.
    private static bool Swap(Animator a, RuntimeAnimatorController controller, string who)
    {
        bool swapResult = false;
        if (a != null && controller != null)
        {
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

            CollectParameters(a);
            float speed = a.speed;
            a.runtimeAnimatorController = controller;
            PutParametersBack(a);
            int restored = PlayLayersAgain(a, layers, hashes, times);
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
            swapResult = a.runtimeAnimatorController == controller;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.Swap", LogPace.Often,
                $"WhipAnimations.Swap: returns {swapResult} - inputs (a={a}, controller={controller}, who={who})");
        }

        return swapResult;
    }

    /// Remembers every float / int / bool parameter of the animator.
    private static void CollectParameters(Animator a)
    {
        FloatParams.Clear();
        IntParams.Clear();
        BoolParams.Clear();
        foreach (AnimatorControllerParameter p in a.isInitialized ? a.parameters : new AnimatorControllerParameter[0])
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
            else
            {
                // triggers are one-shot: nothing to carry over
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.CollectParameters", LogPace.Often,
                $"WhipAnimations.CollectParameters: {FloatParams.Count} float, {IntParams.Count} int, {BoolParams.Count} bool");
        }
    }

    /// Sets the remembered parameters on the animator again (after the controller changed).
    private static void PutParametersBack(Animator a)
    {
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

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.PutParametersBack", LogPace.Often,
                $"WhipAnimations.PutParametersBack: {FloatParams.Count + IntParams.Count + BoolParams.Count} parameter(s)");
        }
    }

    /// Plays every layer in the state it was in before the swap. Expected outcome: how many layers were restored.
    private static int PlayLayersAgain(Animator a, int layers, int[] hashes, float[] times)
    {
        int restored = 0;
        for (int l = 0; l < layers && l < a.layerCount; l++)
        {
            if (a.HasState(l, hashes[l]))
            {
                a.Play(hashes[l], l, times[l] - (float)Math.Floor(times[l]));
                restored++;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.PlayLayersAgain", LogPace.Often,
                $"WhipAnimations.PlayLayersAgain: returns {restored} of {layers} layer(s)");
        }

        return restored;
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
        internal int Count;
        internal RuntimeAnimatorController Original;
        internal int ReleaseFrame = -1;
    }
}
