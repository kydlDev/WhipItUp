// WeaponStatsReader.cs - Game side of the Details tab

using System;
using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using WhipItUp.Weapons;

namespace WhipItUp.Ui;

/// <summary>
///     Game side of the Details tab: reads the numbers of one weapon from the item the game really uses (ObjectDB item
///     prefab -> ItemDrop shared data, its recipe) into a plain WeaponStats. Reading them live means values the user
///     changes (KydlTools, config) show up the next time the menu opens. Not unit-testable (game types); every value
///     read is logged when debug is on. WeaponDetailsBuilder turns the result into rows.
/// </summary>
internal static class WeaponStatsReader
{
    private const int FirstUpgradeQuality = 2; // quality 1 is the crafted weapon

    /// The numbers of `family` V`rank`. Null (and a log line saying why) when the game's item database or the item is
    /// not there yet, e.g. in the main menu. Expected outcome: a WeaponStats that describes the same family and rank,
    /// or null.
    internal static WeaponStats Read(string family, int rank)
    {
        string name = Weapons.Ladder.PrefabName(family, rank);
        ObjectDB db = ObjectDB.instance;
        GameObject prefab = db != null ? db.GetItemPrefab(name) : null;
        ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
        WeaponStats result = null;
        if (db == null)
        {
            ModLog.Verbose("WeaponStatsReader: no ObjectDB yet (not in a world?), no stats for " + name);
        }
        else if (drop == null)
        {
            ModLog.Verbose("WeaponStatsReader: item '" + name + "' is not in the ObjectDB (prefab " + (prefab != null) +
                           "), no stats");
        }
        else
        {
            try
            {
                result = ReadItem(db, drop, family, rank, name);
            }
            catch (Exception ex)
            {
                ModLog.Warn("WeaponStatsReader: could not read " + name + " (" + ex.GetType().Name + ": " + ex.Message +
                            ") - its Details tab shows no numbers");
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.Read", LogPace.Often,
                $"WeaponStatsReader.Read: returns {result} - inputs (family={family}, rank={rank})");
        }

        return result;
    }

    /// The numbers of one weapon prefab (throws when its item data is half set up).
    private static WeaponStats ReadItem(ObjectDB db, ItemDrop drop, string family, int rank, string name)
    {
        ItemDrop.ItemData.SharedData sh = drop.m_itemData.m_shared;
        var s = new WeaponStats
        {
            Family = family,
            Rank = rank,
            Skill = SkillName(sh.m_skillType),
            Weight = sh.m_weight,
            OneHanded = sh.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon,
            MaxQuality = sh.m_maxQuality,
            AttackForce = sh.m_attackForce,
            Attack1 = Line(sh.m_attack),
            BlockPower = sh.m_blockPower,
            BlockPowerPerLevel = sh.m_blockPowerPerLevel,
            ParryBonus = sh.m_timedBlockBonus,
            DeflectionForce = sh.m_deflectionForce,
            DeflectionForcePerLevel = sh.m_deflectionForcePerLevel,
            Durability = sh.m_maxDurability,
            DurabilityPerLevel = sh.m_durabilityPerLevel
        };
        AddDamages(s, sh.m_damages, sh.m_damagesPerLevel);
        var bleed = sh.m_attackStatusEffect as KyBleed;
        if (bleed != null)
        {
            s.BleedPerSecond = bleed.DamagePerTick; // one tick a second
            s.BleedSeconds = bleed.TicksTotal;
        }

        if (sh.m_secondaryAttack != null && !string.IsNullOrEmpty(sh.m_secondaryAttack.m_attackAnimation))
        {
            s.Attack2 = Line(sh.m_secondaryAttack);
        }

        ReadRecipe(db, drop, s);
        ModLog.Verbose("WeaponStatsReader: " + name + ": skill " + s.Skill + ", weight " + N(s.Weight) +
                       " kg, max quality " + s.MaxQuality + ", damage [" + DamageText(s) + "], bleed "
                       + (s.BleedPerSecond > 0f
                           ? N(s.BleedPerSecond) + "/s for " + N(s.BleedSeconds) + " s"
                           : "none") + ", force " + N(s.AttackForce) + ", attack 1 " + LineText(s.Attack1)
                       + ", attack 2 " + (s.Attack2 != null ? LineText(s.Attack2) : "none") + ", block " +
                       N(s.BlockPower) + " (+" + N(s.BlockPowerPerLevel) + "/level), parry x" + N(s.ParryBonus)
                       + ", deflection " + N(s.DeflectionForce) + " (+" + N(s.DeflectionForcePerLevel) +
                       "/level), durability " + N(s.Durability) + " (+" + N(s.DurabilityPerLevel) +
                       "/level), station '"
                       + s.Station + "' " + s.StationLevel + ", " + s.Ingredients.Count + " ingredient(s)");
        return s;
    }

    /// The ten damage types with their per-level growth.
    private static void AddDamages(WeaponStats s, HitData.DamageTypes d, HitData.DamageTypes p)
    {
        AddDamage(s, "blunt", d.m_blunt, p.m_blunt);
        AddDamage(s, "slash", d.m_slash, p.m_slash);
        AddDamage(s, "pierce", d.m_pierce, p.m_pierce);
        AddDamage(s, "chop", d.m_chop, p.m_chop);
        AddDamage(s, "pickaxe", d.m_pickaxe, p.m_pickaxe);
        AddDamage(s, "fire", d.m_fire, p.m_fire);
        AddDamage(s, "frost", d.m_frost, p.m_frost);
        AddDamage(s, "lightning", d.m_lightning, p.m_lightning);
        AddDamage(s, "poison", d.m_poison, p.m_poison);
        AddDamage(s, "spirit", d.m_spirit, p.m_spirit);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.AddDamages", LogPace.Often, $"WeaponStatsReader.AddDamages(): {s}");
        }
    }

    private static WeaponStats.AttackLine Line(Attack a)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.Line", LogPace.Often, $"WeaponStatsReader.Line(a={a})");
        }

        return new WeaponStats.AttackLine
        {
            DamageMultiplier = a.m_damageMultiplier,
            ForceMultiplier = a.m_forceMultiplier,
            StaggerMultiplier = a.m_staggerMultiplier,
            Stamina = a.m_attackStamina,
            Range = a.m_attackRange
        };
    }

    /// Only damage types the weapon really has (a type with base 0 and no per-level gain is left out).
    private static void AddDamage(WeaponStats s, string type, float baseValue, float perLevel)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.AddDamage", LogPace.Often,
                $"WeaponStatsReader.AddDamage(s={s}, type={type}, baseValue={baseValue}, perLevel={perLevel})");
        }

        if (baseValue > 0f || perLevel > 0f)
        {
            s.Damage.Add(new WeaponStats.DamageLine(type, baseValue, perLevel));
        }
    }

    private static void ReadRecipe(ObjectDB db, ItemDrop drop, WeaponStats s)
    {
        Recipe recipe = db.GetRecipe(drop.m_itemData);
        if (recipe == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("WeaponStatsReader: no recipe for " + drop.name);
            }

            return;
        }

        s.Station = recipe.m_craftingStation != null ? Localize(recipe.m_craftingStation.m_name) : "";
        s.StationLevel = recipe.m_minStationLevel;
        foreach (Piece.Requirement req in recipe.m_resources)
        {
            if (req == null || req.m_resItem == null)
            {
                continue;
            }

            s.Ingredients.Add(new WeaponStats.IngredientLine(Localize(req.m_resItem.m_itemData.m_shared.m_name),
                req.m_amount, UpgradeCosts(req, drop.m_itemData.m_shared.m_maxQuality)));
        }
    }

    /// What the game charges of an ingredient for the upgrade to quality 2, 3 ... (its own GetAmount, so the flat metal
    /// cost of FlatUpgradePatch counts too).
    private static int[] UpgradeCosts(Piece.Requirement req, int maxQuality)
    {
        int[] upgradeCosts = new int[Math.Max(0, maxQuality - 1)];
        for (int i = 0; i < upgradeCosts.Length; i++)
        {
            upgradeCosts[i] = req.GetAmount(i + FirstUpgradeQuality);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.UpgradeCosts", LogPace.Often,
                $"WeaponStatsReader.UpgradeCosts({req.m_resItem.name}): returns {string.Join(" / ", upgradeCosts)}");
        }

        return upgradeCosts;
    }

    /// The shown name of the skill an item trains: our Whips skill, else the game's own text.
    private static string SkillName(Skills.SkillType type)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.SkillName", LogPace.Often, $"WeaponStatsReader.SkillName(type={type})");
        }

        if (type != Skills.SkillType.None && type == WhipSkill.Type)
        {
            const string skillName = WhipSkill.Name;
            if (RuleLog.IsOn())
            {
                ModLog.Every("WeaponStatsReader.SkillName:197", LogPace.Often,
                    $"WeaponStatsReader.SkillName: returns {skillName} (line 197)");
            }

            return skillName;
        }

        string skillNameResult = Localize("$skill_" + type.ToString().ToLowerInvariant());
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.SkillName:208", LogPace.Often,
                $"WeaponStatsReader.SkillName: returns {skillNameResult} (line 208)");
        }

        return skillNameResult;
    }

    private static string Localize(string token)
    {
        string localize = Localization.instance != null ? Localization.instance.Localize(token) : token;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.Localize:215", LogPace.Often,
                $"WeaponStatsReader.Localize: returns {localize} (line 215)");
        }

        return localize;
    }

    private static string DamageText(WeaponStats s)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.DamageText", LogPace.Often, $"WeaponStatsReader.DamageText(s={s})");
        }

        var parts = new List<string>();
        foreach (WeaponStats.DamageLine d in s.Damage)
        {
            parts.Add(d.Type + " " + N(d.Base) + " (+" + N(d.PerLevel) + "/level)");
        }

        string join = string.Join(", ", parts.ToArray());
        string damageText = join;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.DamageText:239", LogPace.Often,
                $"WeaponStatsReader.DamageText: returns {damageText} (line 239)");
        }

        return damageText;
    }

    private static string LineText(WeaponStats.AttackLine a)
    {
        string lineText = "(damage x" + N(a.DamageMultiplier) + ", force x" + N(a.ForceMultiplier) + ", stagger x" +
                          N(a.StaggerMultiplier) + ", stamina " + N(a.Stamina) + ", reach " + N(a.Range) + " m)";
        string lineTextResult = lineText;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.LineText:259", LogPace.Often,
                $"WeaponStatsReader.LineText: returns {lineTextResult} (line 259)");
        }

        return lineTextResult;
    }

    private static string N(float v)
    {
        string nResult = v.ToString("0.##", CultureInfo.InvariantCulture);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponStatsReader.N:266", LogPace.Often,
                $"WeaponStatsReader.N: returns {nResult} (line 266)");
        }

        return nResult;
    }
}
