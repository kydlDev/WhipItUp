// WhipClipSlots.cs - which vanilla animator clips the whip replaces, and the override controller that does it

using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The slots of the game's body clips that the whip's own clips replace (matched by name and length) and the
///     per-controller override that swaps them. Split out of WhipAnimations (PROJECT_RULES 7).
/// </summary>
internal static class WhipClipSlots
{
    private const float LengthTolerance = 0.02f;

    internal static readonly Slot[] ClipMap =
    {
        new() { Name = "Attack1", Length = 1.1333f, Ours = "Body_W1_SideFlick" },
        new() { Name = "Attack2", Length = 0.8333f, Ours = "Body_W2_Backhand" },
        new() { Name = "Attack3", Length = 0.8333f, Ours = "Body_W3_Overhand" },
        new() { Name = "throw_spear", Length = 1.1333f, Ours = "Body_G_LashGrab" }
    };

    internal static readonly Dictionary<string, AnimationClip> Clips = new();

    private static readonly Dictionary<RuntimeAnimatorController, AnimatorOverrideController> Overrides = new();

    private static Slot SlotFor(AnimationClip c)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Slot.SlotFor", LogPace.Often, $"Slot.SlotFor(c={c})");
        }

        if (c == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipClipSlots.SlotFor:81", LogPace.Often,
                    $"WhipClipSlots.SlotFor: returns null (line 81) - inputs (c={c})");
            }

            return null;
        }

        foreach (Slot s in ClipMap)
        {
            if (c.name == s.Name && Mathf.Abs(c.length - s.Length) <= LengthTolerance)
            {
                Slot slotFor = s;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("WhipClipSlots.SlotFor:94", LogPace.Often,
                        $"WhipClipSlots.SlotFor: returns {slotFor} (line 94)");
                }

                return slotFor;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipClipSlots.SlotFor:104", LogPace.Often,
                $"WhipClipSlots.SlotFor: returns null (line 104) - inputs (c={c})");
        }

        return null;
    }

    internal static AnimatorOverrideController OverrideFor(RuntimeAnimatorController original)
    {
        AnimatorOverrideController aoc;
        bool cached = Overrides.TryGetValue(original, out aoc);
        if (!cached)
        {
            aoc = Build(original);
            Overrides[original] = aoc;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipClipSlots.OverrideFor", LogPace.Often,
                $"WhipClipSlots.OverrideFor: returns {aoc} (cached {cached}) - inputs (original={original})");
        }

        return aoc;
    }

    /// The game's controller with our clips in the slots it has (a slot it lacks is warned about).
    private static AnimatorOverrideController Build(RuntimeAnimatorController original)
    {
        var aoc = new AnimatorOverrideController(original) { name = original.name + "_WhipItUp" };
        var list = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
        aoc.GetOverrides(list);
        int replaced = 0;
        var found = new HashSet<string>();
        var sameName = new List<string>();
        for (int i = 0; i < list.Count; i++)
        {
            AnimationClip key = list[i].Key;
            Slot slot = SlotFor(key);
            AnimationClip clip = null;
            bool ours = slot != null && Clips.TryGetValue(slot.Ours, out clip);
            if (ours)
            {
                list[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, clip);
                found.Add(slot.Key);
                replaced++;
                ModLog.Verbose("WhipClipSlots: slot " + key.name + " (" +
                               key.length.ToString("0.000", CultureInfo.InvariantCulture) + " s) -> " +
                               clip.name);
            }
            else if (slot == null && key != null)
            {
                NoteSameName(key, sameName);
            }
            else
            {
                // a slot of ours whose clip is not in the bundle (warned about below), or no clip at all
            }
        }

        aoc.ApplyOverrides(list);
        if (sameName.Count > 0)
        {
            ModLog.Verbose("WhipClipSlots: kept " + sameName.Count +
                           " other clip(s) with a whip clip's name but another length: " +
                           string.Join(", ", sameName.ToArray()));
        }

        foreach (Slot slot in ClipMap)
        {
            if (!found.Contains(slot.Key))
            {
                ModLog.Warn("WhipClipSlots: the game's controller '" + original.name + "' has no clip '" + slot.Name +
                            "' of " + slot.Length.ToString("0.000", CultureInfo.InvariantCulture) +
                            " s - its whip clip is not used (game update?)");
            }
        }

        ModLog.Verbose("WhipClipSlots: override of '" + original.name + "' made: " + replaced +
                       " clip slot(s) replaced of " + list.Count);
        return aoc;
    }

    /// A clip with a whip clip's name but another length stays as it is; it is listed in the log.
    private static void NoteSameName(AnimationClip key, List<string> sameName)
    {
        foreach (Slot s in ClipMap)
        {
            if (key.name == s.Name)
            {
                sameName.Add(key.name + " " + key.length.ToString("0.000", CultureInfo.InvariantCulture) + " s");
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipClipSlots.NoteSameName", LogPace.Often,
                $"WhipClipSlots.NoteSameName(): {key.name}, {sameName.Count} listed");
        }
    }

    /// vanilla clip (runtime name + length in s) -> our clip name. The game has several clips with the same name
    /// ("Attack1" x3, "Attack2" x3: the rip calls them Attack1_2, Attack2_0, ...), so the length picks the one the
    /// state plays (TEST-021: matching the rip name "Attack1_2" found nothing and hit 1 stayed vanilla).
    internal sealed class Slot
    {
        internal float Length;
        internal string Name;
        internal string Ours;
        internal string Key => Name + " " + Length.ToString("0.000", CultureInfo.InvariantCulture);
    }
}
