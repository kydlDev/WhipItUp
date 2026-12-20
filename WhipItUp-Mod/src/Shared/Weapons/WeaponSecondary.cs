// WeaponSecondary.cs - attack 2 of a weapon: a copy of MaceEldner's secondary attack (split from WeaponFamily, S1200)

using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>Gives a weapon rank the mace's secondary attack (D-026). Split from WeaponFamily.</summary>
internal static class WeaponSecondary
{
    private const string SecondarySource = "MaceEldner"; // Flametal mace: its secondary attack is attack 2 (D-026)

    /// Attack 2 (D-026): a copy of MaceEldner's secondary attack, mace multipliers on top of the rank; stamina = rank
    /// stamina x factor. Expected outcome: the item has a secondary attack with that animation.
    internal static bool Apply(string family, ItemDrop.ItemData.SharedData shared, int rank, float main, string name)
    {
        GameObject mace = KyPrefabs.Get(SecondarySource);
        ItemDrop maceDrop = mace != null ? mace.GetComponent<ItemDrop>() : null;
        Attack src = maceDrop != null ? maceDrop.m_itemData.m_shared.m_secondaryAttack : null;
        if (src == null || string.IsNullOrEmpty(src.m_attackAnimation))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Error(family + "Items: '" + SecondarySource + "' or its secondary attack not found - " + name +
                             " has no attack 2");
            }

            return shared.m_secondaryAttack != null &&
                   !string.IsNullOrEmpty(shared.m_secondaryAttack.m_attackAnimation);
        }

        Attack a = src.Clone();
        int i = Ladder.Index(rank);
        float maceStagger = a.m_staggerMultiplier;
        a.m_attackStamina = Ladder.Stamina[i] * ModSettings.BackhandStaminaFactor.Value;
        a.m_staggerMultiplier =
            Ladder.StaggerMultiplier(rank, main) * maceStagger; // keeps the mace's "x2 of attack 1" stagger
        shared.m_secondaryAttack = a;
        BackhandRoll.RegisterItem(name);
        ModLog.Verbose(family + "Items: " + name + " attack 2 = " + SecondarySource + " '" + a.m_attackAnimation +
                       "' (type " + a.m_attackType + ", damage x" + a.m_damageMultiplier
                       + ", force x" + a.m_forceMultiplier + ", stagger x" + maceStagger + ", stamina " +
                       a.m_attackStamina.ToString("0.#", CultureInfo.InvariantCulture) + ")");
        bool setSecondaryAttack = shared.m_secondaryAttack.m_attackAnimation == BackhandRoll.SecondaryState;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponSecondary.Apply:320", LogPace.Often,
                $"WeaponSecondary.Apply: returns {setSecondaryAttack} (line 320)");
        }

        return setSecondaryAttack;
    }
}
