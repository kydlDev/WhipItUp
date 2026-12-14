// WeaponSounds.cs - The mod's weapon sounds (user 2026-10-21)

using System.Diagnostics.CodeAnalysis;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using Object = UnityEngine.Object;

namespace WhipItUp.Sounds;

/// <summary>
///     The mod's weapon sounds (user 2026-10-21): swing = the RidingCrop whoosh (bundle asset sfx_whoosh), hit = the
///     user's slap (sfx_slap). A sound is a cloned vanilla sound prefab (keeps the game's mixer, 3D settings and
///     networking) with our clip; it is registered with KydlCore so other players hear it too. Lessons kept from the
///     crop: own sound hash per prefab (AudioMan limits same-hash sounds), the slap is never refused, starts at once
///     and is not positional; duplicate slaps of one swing are dropped (SlapOncePerSwingPatch).
/// </summary>
internal enum HitSound
{
    Slap,
    FloggerSlap,
    WhipSlap
}

[SuppressMessage("Major Code Smell", "S4055:String literals should not be duplicated or localized",
    Justification = "Log lines are developer text; player-facing text goes through KydlCore Loc (gate G22 checks it)")]
internal static class WeaponSounds
{
    internal const string WhooshAsset = "sfx_whoosh";
    internal const string SlapAsset = "sfx_slap";

    /// The flogger's hit (user 2026-10-21): played exactly as the file is ("don't cut or anything, just sync it"): the
    /// sample data is not changed; playback starts at the impact (SoundStartOffset) so the hit lands on time.
    internal const string FloggerSlapAsset = "sfx_flogger_slap";

    /// The whip's hit (user 2026-10-21): handled like the flogger slap (file as it is, playback synced to the impact).
    internal const string WhipSlapAsset = "sfx_whip_slap";

    private static AudioClip _whooshClip;
    private static AudioClip _slapClip;
    private static AudioClip _floggerClip;
    private static AudioClip _whipClip;
    private static bool _prepared;

    private static AudioClip _whooshMade;
    private static AudioClip _slapMade; // the processed copies in use (destroyed when replaced)
    internal static GameObject WhooshPrefab { get; private set; }
    internal static GameObject SlapPrefab { get; private set; }
    internal static GameObject FloggerSlapPrefab { get; private set; }
    internal static GameObject WhipSlapPrefab { get; private set; }

    internal static bool IsHitPrefab(GameObject p)
    {
        bool isHitPrefab = p != null && (p == SlapPrefab || p == FloggerSlapPrefab || p == WhipSlapPrefab);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.IsHitPrefab:49", LogPace.Often,
                $"WeaponSounds.IsHitPrefab: returns {isHitPrefab} (line 49)");
        }

        return isHitPrefab;
    }

    /// Expected outcome: both clips found in the bundle (returns that check).
    internal static bool Load(AssetBundle bundle)
    {
        if (bundle == null)
        {
            ModLog.Warn(
                $"WeaponSounds: no bundle - weapons keep the vanilla sounds (whoosh {_whooshClip != null}, " +
                $"slap {_slapClip != null})");
            bool load = _whooshClip != null && _slapClip != null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"WeaponSounds.Load: returns {load} (line 60)");
            }

            return load;
        }

        _whooshClip = bundle.LoadAsset<AudioClip>(WhooshAsset);
        _slapClip = bundle.LoadAsset<AudioClip>(SlapAsset);
        _floggerClip = bundle.LoadAsset<AudioClip>(FloggerSlapAsset);
        _whipClip = bundle.LoadAsset<AudioClip>(WhipSlapAsset);
        if (_whipClip == null)
        {
            ModLog.Warn("WeaponSounds: '" + WhipSlapAsset + "' is not in the bundle - the whip uses the paddle slap");
        }

        if (_floggerClip == null)
        {
            ModLog.Warn("WeaponSounds: '" + FloggerSlapAsset +
                        "' is not in the bundle - the flogger uses the paddle slap");
        }

        if (_whooshClip == null)
        {
            ModLog.Warn("WeaponSounds: '" + WhooshAsset + "' is not in the bundle - the swing keeps the vanilla sound");
        }

        if (_slapClip == null)
        {
            ModLog.Warn("WeaponSounds: '" + SlapAsset + "' is not in the bundle - the hit keeps the vanilla sound");
        }

        ModLog.Verbose("WeaponSounds: clips loaded - whoosh " + Describe(_whooshClip) + ", slap " +
                       Describe(_slapClip) + ", flogger slap " + Describe(_floggerClip));
        bool loadResult = _whooshClip != null && _slapClip != null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WeaponSounds.Load: returns {loadResult} (line 90)");
        }

        return loadResult;
    }

    private static string Describe(AudioClip c)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WeaponSounds.Describe(c={c})");
        }

        return c == null
            ? "none"
            : "'" + c.name + "' " + c.length.ToString("0.00", CultureInfo.InvariantCulture) + " s, " + c.frequency + " Hz, " + c.channels + " ch, " +
              c.loadType;
    }

    /// Swaps the weapon's swing and hit sounds. Call after the vanilla prefabs exist. Expected outcome: our prefabs are
    /// in the lists.
    internal static bool Apply(ItemDrop.ItemData.SharedData shared, string itemName, HitSound hit)
    {
        Prepare(shared);
        GameObject hitPrefab = HitPrefabFor(hit);
        SwapWhoosh(shared);
        if (hitPrefab != null)
        {
            shared.m_hitEffect = EffectLists.With(EffectLists.WithoutSounds(shared.m_hitEffect), hitPrefab);
            shared.m_hitTerrainEffect = EffectLists.With(EffectLists.WithoutSounds(shared.m_hitTerrainEffect), hitPrefab);
        }

        bool ok = SoundsInPlace(shared, hitPrefab);
        ModLog.Verbose("WeaponSounds: " + itemName + " sounds set (whoosh " + (WhooshPrefab != null) + ", hit " +
                       (hitPrefab != null ? hitPrefab.name : "vanilla") + ", ok " + ok + ")");
        bool applyResult = ok;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.Apply:136", LogPace.Often, $"WeaponSounds.Apply: returns {applyResult} (line 136)");
        }

        return applyResult;
    }

    /// The hit sound prefab of a hit sound kind (the plain slap when the special one is missing).
    private static GameObject HitPrefabFor(HitSound hit)
    {
        GameObject whipOrSlap = hit == HitSound.WhipSlap && WhipSlapPrefab != null ? WhipSlapPrefab : SlapPrefab;
        GameObject prefab = hit == HitSound.FloggerSlap && FloggerSlapPrefab != null ? FloggerSlapPrefab : whipOrSlap;
        ModLog.Verbose($"WeaponSounds.HitPrefabFor: {hit} -> {(prefab != null ? prefab.name : "vanilla")}");
        return prefab;
    }

    /// Whether our whoosh and hit prefabs are in the weapon's effect lists (a prefab that does not exist is fine).
    private static bool SoundsInPlace(ItemDrop.ItemData.SharedData shared, GameObject hitPrefab)
    {
        bool whooshOk = WhooshPrefab == null || EffectLists.Contains(shared.m_startEffect, WhooshPrefab) ||
                        EffectLists.Contains(shared.m_triggerEffect, WhooshPrefab);
        bool hitOk = hitPrefab == null || EffectLists.Contains(shared.m_hitEffect, hitPrefab);
        ModLog.Verbose($"WeaponSounds.SoundsInPlace: whoosh {whooshOk}, hit {hitOk}");
        return whooshOk && hitOk;
    }

    /// The swing sound: the weapon's own sounds go, our whoosh comes in (the start effect when it had a sound, else the
    /// trigger effect).
    private static void SwapWhoosh(ItemDrop.ItemData.SharedData shared)
    {
        bool startHad = EffectLists.HasSound(shared.m_startEffect);
        bool triggerHad = EffectLists.HasSound(shared.m_triggerEffect);
        if (WhooshPrefab != null)
        {
            shared.m_startEffect = EffectLists.WithoutSounds(shared.m_startEffect);
            shared.m_triggerEffect = EffectLists.WithoutSounds(shared.m_triggerEffect);
            shared.m_startEffect = startHad ? EffectLists.With(shared.m_startEffect, WhooshPrefab) : shared.m_startEffect;
            shared.m_triggerEffect = triggerHad || !startHad
                ? EffectLists.With(shared.m_triggerEffect, WhooshPrefab)
                : shared.m_triggerEffect;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.SwapWhoosh", LogPace.Often,
                $"WeaponSounds.SwapWhoosh(): whoosh {WhooshPrefab != null}, start had a sound {startHad}, trigger had one {triggerHad}");
        }
    }

    private static void Prepare(ItemDrop.ItemData.SharedData shared)
    {
        bool first = !_prepared;
        _prepared = true;
        GameObject template = first ? FindTemplate(shared) : null;
        if (first)
        {
            EffectLists.Log("start", shared.m_startEffect);
            EffectLists.Log("trigger", shared.m_triggerEffect);
            EffectLists.Log("hit", shared.m_hitEffect);
            EffectLists.Log("hitTerrain", shared.m_hitTerrainEffect);
        }

        if (first && template == null)
        {
            ModLog.Warn(
                $"WeaponSounds: no vanilla sound prefab to copy - weapons keep the vanilla sounds " +
                $"(shared {shared.m_name})");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.Prepare", LogPace.Often,
                $"WeaponSounds.Prepare(): first {first}, template {template} - inputs (shared={shared})");
        }

        if (template != null)
        {
            ModLog.Verbose("WeaponSounds: template sound prefab '" + template.name + "'");
            CreatePrefabs(template);
            Rebuild();
            HookSettings();
        }
    }

    /// One sound prefab for each clip the bundle has (the flogger and whip slaps start a bit into their clip).
    private static void CreatePrefabs(GameObject template)
    {
        WhooshPrefab = _whooshClip != null ? Create("sfx_whipitup_whoosh", template, false) : WhooshPrefab;
        SlapPrefab = _slapClip != null ? Create("sfx_whipitup_slap", template, true) : SlapPrefab;
        FloggerSlapPrefab = _floggerClip != null ? CreateOffset("sfx_whipitup_flogger_slap", template) : FloggerSlapPrefab;
        WhipSlapPrefab = _whipClip != null ? CreateOffset("sfx_whipitup_whip_slap", template) : WhipSlapPrefab;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.CreatePrefabs", LogPace.Often,
                $"WeaponSounds.CreatePrefabs: whoosh {WhooshPrefab != null}, slap {SlapPrefab != null}, flogger {FloggerSlapPrefab != null}, whip {WhipSlapPrefab != null}");
        }
    }

    /// A slap prefab that starts at the impact inside its clip (SoundStartOffset).
    private static GameObject CreateOffset(string prefabName, GameObject template)
    {
        GameObject prefab = Create(prefabName, template, true);
        if (prefab != null)
        {
            prefab.AddComponent<SoundStartOffset>();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.CreateOffset", LogPace.Often, $"WeaponSounds.CreateOffset: returns {prefab} ({prefabName})");
        }

        return prefab;
    }

    /// Live: volume / gain / trim changes in KydlTools apply to the next sound played (no restart).
    private static void HookSettings()
    {
        foreach (Tunable<float> t in new[]
                 {
                     ModSettings.WhooshVolume, ModSettings.SlapVolume, ModSettings.WhooshGain, ModSettings.SlapGain,
                     ModSettings.FloggerSlapVolume, ModSettings.WhipSlapVolume
                 })
        {
            t.SettingChanged += (o, e) => Rebuild();
        }

        ModSettings.SlapTrim.SettingChanged += (o, e) => Rebuild();
        ModSettings.FloggerSlapSync.SettingChanged += (o, e) => Rebuild();
        ModSettings.WhipSlapSync.SettingChanged += (o, e) => Rebuild();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WeaponSounds.HookSettings(): {WhooshPrefab != null} whoosh prefab, volume, gain, trim and sync changes rebuild the sounds");
        }
    }

    /// (Re)makes the processed clips from the original bundle clips with the current Tunables and puts them + the
    /// volumes on the sound prefabs. Expected outcome: every existing sound prefab plays the new clip (returns that
    /// check).
    internal static bool Rebuild()
    {
        bool ok = true;
        if (WhooshPrefab != null)
        {
            AudioClip clip = ClipTools.Boost(_whooshClip, ModSettings.WhooshGain.Value, "whoosh");
            ok &= SetClip(WhooshPrefab, clip, ModSettings.WhooshVolume.Value);
            Replace(ref _whooshMade, clip, _whooshClip);
        }

        if (SlapPrefab != null)
        {
            AudioClip trimmed = ModSettings.SlapTrim.Value ? ClipTools.TrimLeadIn(_slapClip, "slap") : _slapClip;
            AudioClip clip = ClipTools.Boost(trimmed, ModSettings.SlapGain.Value, "slap");
            if (trimmed != _slapClip && clip != trimmed)
            {
                Object.Destroy(trimmed); // intermediate copy no longer needed
            }

            ok &= SetClip(SlapPrefab, clip, ModSettings.SlapVolume.Value);
            Replace(ref _slapMade, clip, _slapClip);
        }

        if (FloggerSlapPrefab != null)
        {
            // the file as it is (no trim, no gain); only the playback start moves to the impact
            ok &= SetClip(FloggerSlapPrefab, _floggerClip, ModSettings.FloggerSlapVolume.Value);
            float start = ModSettings.FloggerSlapSync.Value ? ClipTools.OnsetSeconds(_floggerClip, "flogger slap") : 0f;
            foreach (SoundStartOffset o in FloggerSlapPrefab.GetComponentsInChildren<SoundStartOffset>(true))
            {
                o.StartSeconds = start;
            }

            ModLog.Verbose("WeaponSounds: flogger slap plays from " + start.ToString("0.000", CultureInfo.InvariantCulture) + " s (sync " +
                           ModSettings.FloggerSlapSync.Value + ")");
        }

        ok &= AsIs(WhipSlapPrefab, _whipClip, ModSettings.WhipSlapVolume.Value, ModSettings.WhipSlapSync.Value,
            "whip slap");
        ModLog.Verbose("WeaponSounds: clips (re)built - whoosh gain " + ModSettings.WhooshGain.Value + " vol " +
                       ModSettings.WhooshVolume.Value
                       + ", slap trim " + ModSettings.SlapTrim.Value + " gain " + ModSettings.SlapGain.Value + " vol " +
                       ModSettings.SlapVolume.Value + ", ok " + ok);
        bool rebuild = ok;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.Rebuild:264", LogPace.Often,
                $"WeaponSounds.Rebuild: returns {rebuild} (line 264)");
        }

        return rebuild;
    }

    /// A hit sound played as the file is; sync = playback starts at the impact. Expected outcome: clip + start set (or
    /// no prefab).
    private static bool AsIs(GameObject prefab, AudioClip clip, float volume, bool sync, string label)
    {
        if (prefab == null)
        {
            bool asIs = clip == null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("WeaponSounds.AsIs:280", LogPace.Often, $"WeaponSounds.AsIs: returns {asIs} (line 280)");
            }

            return asIs;
        }

        bool ok = SetClip(prefab, clip, volume);
        float start = sync ? ClipTools.OnsetSeconds(clip, label) : 0f;
        foreach (SoundStartOffset o in prefab.GetComponentsInChildren<SoundStartOffset>(true))
        {
            o.StartSeconds = start;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("WeaponSounds: " + label + " plays from " + start.ToString("0.000", CultureInfo.InvariantCulture) + " s (sync " + sync + ")");
        }

        return ok;
    }

    private static void Replace(ref AudioClip made, AudioClip next, AudioClip original)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.Replace", LogPace.Often,
                $"WeaponSounds.Replace(made={made}, next={next}, original={original})");
        }

        if (made != null && made != next && made != original)
        {
            Object.Destroy(made);
        }

        made = next != original ? next : null;
    }

    private static bool SetClip(GameObject prefab, AudioClip clip, float volume)
    {
        int n = 0;
        foreach (ZSFX sfx in prefab.GetComponentsInChildren<ZSFX>(true))
        {
            sfx.m_audioClips = new[] { clip };
            sfx.m_minVol = volume;
            sfx.m_maxVol = volume;
            n++;
        }

        foreach (AudioSource src in prefab.GetComponentsInChildren<AudioSource>(true))
        {
            src.clip = clip;
        }

        ModLog.Verbose("WeaponSounds: " + prefab.name + " <- '" + (clip != null ? clip.name : "none") + "' volume " +
                       volume.ToString("0.##", CultureInfo.InvariantCulture) + " (" + n + " ZSFX)");
        bool setClip = n > 0 && clip != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSounds.SetClip:328", LogPace.Often, $"WeaponSounds.SetClip: returns {setClip} (line 328)");
        }

        return setClip;
    }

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
            ModLog.Every("WeaponSounds.Configure", LogPace.Often, $"WeaponSounds.Configure(): {name}, critical {critical}");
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
                    list.m_effectPrefabs.Where(e => e != null && EffectLists.IsSound(e.m_prefab)).Select(e => e.m_prefab));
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
