// FloggerItems.cs - The Flogger family (T-008, T-009)

using System;
using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using WhipItUp.Sounds;

namespace WhipItUp.Weapons;

/// <summary>
///     The Flogger family (T-008, T-009): Flogger_V1..V7, clones of the vanilla Club, Whips skill (D-007), club combo +
///     MaceEldner attack 2 (user: "for now club combo + mace 2nd"), skinned falls driven by FallChains. Damage (user
///     2026-10-21): the crop numbers as SLASH + the crop's bleed (Bleed status effect, one per rank, never stacking).
/// </summary>
internal sealed class FloggerItems : WeaponFamily
{
    /// Icon (user 2026-10-21: "like the floggers hang in game"): handle almost level (pommel left, slightly higher),
    /// the falls bend at the collar and hang straight down in a tight bundle. The icon camera (KyIcons): screen-right =
    /// world -X, up = +Y.
    private const float
        IconHandleAngle = 110f; // turns the model's +Y (pommel -> collar) to screen-right, 20 degrees below level

    internal override string Family => "Flogger";
    protected override Vector3 Rotation => ModSettings.FloggerRotation;
    protected override float Grip => ModSettings.FloggerGrip.Value;
    protected override float Scale => ModSettings.FloggerScale.Value;
    protected override HitSound HitSound => HitSound.FloggerSlap;
    protected override Quaternion IconRotation => Quaternion.Euler(0f, 0f, IconHandleAngle);
    protected override Action<Transform, Transform[]> PoseForIcon => HangForIcon;

    /// Turns the first bone of every fall chain so the chain points straight down in the icon (screen-down = -Y after
    /// IconRotation);
    /// the rest of each chain follows, a small per-chain spread keeps it from looking like one plank.
    private static void HangForIcon(Transform root, Transform[] bones)
    {
        Vector3 down = Quaternion.Inverse(Quaternion.Euler(0f, 0f, IconHandleAngle)) *
                       Vector3.down; // screen-down in the model's space
        int bent = 0;
        for (int i = 0; i < bones.Length; i++)
        {
            Transform b = bones[i];
            if (!b.name.EndsWith("_0", StringComparison.Ordinal))
            {
                continue; // fall_KK_0 = first bone of chain KK; the rest follow it
            }

            Transform child = b.childCount > 0 ? b.GetChild(0) : null;
            if (child == null)
            {
                continue;
            }

            Vector3 dir = child.position - b.position;
            Vector3 spread = Quaternion.AngleAxis((bent % 5 - 2) * 2.5f, root.forward) * down;
            b.rotation = Quaternion.FromToRotation(dir, spread) * b.rotation;
            bent++;
        }

        ModLog.Verbose("FloggerItems: icon pose - " + bent + " fall chain(s) hanging straight down from the collar");
    }

    protected override float MainDamage(int rank)
    {
        float cropBlunt = Ladder.CropBlunt(rank);
        if (RuleLog.IsOn())
        {
            ModLog.Every("FloggerItems.MainDamage:64", LogPace.Often,
                $"FloggerItems.MainDamage: returns {cropBlunt} (line 64)");
        }

        return cropBlunt;
    }

    protected override bool ApplyDamage(ItemDrop.ItemData.SharedData shared, int rank, string name)
    {
        float slash = Ladder.CropBlunt(rank);
        float bleed = Ladder.CropBleedPerSecond(rank);
        shared.m_damages = new HitData.DamageTypes { m_slash = slash };
        shared.m_damagesPerLevel = new HitData.DamageTypes { m_slash = Ladder.BluntPerLevel };
        SE_WhipItUpBleed se = Bleed.Create(name, bleed, Ladder.BleedSeconds);
        shared.m_attackStatusEffect = se;
        shared.m_attackStatusEffectChance = se != null ? 1f : 0f;
        ModLog.Verbose("FloggerItems: " + name + " slash " + slash.ToString("0.#", CultureInfo.InvariantCulture) +
                       " + bleed " +
                       bleed.ToString("0.#", CultureInfo.InvariantCulture) + "/s for " + Ladder.BleedSeconds +
                       " s (effect " +
                       (se != null ? se.name : "none") + ")");
        bool applyDamage = Mathf.Approximately(shared.m_damages.m_slash, slash) && se != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FloggerItems.ApplyDamage:79", LogPace.Often,
                $"FloggerItems.ApplyDamage: returns {applyDamage} (line 79)");
        }

        return applyDamage;
    }

    protected override void ApplyExtras(ItemDrop.ItemData.SharedData shared, int rank, string name)
    {
        shared.m_skillType = WhipSkill.ForItems;
        ModLog.Verbose("FloggerItems: " + name + " skill " + shared.m_skillType);
    }
}
