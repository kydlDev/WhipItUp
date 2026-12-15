// WeaponIngredients.cs - the recipe ingredients of one weapon rank, resolved against the game's prefabs (split from WeaponFamily)

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>Resolves the ladder's ingredient ids against the game's prefabs. Split from WeaponFamily.</summary>
internal static class WeaponIngredients
{
    /// The recipe of one rank with every item id resolved against the game's prefabs (Ladder.Resolve: the user's metal
    /// id first, the rip's name as fallback). An item that is in no form in the game is left out and logged as an
    /// error, so one wrong id cannot break the whole recipe. Expected outcome: the list has one entry per ingredient of
    /// the ladder that exists in the game.
    internal static List<Ladder.Ingredient> Resolve(string family, string name, int index)
    {
        var result = new List<Ladder.Ingredient>();
        foreach (Ladder.Ingredient g in Ladder.Ingredients[index])
        {
            string id = Ladder.Resolve(g, candidate => KyPrefabs.Get(candidate) != null);
            if (KyPrefabs.Get(id) == null)
            {
                ModLog.Error(family + "Items: " + name + ": ingredient '" + g.Item + "'" +
                             (g.Candidates != null ? " (tried " + string.Join(", ", g.Candidates) + ")" : "") +
                             " is not in the game - the recipe is made WITHOUT it");
                continue;
            }

            if (id != g.Item)
            {
                ModLog.Verbose(family + "Items: " + name + ": ingredient '" + g.Item + "' is not in the game, using '" +
                               id + "'");
            }

            result.Add(new Ladder.Ingredient(id, g.Amount, g.AmountPerLevel, null, g.FlatUpgrade));
        }

        ModLog.Verbose(family + "Items: " + name + ": recipe " + result.Count + " of " +
                       Ladder.Ingredients[index].Length + " ingredients: " +
                       string.Join(", ", result.Select(g => g.ToString())));
        List<Ladder.Ingredient> resolved = result;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponIngredients.Resolve:246", LogPace.Often,
                $"WeaponIngredients.Resolve: returns {resolved} (line 246)");
        }

        return resolved;
    }
}
