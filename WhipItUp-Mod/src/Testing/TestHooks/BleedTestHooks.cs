// BleedTestHooks.cs - TEST ONLY: real hits with a weapon of the mod on the nearest creature, to see its bleeding ...

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Testing;

/// <summary>
///     TEST ONLY: real hits with a weapon of the mod on the nearest creature, to see its bleeding work in the game (one
///     tick a second, never two at once), and the way back to the default recipe settings.
/// </summary>
internal static class BleedTestHooks
{
    private const float SearchMetres = 15f;

    private static Character _target;
    private static float _healthMarked;

    /// <summary>
    ///     Hits the nearest creature with the weapon through the game's own damage code, the way a swing does. Expected
    ///     outcome: "hit (creature)".
    /// </summary>
    [TestHook("whipitup.bleed.hit")]
    private static string Hit(string prefab)
    {
        Player player = Player.m_localPlayer;
        ItemDrop drop = ObjectDB.instance.GetItemPrefab(prefab)?.GetComponent<ItemDrop>();
        _target = player != null ? Nearest(player.transform.position) : null;
        if (drop == null || _target == null)
        {
            return "Failed: weapon " + (drop != null) + ", creature " + (_target != null);
        }

        ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
        StatusEffect bleed = shared.m_attackStatusEffect;
        var hit = new HitData
        {
            m_damage = drop.m_itemData.GetDamage(),
            m_point = _target.GetCenterPoint(),
            m_dir = player.transform.forward,
            m_skill = shared.m_skillType,
            m_statusEffectHash = bleed != null ? bleed.NameHash() : 0
        };
        hit.SetAttacker(player);
        _target.Damage(hit);
        ModLog.Info("BleedTestHooks: hit " + _target.name + " with " + prefab + ", effect " +
                    (bleed != null ? bleed.name : "none"));
        return "hit " + _target.name;
    }

    /// <summary>
    ///     Makes the nearest creature with that prefab name the one the other hooks look at, without touching it (a
    ///     creature that was hit walks away). Expected outcome: "target (creature)".
    /// </summary>
    [TestHook("whipitup.bleed.target")]
    private static string Target(string prefab)
    {
        Player player = Player.m_localPlayer;
        _target = player != null
            ? Character.GetAllCharacters()
                .Where(c => !c.IsDead() && c.name.StartsWith(prefab, StringComparison.Ordinal))
                .OrderBy(c => Vector3.Distance(c.transform.position, player.transform.position)).FirstOrDefault()
            : null;
        string text = _target != null ? "target " + _target.name : "Failed: no " + prefab;
        ModLog.Info("BleedTestHooks: " + text);
        return text;
    }

    /// <summary>How many bleeding effects of this mod the creature has right now.</summary>
    [TestHook("whipitup.bleed.count")]
    private static int Count()
    {
        int count = Running().Count();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BleedTestHooks.Count: returns {count}");
        }

        return count;
    }

    /// <summary>Remembers the creature's health for <see cref="LostTicks" />.</summary>
    [TestHook("whipitup.bleed.mark")]
    private static string Mark()
    {
        _healthMarked = _target != null ? _target.GetHealth() : float.NaN;
        string text = "health " + _healthMarked.ToString("0.#", CultureInfo.InvariantCulture);
        ModLog.Info("BleedTestHooks: marked, " + text);
        return text;
    }

    /// <summary>
    ///     Did the creature lose `ticks` ticks of the weapon's bleeding since the mark (half a tick more or less)?
    /// </summary>
    [TestHook("whipitup.bleed.lostTicks")]
    private static bool LostTicks(string prefab, int ticks)
    {
        var bleed = ObjectDB.instance.GetItemPrefab(prefab)?.GetComponent<ItemDrop>()?.m_itemData.m_shared
            .m_attackStatusEffect as KyBleed;
        float tick = bleed != null ? bleed.DamagePerTick : float.NaN;
        float lost = _target != null ? _healthMarked - _target.GetHealth() : float.NaN;
        bool right = Math.Abs(lost - ticks * tick) < tick / 2f;
        ModLog.Info("BleedTestHooks: lost " + lost.ToString("0.#", CultureInfo.InvariantCulture) + ", expected " +
                    ticks + " x " + tick.ToString("0.#", CultureInfo.InvariantCulture) + " -> " +
                    (right ? "ok" : "WRONG"));
        return right;
    }

    /// <summary>
    ///     Sets every recipe setting of the weapon back to its default. Expected outcome: the number of settings.
    /// </summary>
    [TestHook("whipitup.recipe.reset")]
    private static int ResetRecipe(string prefab)
    {
        ConfigFile config = Plugin.Instance.Config;
        var keys = config.Keys.Where(k => k.Section == "Recipe - " + prefab).ToList();
        foreach (ConfigDefinition key in keys)
        {
            ConfigEntryBase entry = config[key];
            entry.BoxedValue = entry.DefaultValue;
        }

        ModLog.Info("BleedTestHooks: " + keys.Count + " recipe setting(s) of " + prefab + " back to the default");
        return keys.Count;
    }

    private static IEnumerable<KyBleed> Running()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BleedTestHooks.Running: creature={(_target != null ? _target.name : "none")}");
        }

        return _target != null
            ? _target.GetSEMan().GetStatusEffects().OfType<KyBleed>()
            : Enumerable.Empty<KyBleed>();
    }

    private static Character Nearest(Vector3 from)
    {
        Character nearest = Character.GetAllCharacters()
            .Where(c => !c.IsPlayer() && !c.IsDead() && Vector3.Distance(c.transform.position, from) < SearchMetres)
            .OrderBy(c => Vector3.Distance(c.transform.position, from)).FirstOrDefault();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BleedTestHooks.Nearest: returns {(nearest != null ? nearest.name : "none")}");
        }

        return nearest;
    }
}
