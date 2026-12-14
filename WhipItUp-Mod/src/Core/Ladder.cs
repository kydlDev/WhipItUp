// Ladder.cs - The rank ladder shared by every weapon family (D-005, D-006)

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The rank ladder shared by every weapon family (D-005, D-006): 7 ranks, weakest first, rank number = position
///     (V1..V7). Copied from RidingCropMod (RidingCrop.cs `Tiers` + balance constants; its crops in ladder order are
///     base, V1, V3, V4, V6, V2, V5). Pure logic, no Unity / Valheim types: unit-tested in WhipItUp-Tests/Unit
///     (LadderTests).
/// </summary>
internal static class Ladder
{
    internal const int Ranks = 7;

    // Crop balance (RidingCrop.cs): blunt and bleed compound per rank.
    internal const float CropBaseBlunt = 20f;
    internal const float CropBaseBleedPerSecond = 10f;
    internal const float BluntGrowthPerRank = 0.40f;
    internal const float BleedGrowthPerRank = 0.25f;
    internal const float BleedSeconds = 5f;
    internal const float BaseDurability = 200f;
    internal const float DurabilityStepPerRank = 50f;
    internal const float UpgradeBluntFractionOfBase = 0.30f; // +6 blunt per upgrade level, every rank
    internal const float UpgradeDurabilityFractionOfBase = 0.20f; // +40 durability per upgrade level, every rank
    internal const int MaxQuality = 4;
    internal const float ParryBonus = 2f;
    internal const float LastChainDamageMultiplier = 2f;

    // Rank metal for the rings (D-062 / D-064; user 2026-10-24 D-105): 6 at quality 1, then a FLAT 2 for every upgrade
    // (q2, q3, q4). The game would scale the upgrade cost (1x / 2x / 4x amountPerLevel, UpgradeAmount), so
    // FlatUpgradePatch makes the metal cost exactly amountPerLevel per upgrade.
    internal const int MetalBaseAmount = 6;
    internal const int MetalAmountPerLevel = 2;

    // Absolute per-rank combat stats (quality 1, skill 0), same as the crop ladder.
    internal static readonly float[] Stagger = { 12f, 25f, 35f, 55f, 95f, 125f, 150f };
    internal static readonly float[] Knockback = { 30f, 60f, 80f, 100f, 100f, 100f, 100f };
    internal static readonly float[] Stamina = { 6f, 8f, 10f, 12f, 14f, 16f, 18f };
    internal static readonly float[] BlockArmor = { 3f, 12f, 21f, 30f, 39f, 57f, 66f };
    internal static readonly float[] BlockForce = { 20f, 30f, 30f, 30f, 30f, 30f, 30f };

    /// Crafting station prefab names (the game's station prefab names) + level needed for quality 1, per rank.
    internal static readonly string[] Station =
        { "piece_workbench", "piece_workbench", "forge", "forge", "forge", "blackforge", "blackforge" };

    internal static readonly int[] StationLevel = { 1, 2, 1, 2, 3, 1, 2 };

    /// The rank metal's item prefab ids per rank, V1..V7 (user: Tin, Copper, Bronze, Iron, BlackMetal, Flametal_New,
    /// Gold).
    /// The first id is the user's;
    /// the next ones are the names the AssetRipper rip uses, tried only when the first is not in the game (D-062: ids
    /// are read from the live ObjectDB, not guessed).
    internal static readonly string[][] MetalIds =
    {
        new[] { "Tin" },
        new[] { "Copper" },
        new[] { "Bronze" },
        new[] { "Iron" },
        new[] { "BlackMetal" },
        new[] { "Flametal_New", "FlametalNew" },
        new[] { "Gold" }
    };

    /// Ingredients per rank (item prefab id, amount at quality 1): the crop ladder's, plus the rank metal as the last
    /// entry (D-062 / D-063: added, nothing removed).
    internal static readonly Ingredient[][] Ingredients =
    {
        new[] { new Ingredient("LeatherScraps", 10), new Ingredient("Resin", 2), new Ingredient("Wood", 5), Metal(0) },
        new[] { new Ingredient("DeerHide", 10), new Ingredient("Bronze", 2), new Ingredient("FineWood", 5), Metal(1) },
        new[]
        {
            new Ingredient("BjornHide", 10), new Ingredient("SurtlingCore", 2), new Ingredient("RoundLog", 5), Metal(2)
        },
        new[]
        {
            new Ingredient("WolfPelt", 10), new Ingredient("Obsidian", 2), new Ingredient("FineWood", 5), Metal(3)
        },
        new[] { new Ingredient("LoxPelt", 10), new Ingredient("Tar", 2), new Ingredient("ElderBark", 5), Metal(4) },
        new[]
        {
            new Ingredient("AskHide", 10), new Ingredient("CharredBone", 2), new Ingredient("Blackwood", 5), Metal(5)
        },
        new[]
        {
            new Ingredient("MooseHide", 10), new Ingredient("SealHide", 2), new Ingredient("Frostwood", 5), Metal(6)
        }
    };

    /// The crop texture each rank's colours come from (documentation / logs only; the colours are baked by the Blender
    /// scripts).
    internal static readonly string[] CropTexture =
    {
        "crop_Albedo", "crop_Albedo_V1", "crop_Albedo_V3", "crop_Albedo_V4", "crop_Albedo_V6", "crop_Albedo_V2",
        "crop_Albedo_V5"
    };

    internal static float BluntPerLevel => CropBaseBlunt * UpgradeBluntFractionOfBase;
    internal static float DurabilityPerLevel => BaseDurability * UpgradeDurabilityFractionOfBase;

    private static Ingredient Metal(int index)
    {
        var metalResult = new Ingredient(MetalIds[index][0], MetalBaseAmount, MetalAmountPerLevel, MetalIds[index],
            true);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Ladder.Metal: returns {metalResult} (line 105)");
        }

        return metalResult;
    }

    /// The first candidate id the game has, or null (also for no candidates).
    private static string FirstExisting(IEnumerable<string> candidates, Func<string, bool> exists)
    {
        string found = candidates?.FirstOrDefault(exists);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Ladder.FirstExisting: returns {found ?? "null"} (candidates {candidates})");
        }

        return found;
    }

    /// The item id to put into the recipe: the first of the ingredient's candidates that the game has (exists), else
    /// the ingredient's own id. Expected outcome: a non-empty id.
    internal static string Resolve(Ingredient ingredient, Func<string, bool> exists)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ingredient.Resolve", LogPace.Often,
                $"Ingredient.Resolve(ingredient={ingredient}, exists={exists})");
        }

        string resolveResult = FirstExisting(ingredient.Candidates, exists) ?? ingredient.Item;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.Resolve:142", LogPace.Often, $"Ladder.Resolve: returns {resolveResult} (line 142)");
        }

        return resolveResult;
    }

    /// How much of an ingredient the game charges at a quality level: a mirror of the game's
    /// `Piece.Requirement.GetAmount` (read from assembly_valheim.dll 1.0.20): quality 1 = amount, then amountPerLevel x
    /// (quality - 1) up to quality 3, x (4
    /// + (quality - 4) / 2) from quality 4. The requirement setup does not set `m_upgraderResource`, so the base amount
    /// is not added on upgrades.
    internal static int UpgradeAmount(Ingredient ingredient, int quality)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Ingredient.UpgradeAmount(ingredient={ingredient}, quality={quality})");
        }

        if (quality <= 1)
        {
            int upgradeAmount = ingredient.Amount;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"Ladder.UpgradeAmount: returns {upgradeAmount} (line 166)");
            }

            return upgradeAmount;
        }

        if (ingredient.FlatUpgrade)
        {
            int upgradeAmountResult = ingredient.AmountPerLevel;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"Ingredient.UpgradeAmount: returns {upgradeAmountResult} (line 174)");
            }

            {
                int upgradeAmount3 = upgradeAmountResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Verbose($"Ladder.UpgradeAmount: returns {upgradeAmount3} (line 177)");
                }

                return upgradeAmount3;
            }
        } // FlatUpgradePatch (D-105)

        float factor = quality < 4 ? quality - 1 : 4f + (quality - 4) / 2f;
        int upgradeAmountValue = (int)Math.Floor(factor * ingredient.AmountPerLevel);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Ladder.UpgradeAmount: returns {upgradeAmountValue} (line 188)");
        }

        return upgradeAmountValue;
    }

    /// Rank number 1..7 -> index 0..6. Throws for anything else.
    internal static int Index(int rank)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ingredient.Index", LogPace.Often, $"Ingredient.Index(rank={rank})");
        }

        if (rank < 1 || rank > Ranks)
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "rank is 1.." + Ranks);
        }

        int indexResult = rank - 1;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.Index:212", LogPace.Often, $"Ladder.Index: returns {indexResult} (line 212)");
        }

        return indexResult;
    }

    internal static string PrefabName(string family, int rank)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.PrefabName", LogPace.Often, $"Ladder.PrefabName(family={family}, rank={rank})");
        }

        Index(rank);
        string prefabName = family + "_V" + rank;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.PrefabName:220", LogPace.Often,
                $"Ladder.PrefabName: returns {prefabName} (line 220)");
        }

        return prefabName;
    }

    internal static float CropBlunt(int rank)
    {
        float cropBlunt = CropBaseBlunt * (float)Math.Pow(1f + BluntGrowthPerRank, Index(rank));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.CropBlunt:226", LogPace.Often, $"Ladder.CropBlunt: returns {cropBlunt} (line 226)");
        }

        return cropBlunt;
    }

    internal static float CropBleedPerSecond(int rank)
    {
        float cropBleedPerSecond = CropBaseBleedPerSecond * (float)Math.Pow(1f + BleedGrowthPerRank, Index(rank));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.CropBleedPerSecond:232", LogPace.Often,
                $"Ladder.CropBleedPerSecond: returns {cropBleedPerSecond} (line 232)");
        }

        return cropBleedPerSecond;
    }

    /// Paddle blunt (user 2026-10-21): no bleed; the crop's blunt + ONE bleed tick (damage per second, not the 5 s
    /// total).
    internal static float PaddleBlunt(int rank)
    {
        float cropBlunt = CropBlunt(rank) + CropBleedPerSecond(rank);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.PaddleBlunt:240", LogPace.Often,
                $"Ladder.PaddleBlunt: returns {cropBlunt} (line 240)");
        }

        return cropBlunt;
    }

    internal static float Durability(int rank)
    {
        float durabilityResult = BaseDurability + DurabilityStepPerRank * Index(rank);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.Durability:246", LogPace.Often,
                $"Ladder.Durability: returns {durabilityResult} (line 246)");
        }

        return durabilityResult;
    }

    /// Valheim stores stagger as a multiplier on the hit's damage: keep the crop's ABSOLUTE stagger for the given
    /// blunt.
    internal static float StaggerMultiplier(int rank, float blunt)
    {
        float staggerMultiplier = blunt > 0f ? Stagger[Index(rank)] / blunt : 0f;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Ladder.StaggerMultiplier:254", LogPace.Often,
                $"Ladder.StaggerMultiplier: returns {staggerMultiplier} (line 254)");
        }

        return staggerMultiplier;
    }

    /// One line per rank for logs / the debug command.
    internal static IEnumerable<string> Describe(string family, Func<int, float> blunt)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Ingredient.Describe(family={family}, blunt={blunt})");
        }

        for (int rank = 1; rank <= Ranks; rank++)
        {
            int i = rank - 1;
            yield return PrefabName(family, rank) + ": blunt " +
                         blunt(rank).ToString("0.#", CultureInfo.InvariantCulture) + " (+" +
                         BluntPerLevel.ToString("0.#", CultureInfo.InvariantCulture) + "/level, max q" + MaxQuality +
                         " "
                         + (blunt(rank) + BluntPerLevel * (MaxQuality - 1)).ToString("0.#",
                             CultureInfo.InvariantCulture) + "), stagger " +
                         Stagger[i] + ", knockback " + Knockback[i] + ", stamina " + Stamina[i]
                         + ", block " + BlockArmor[i] + " (parry x" + ParryBonus + "), durability " + Durability(rank) +
                         " (+" + DurabilityPerLevel + "/level), "
                         + Station[i] + " " + StationLevel[i] + ", " +
                         string.Join(", ", Array.ConvertAll(Ingredients[i], g => g.ToString())) + ", colours of " +
                         CropTexture[i];
        }
    }

    [SuppressMessage("Major Code Smell", "S3898:Value types should implement IEquatable<T>",
        Justification =
            "Ingredient is a read-only recipe line that is never compared or used as a key; no equality is needed")]
    internal struct Ingredient
    {
        private const int Number2 = 2;

        internal readonly string Item;
        internal readonly int Amount;

        /// Item ids to try in this order when the first one is not in the game (null = just Item).
        internal readonly string[] Candidates;

        private readonly int _perLevel;

        /// True = every upgrade costs exactly AmountPerLevel (FlatUpgradePatch), not the game's growing 1x / 2x / 4x.
        internal readonly bool FlatUpgrade;

        /// Upgrade cost per level: the explicit value when one was given, else half the base amount, rounded up, at
        /// least 1 (crop rule).
        internal int AmountPerLevel => _perLevel > 0 ? _perLevel : Math.Max(1, (Amount + 1) / Number2);

        internal Ingredient(string item, int amount)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Ingredient.Ingredient", LogPace.Often,
                    $"Ingredient.Ingredient(item={item}, amount={amount})");
            }

            Item = item;
            Amount = amount;
            _perLevel = 0;
            Candidates = null;
            FlatUpgrade = false;
        }

        internal Ingredient(string item, int amount, int amountPerLevel, string[] candidates, bool flatUpgrade = false)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Ingredient.Ingredient", LogPace.Often,
                    $"Ingredient.Ingredient(item={item}, amount={amount}, amountPerLevel={amountPerLevel}, " +
                    $"candidates={candidates}, flatUpgrade={flatUpgrade})");
            }

            Item = item;
            Amount = amount;
            _perLevel = amountPerLevel;
            Candidates = candidates;
            FlatUpgrade = flatUpgrade;
        }

        public override string ToString()
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Ingredient.ToString", LogPace.Often, $"Ingredient.ToString(): {Item} x {Amount}");
            }

            return Amount + " " + Item + " (+" + AmountPerLevel + (FlatUpgrade ? " every upgrade)" : "/upgrade)");
        }
    }
}
