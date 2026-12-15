// WeaponRegistration.cs - the recipe and the KY-Items contribution of one weapon (split from WeaponFamily)

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using UnityEngine;
using WhipItUp.Configuration;

namespace WhipItUp.Weapons;

/// <summary>Builds the recipe of a weapon rank and hands the weapon to KY-Items. Split from WeaponFamily.</summary>
internal static class WeaponRegistration
{
    /// <summary>The recipe of rank index `i`. Expected outcome: one resource per resolved ingredient.</summary>
    internal static KyRecipe Recipe(List<Ladder.Ingredient> ingredients, int i)
    {
        var recipe = new KyRecipe
        {
            CraftingStation = Ladder.Station[i],
            MinStationLevel = Ladder.StationLevel[i],
            Amount = 1,
            Resources = ingredients.Select(g => new KyResource(g.Item, g.Amount)
            {
                AmountPerLevel = g.AmountPerLevel,
                Recover = true
            }).ToArray()
        };
        ModLog.Verbose("WeaponRegistration.Recipe: " + ingredients.Count + " resource(s) at " + recipe.CraftingStation +
                       " " + recipe.MinStationLevel);
        return recipe;
    }

    /// <summary>
    ///     Gives the weapon prefab to KY-Items. Expected outcome: true when KY-Items accepted it (false = refused,
    ///     logged).
    /// </summary>
    internal static bool Contribute(string family, string name, int rank, GameObject prefab, KyRecipe recipe)
    {
        var contribution = new KyContribution
        {
            Id = "whipitup:" + name.ToLowerInvariant(),
            ModGuid = Plugin.ModGuid,
            DisplayName = Loc.T(WeaponNames.Key(family, rank)),
            Prefab = prefab,
            Kind = KyKind.Item,
            Recipe = recipe,
            RegisterInGame = true,
            Tags = new[] { "WhipItUp", "weapon" }
        };
        // KydlCore 1.3.0: station, level, amount and ingredients of the weapon are settings the server decides; the
        // ladder's values are their defaults
        bool recipeBound = KyRecipeConfig.Bind(Plugin.Instance.Config, ModSync.Sync, contribution,
            "Recipe - " + name);
        ModLog.Verbose("WeaponRegistration.Contribute: recipe of " + name + " is a setting: " + recipeBound);
        KyResult result = KyItems.Contribute(contribution);
        if (!result.Accepted)
        {
            ModLog.Error(family + "Items: KY-Items refused '" + name + "': " + result.Reason);
        }

        ModLog.Verbose("WeaponRegistration.Contribute: " + name + " accepted " + result.Accepted);
        return result.Accepted;
    }
}
