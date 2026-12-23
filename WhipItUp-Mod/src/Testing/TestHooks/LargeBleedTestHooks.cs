// LargeBleedTestHooks.cs - TEST ONLY: many creatures bleed to death at once, what does a frame cost?

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Testing;

/// <summary>
///     TEST ONLY (user 2026-12-23: "Do 30 with bleeds on them and let them die, see exactly what frame costs does
///     whipitup has"). Hits every creature around the player with a real hit of the weapon and lets the bleeding kill
///     them. Without bleeding (the comparison) the same hits come without the effect and plain damage kills them.
/// </summary>
internal static class LargeBleedTestHooks
{
    private const float SearchMetres = 60f;
    private const float PhaseSeconds = 5f;
    private const float TicksToLive = 3.5f; // the fourth tick kills
    private const float BleedSeconds = 3.8f; // up to just before the fourth tick
    private const float DeathSeconds = 3f;
    private const float MillisecondsPerSecond = 1000f;
    private const double LogSeconds = 2d;

    private const int PhaseBefore = 0;
    private const int PhaseBleeding = 1;
    private const int PhaseDying = 2;
    private const int PhaseAfter = 3;

    private static readonly string[] PhaseNames = { "before", "bleeding", "dying", "after" };
    private static readonly List<float>[] Frames = { new(), new(), new(), new() };
    private static List<Character> _creatures = new();
    private static bool _running;
    private static int _hit;
    private static int _bleeding;

    /// Starts the test on every creature near the player. Expected outcome: "started with N creature(s)".
    [TestHook("whipitup.large.start")]
    private static string Begin(string weapon, bool bleed)
    {
        Player player = Player.m_localPlayer;
        ItemDrop drop = ObjectDB.instance.GetItemPrefab(weapon)?.GetComponent<ItemDrop>();
        string text = "Failed: player, weapon or already running";
        if (!_running && player != null && drop != null)
        {
            _creatures = Around(player.transform.position);
            foreach (List<float> frames in Frames)
            {
                frames.Clear();
            }

            _running = true;
            Plugin.Instance.StartCoroutine(Run(player, drop.m_itemData, bleed));
            text = $"started with {_creatures.Count} creature(s)";
        }

        ModLog.Info("LargeBleed: " + text);
        return text;
    }

    /// Is the test over?
    [TestHook("whipitup.large.done")]
    private static bool Done()
    {
        bool done = !_running && Frames[Frames.Length - 1].Count > 0;
        ModLog.Verbose($"LargeBleed.Done: returns {done}");
        return done;
    }

    /// How many creatures had a bleeding right after the hits.
    [TestHook("whipitup.large.bleeding")]
    private static int Bleeding()
    {
        ModLog.Info($"LargeBleed: {_bleeding} of {_hit} creature(s) were bleeding");
        return _bleeding;
    }

    /// How many of them are still alive.
    [TestHook("whipitup.large.alive")]
    private static int Alive()
    {
        int alive = Living().Count;
        ModLog.Info($"LargeBleed: {alive} of {_hit} creature(s) alive");
        return alive;
    }

    /// Mean, 99 % and longest frame of every phase in milliseconds.
    [TestHook("whipitup.large.result")]
    private static string Result()
    {
        string text = string.Join("; ", Frames.Select((frames, i) => PhaseNames[i] + " " + Describe(frames)));
        ModLog.Info($"LargeBleed result, {_hit} creature(s), {_bleeding} bleeding, frame ms: {text}");
        return text;
    }

    private static List<Character> Around(Vector3 centre)
    {
        List<Character> around = Character.GetAllCharacters()
            .Where(c => !c.IsPlayer() && !c.IsDead() && Vector3.Distance(c.transform.position, centre) < SearchMetres)
            .ToList();
        ModLog.Verbose($"LargeBleed.Around: returns {around.Count} creature(s)");
        return around;
    }

    private static IEnumerator Run(Player player, ItemDrop.ItemData weapon, bool bleed)
    {
        yield return Watch(PhaseBefore, PhaseSeconds);
        StatusEffect effect = weapon.m_shared.m_attackStatusEffect;
        float tick = effect is KyBleed ky ? ky.DamagePerTick : 1f;
        _hit = HitAll(player, _ => weapon.GetDamage(), bleed && effect != null ? effect.NameHash() : 0);
        yield return null;
        _bleeding = _creatures.Count(c => KyBleed.RunningOn(c) != null);
        Living().ForEach(creature => creature.SetHealth(TicksToLive * tick));
        yield return Watch(PhaseBleeding, BleedSeconds);
        if (!bleed)
        {
            HitAll(player, creature => new HitData.DamageTypes { m_damage = creature.GetMaxHealth() }, 0);
        }

        yield return Watch(PhaseDying, DeathSeconds);
        yield return Watch(PhaseAfter, PhaseSeconds);
        _running = false;
        ModLog.Info($"LargeBleed: over, bleed {bleed}");
    }

    private static List<Character> Living()
    {
        List<Character> living = _creatures.Where(c => c != null && !c.IsDead()).ToList();
        ModLog.Verbose($"LargeBleed.Living: returns {living.Count} creature(s)");
        return living;
    }

    private static int HitAll(Player player, Func<Character, HitData.DamageTypes> damage, int effect)
    {
        List<Character> living = Living();
        living.ForEach(creature => Hit(player, creature, damage(creature), effect));
        ModLog.Info($"LargeBleed: hit {living.Count} creature(s), effect {effect}");
        return living.Count;
    }

    private static void Hit(Player player, Character creature, HitData.DamageTypes damage, int effect)
    {
        var hit = new HitData
        {
            m_damage = damage,
            m_point = creature.GetCenterPoint(),
            m_dir = player.transform.forward,
            m_statusEffectHash = effect
        };
        hit.SetAttacker(player);
        creature.Damage(hit);
        ModLog.Verbose($"LargeBleed.Hit: {creature.name}, effect {effect}");
    }

    private static IEnumerator Watch(int phase, float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end)
        {
            yield return null;
            Frames[phase].Add(Time.unscaledDeltaTime * MillisecondsPerSecond);
            if (RuleLog.IsOn())
            {
                ModLog.Every("LargeBleed.Watch", LogSeconds, $"LargeBleed.Watch: {PhaseNames[phase]}");
            }
        }
    }

    private static string Describe(List<float> frames)
    {
        const float oneInHundred = 0.99f;
        List<float> sorted = frames.OrderBy(f => f).ToList();
        string text = "no frames";
        if (sorted.Count > 0)
        {
            text = string.Format(CultureInfo.InvariantCulture, "{0:0.00} (99 % {1:0.0}, longest {2:0.0})",
                sorted.Average(), sorted[(int)((sorted.Count - 1) * oneInHundred)], sorted[sorted.Count - 1]);
        }

        ModLog.Verbose($"LargeBleed.Describe: returns {text}");
        return text;
    }
}
