// Bleed.cs - Bleed for the flogger / whip ranks (ported from RidingCropMod's SE_RidingCropBleed)

using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     Bleed for the flogger / whip ranks (ported from RidingCropMod's SE_RidingCropBleed): a tick of true damage every
///     second for the duration, credited to the attacker. Bleeds never stack, not even between ranks or families: while
///     a target still bleeds, further hits neither start a second bleed (CanAdd) nor restart the running one
///     (ResetTime). One effect per rank (its own damage/s).
/// </summary>
public class SE_WhipItUpBleed : StatusEffect
{
    private const float Number0p5 = 0.5f;

    // the game clones status effects when it applies them (MemberwiseClone copies private fields too, and Unity copies
    // the serialized ones)
    [SerializeField] private float m_damagePerTick = 10f;

    [SerializeField] private float m_tickInterval = 1f;

    [SerializeField] private int m_ticksTotal = 5;

    private Character _attacker;

    private float _tickTimer;
    private int _ticksDone;

    /// <summary>Damage of one tick.</summary>
    internal float DamagePerTick => m_damagePerTick;

    /// <summary>Seconds between two ticks.</summary>
    internal float TickInterval => m_tickInterval;

    /// <summary>How many ticks the bleeding lasts.</summary>
    internal int TicksTotal => m_ticksTotal;

    private bool IsBleeding => _ticksDone < m_ticksTotal;

    public void Configure(float damagePerSecond, float seconds)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SE_WhipItUpBleed.Configure", LogPace.Often,
                $"SE_WhipItUpBleed.Configure(damagePerSecond={damagePerSecond}, seconds={seconds})");
        }

        m_tickInterval = 1f;
        m_damagePerTick = damagePerSecond * m_tickInterval;
        m_ticksTotal = Mathf.Max(1, Mathf.RoundToInt(seconds / m_tickInterval));
        m_ttl = m_ticksTotal * m_tickInterval + Number0p5 * m_tickInterval; // a bit longer than the last tick
    }

    // without the attacker a kill by bleeding gives the player no credit
    public override void SetAttacker(Character attacker)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SE_WhipItUpBleed.SetAttacker(attacker={attacker})");
        }

        base.SetAttacker(attacker);
        _attacker = attacker;
    }

    public override void Setup(Character character)
    {
        base.Setup(character);
        _tickTimer = m_tickInterval;
        _ticksDone = 0;
        ModLog.Verbose("Bleed: '" + name + "' started on '" + (character != null ? character.name : "null") + "': " +
                       m_damagePerTick.ToString("0.#", CultureInfo.InvariantCulture) + " x " + m_ticksTotal);
    }

    public override void ResetTime()
    {
        if (IsBleeding)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("Bleed: '" + name + "' hit again while bleeding - ignored");
            }

            return;
        }

        base.ResetTime();
        _ticksDone = 0;
        _tickTimer = m_tickInterval;
    }

    public override bool CanAdd(Character character)
    {
        SEMan seMan = character != null ? character.GetSEMan() : null;
        List<StatusEffect> active = seMan != null ? seMan.GetStatusEffects() : null;
        SE_WhipItUpBleed running = null;
        if (active != null)
        {
            foreach (StatusEffect e in active)
            {
                var b = e as SE_WhipItUpBleed;
                if (b != null && b.IsBleeding)
                {
                    running = b;
                    break;
                }
            }
        }

        if (running != null)
        {
            ModLog.Verbose("Bleed: '" + name + "' not applied to '" + character.name + "': '" + running.name +
                           "' is still bleeding");
        }

        bool canAdd = running == null && base.CanAdd(character);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SE_WhipItUpBleed.CanAdd: returns {canAdd} (line 95)");
        }

        return canAdd;
    }

    public override void UpdateStatusEffect(float dt)
    {
        base.UpdateStatusEffect(dt);
        if (m_character == null || !IsBleeding)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SE_WhipItUpBleed.UpdateStatusEffect:108", LogPace.Often,
                    $"SE_WhipItUpBleed.UpdateStatusEffect: returns (line 108) - inputs (dt={dt})");
            }

            return;
        }

        _tickTimer -= dt;
        if (_tickTimer > 0f)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SE_WhipItUpBleed.UpdateStatusEffect:119", LogPace.Often,
                    $"SE_WhipItUpBleed.UpdateStatusEffect: returns (line 119) - inputs (dt={dt})");
            }

            return;
        }

        _tickTimer += m_tickInterval;
        _ticksDone++;
        ModLog.Verbose("Bleed: '" + name + "' tick " + _ticksDone + "/" + m_ticksTotal + " on '" + m_character.name +
                       "' for " + m_damagePerTick.ToString("0.#", CultureInfo.InvariantCulture));
        var hit = new HitData();
        hit.m_point = m_character.GetCenterPoint();
        hit.m_damage.m_damage = m_damagePerTick;
        hit.m_hitType = HitData.HitType.Undefined;
        if (_attacker != null)
        {
            hit.SetAttacker(_attacker);
        }

        m_character.ApplyDamage(hit, true, false);
    }
}

internal static class Bleed
{
    /// One registered effect per item (unique name = unique hash). Returns null (and logs) if KyStatusEffects refuses
    /// it.
    internal static SE_WhipItUpBleed Create(string itemName, float damagePerSecond, float seconds)
    {
        SE_WhipItUpBleed se = ScriptableObject.CreateInstance<SE_WhipItUpBleed>();
        se.name = "SE_" + itemName + "_Bleed";
        se.Configure(damagePerSecond, seconds);
        se.m_name = Loc.Token("whipitup_status_bleeding");
        se.m_tooltip = Loc.T("whipitup_status_bleeding_tooltip",
            damagePerSecond.ToString("0.#", CultureInfo.InvariantCulture),
            seconds.ToString("0.#", CultureInfo.InvariantCulture));
        if (!KyStatusEffects.Add(se))
        {
            ModLog.Warn("Bleed: KyStatusEffects did not accept '" + se.name + "' - " + itemName +
                        " will not make targets bleed");
            if (RuleLog.IsOn())
            {
                ModLog.Every("Bleed.Create:155", LogPace.Often,
                    $"Bleed.Create: returns null (line 155) - inputs (itemName={itemName}, " +
                    $"damagePerSecond={damagePerSecond}, seconds={seconds})");
            }

            return null;
        }

        ModLog.Verbose("Bleed: '" + se.name + "' registered (" +
                       damagePerSecond.ToString("0.#", CultureInfo.InvariantCulture) + "/s x " + seconds +
                       " s)");
        SE_WhipItUpBleed create = se;
        if (RuleLog.IsOn())
        {
            ModLog.Every("Bleed.Create:160", LogPace.Often, $"Bleed.Create: returns {create} (line 160)");
        }

        return create;
    }
}
