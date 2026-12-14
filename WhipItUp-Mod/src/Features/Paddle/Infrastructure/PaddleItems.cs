// PaddleItems.cs - The Paddle family (T-004..T-006)

using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The Paddle family (T-004..T-006): Paddle_V1..V7, clones of the vanilla Club (Clubs skill, club combo, whoosh +
///     slap sounds). Damage (user 2026-10-21): no bleed; blunt = crop blunt + one crop bleed tick; the crop's absolute
///     stagger. Attack 2 = MaceEldner's secondary with the back-handed wrist roll (D-026, BackhandRoll).
/// </summary>
internal sealed class PaddleItems : WeaponFamily
{
    internal override string Family => "Paddle";
    protected override Vector3 Rotation => ModSettings.PaddleRotation;
    protected override float Grip => ModSettings.PaddleGrip.Value;
    protected override float Scale => ModSettings.PaddleScale.Value;

    protected override float MainDamage(int rank)
    {
        float mainDamage = Ladder.PaddleBlunt(rank);
        if (RuleLog.IsOn())
        {
            ModLog.Every("PaddleItems.MainDamage:22", LogPace.Often,
                $"PaddleItems.MainDamage: returns {mainDamage} (line 22)");
        }

        return mainDamage;
    }

    protected override bool ApplyDamage(ItemDrop.ItemData.SharedData shared, int rank, string name)
    {
        float clubBlunt = shared.m_damages.m_blunt;
        float blunt = Ladder.PaddleBlunt(rank);
        shared.m_damages = new HitData.DamageTypes { m_blunt = blunt };
        shared.m_damagesPerLevel = new HitData.DamageTypes { m_blunt = Ladder.BluntPerLevel };
        shared.m_attackStatusEffect = null; // no bleed on the paddle (user)
        ModLog.Verbose("PaddleItems: " + name + " blunt " + blunt.ToString("0.#", CultureInfo.InvariantCulture) +
                       " (Club " +
                       clubBlunt.ToString("0.#", CultureInfo.InvariantCulture) + ", crop " +
                       Ladder.CropBlunt(rank).ToString("0.#", CultureInfo.InvariantCulture)
                       + " + bleed tick " +
                       Ladder.CropBleedPerSecond(rank).ToString("0.#", CultureInfo.InvariantCulture) + ")");
        bool applyDamage = Mathf.Approximately(shared.m_damages.m_blunt, blunt);
        if (RuleLog.IsOn())
        {
            ModLog.Every("PaddleItems.ApplyDamage:43", LogPace.Often,
                $"PaddleItems.ApplyDamage: returns {applyDamage} (line 43)");
        }

        return applyDamage;
    }

    // placeholder skill icon until Whip_V1 exists (D-028)
    protected override void OnFirstIcon(Sprite icon)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("PaddleItems.OnFirstIcon", LogPace.Often, $"PaddleItems.OnFirstIcon(icon={icon})");
        }

        WhipSkill.SetIcon(icon, "Paddle_V1", false);
    }
}
