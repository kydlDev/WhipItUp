// EffectLists.cs - helpers on the game's EffectList (which sound effects an attack plays)

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Sounds;

/// <summary>
///     Reads and rebuilds the game's EffectList of an attack (sound or not, with or without a given prefab). Split out
///     of WeaponSounds (PROJECT_RULES 7).
/// </summary>
internal static class EffectLists
{
    internal static bool IsSound(GameObject p)
    {
        bool isSound = p != null && p.GetComponent<ZSFX>() != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("EffectLists.IsSound:436", LogPace.Often,
                $"EffectLists.IsSound: returns {isSound} (line 436)");
        }

        return isSound;
    }

    internal static bool HasSound(EffectList l)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("EffectLists.HasSound", LogPace.Often, $"EffectLists.HasSound(l={l})");
        }

        return l != null && l.m_effectPrefabs != null && l.m_effectPrefabs.Any(e => e != null && IsSound(e.m_prefab));
    }

    internal static bool Contains(EffectList l, GameObject p)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("EffectLists.Contains", LogPace.Often, $"EffectLists.Contains(l={l}, p={p})");
        }

        return l != null && l.m_effectPrefabs != null && l.m_effectPrefabs.Any(e => e != null && e.m_prefab == p);
    }

    internal static EffectList WithoutSounds(EffectList l)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("EffectLists.WithoutSounds", LogPace.Often, $"EffectLists.WithoutSounds(l={l})");
        }

        List<EffectList.EffectData> kept = l == null || l.m_effectPrefabs == null
            ? new List<EffectList.EffectData>()
            : l.m_effectPrefabs.Where(e => e != null && !IsSound(e.m_prefab)).ToList();
        var withoutSounds = new EffectList { m_effectPrefabs = kept.ToArray() };
        if (RuleLog.IsOn())
        {
            ModLog.Every("EffectLists.WithoutSounds:469", LogPace.Often,
                $"EffectLists.WithoutSounds: returns {withoutSounds} (line 469)");
        }

        return withoutSounds;
    }

    internal static EffectList With(EffectList l, GameObject p)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("EffectLists.With", LogPace.Often, $"EffectLists.With(l={l}, p={p})");
        }

        List<EffectList.EffectData> e = l == null || l.m_effectPrefabs == null
            ? new List<EffectList.EffectData>()
            : l.m_effectPrefabs.Where(x => x != null).ToList();
        e.Add(new EffectList.EffectData { m_prefab = p, m_enabled = true, m_variant = -1 });
        var withResult = new EffectList { m_effectPrefabs = e.ToArray() };
        if (RuleLog.IsOn())
        {
            ModLog.Every("EffectLists.With:491", LogPace.Often, $"EffectLists.With: returns {withResult} (line 491)");
        }

        return withResult;
    }

    internal static void Log(string label, EffectList l)
    {
        string names = l == null || l.m_effectPrefabs == null
            ? "(none)"
            : string.Join(", ",
                l.m_effectPrefabs.Where(e => e != null).Select(e =>
                    (e.m_prefab != null ? e.m_prefab.name : "null") + (IsSound(e.m_prefab) ? "[sound]" : "")));
        ModLog.Verbose("EffectLists: vanilla " + label + " effects: " + names);
    }
}
