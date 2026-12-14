// WeaponSounds.Prefabs.cs - creating the sound prefabs and finding the template

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Sounds;

internal static partial class WeaponSounds
{
    private static GameObject Create(string name, GameObject template, bool critical)
    {
        GameObject prefab = KyPrefabs.Clone(name, template);
        if (prefab == null)
        {
            ModLog.Warn("WeaponSounds: could not clone '" + template.name + "' as " + name);
        }
        else
        {
            Configure(prefab, name, critical);
            KyPrefabs.Add(prefab);
            ModLog.Verbose(
                "WeaponSounds: prefab " + name + " made from '" + template.name + "' (critical " + critical + ")");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.Create", LogPace.Often, $"WeaponSounds.Create: returns {prefab} ({name})");
        }

        return prefab;
    }

    /// Own sound hash; a critical sound (a slap) is never refused, delayed, faded, 3D or looped.
    private static void Configure(GameObject prefab, string name, bool critical)
    {
        foreach (ZSFX sfx in prefab.GetComponentsInChildren<ZSFX>(true))
        {
            sfx.m_hash = name.GetStableHashCode(); // own hash: the clone inherited the template's
            if (critical)
            {
                sfx.m_maxConcurrentSources = 0; // never refused (duplicates: SlapOncePerSwingPatch)
                sfx.m_minDelay = 0f;
                sfx.m_maxDelay = 0f;
                sfx.m_fadeInDuration = 0f;
                sfx.m_fadeOutOnAwake = false;
            }
        }

        foreach (AudioSource src in prefab.GetComponentsInChildren<AudioSource>(true))
        {
            if (critical)
            {
                src.priority = 0; // dropped last when Unity runs out of voices
                src.spatialBlend =
                    0f; // camera sits metres behind the player: a 3D slap at the hit point is quieted by that distance
                src.loop = false;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.Configure", LogPace.Often,
                $"WeaponSounds.Configure(): {name}, critical {critical}");
        }
    }

    /// The sound prefabs in the weapon's four effect lists.
    private static List<GameObject> SoundsOf(ItemDrop.ItemData.SharedData shared)
    {
        var found = new List<GameObject>();
        foreach (EffectList list in new[]
                     { shared.m_triggerEffect, shared.m_startEffect, shared.m_hitEffect, shared.m_hitTerrainEffect })
        {
            if (list != null && list.m_effectPrefabs != null)
            {
                found.AddRange(
                    list.m_effectPrefabs.Where(e => e != null && EffectLists.IsSound(e.m_prefab))
                        .Select(e => e.m_prefab));
            }
        }

        ModLog.Verbose($"WeaponSounds.SoundsOf: {found.Count} sound prefab(s)");
        return found;
    }

    private static GameObject FindTemplate(ItemDrop.ItemData.SharedData shared)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.FindTemplate", LogPace.Often, $"WeaponSounds.FindTemplate(shared={shared})");
        }

        List<GameObject> found = SoundsOf(shared);

        GameObject best = found.FirstOrDefault(p => p.name.StartsWith("sfx_", StringComparison.OrdinalIgnoreCase));
        if (best != null)
        {
            GameObject findTemplate = best;
            if (RuleLog.IsOn())
            {
                ModLog.Every("WeaponSounds.FindTemplate:402", LogPace.Often,
                    $"WeaponSounds.FindTemplate: returns {findTemplate} (line 402)");
            }

            return findTemplate;
        }

        foreach (string n in new[] { "sfx_club_hit", "sfx_sword_hit", "sfx_club_swing" })
        {
            GameObject p = KyPrefabs.Get(n);
            if (EffectLists.IsSound(p))
            {
                GameObject findTemplateResult = p;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("WeaponSounds.FindTemplate:417", LogPace.Often,
                        $"WeaponSounds.FindTemplate: returns {findTemplateResult} (line 417)");
                }

                return findTemplateResult;
            }
        }

        GameObject firstOrDefault = found.FirstOrDefault();
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.FindTemplate:429", LogPace.Often,
                $"WeaponSounds.FindTemplate: returns {firstOrDefault} (line 429)");
        }

        return firstOrDefault;
    }
}
