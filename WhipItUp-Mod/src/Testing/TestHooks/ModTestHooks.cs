// ModTestHooks.cs - KydlCore D-084

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using UnityEngine;
using WhipItUp.Bootstrap;

namespace WhipItUp.Testing;

/// <summary>
///     KydlCore D-084: hooks for DrakesTestLab (tests/TestLab/suites/WhipItUp). They read the REAL ObjectDB items,
///     recipes and the Whips skill.
/// </summary>
internal static class ModTestHooks
{
    private const int Number7 = 7;

    private static ItemDrop.ItemData.SharedData Shared(string prefab)
    {
        GameObject go = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(prefab) : null;
        ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
        if (drop == null)
        {
            throw new InvalidOperationException("item " + prefab + " not found");
        }

        return drop.m_itemData.m_shared;
    }

    /// Every test starts here (MIGRATION_DECISIONS C26): the player on the open arena spot 70 m from the lab start,
    /// facing +z, god mode on.
    [TestHook("whipitup.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// Is the feature running (FeatureRegistry state after its Enable switches)? ids: skill, paddle, flogger, whip,
    /// viewer.
    [TestHook("whipitup.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }

    /// Is this tab (viewer, details, settings) registered in the KY hub right now (no stale tab after a feature stops)?
    [TestHook("whipitup.tabRegistered")]
    private static bool TabRegistered(string id)
    {
        return KyHub.HasTab(Plugin.ModGuid, id);
    }

    [TestHook("whipitup.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// <summary>The weapon's blunt + slash damage at quality 1 (sum of the damage types).</summary>
    [TestHook("whipitup.damage")]
    private static float Damage(string prefab)
    {
        HitData.DamageTypes d = Shared(prefab).m_damages;
        return d.m_blunt + d.m_slash + d.m_pierce;
    }

    [TestHook("whipitup.slash")]
    private static float Slash(string prefab)
    {
        return Shared(prefab).m_damages.m_slash;
    }

    [TestHook("whipitup.blunt")]
    private static float Blunt(string prefab)
    {
        return Shared(prefab).m_damages.m_blunt;
    }

    /// <summary>The weapon's skill as text (Clubs / WhipItUp skill id ...).</summary>
    [TestHook("whipitup.skill")]
    private static string Skill(string prefab)
    {
        return Shared(prefab).m_skillType.ToString();
    }

    [TestHook("whipitup.maxQuality")]
    private static int MaxQuality(string prefab)
    {
        return Shared(prefab).m_maxQuality;
    }

    /// <summary>True when the ObjectDB has a recipe that crafts the item.</summary>
    [TestHook("whipitup.hasRecipe")]
    private static bool HasRecipe(string prefab)
    {
        return ObjectDB.instance.m_recipes.Any(r => r != null && r.m_item != null && r.m_item.name == prefab);
    }

    /// <summary>Crafting station of the recipe (text) and the minimum station level.</summary>
    [TestHook("whipitup.station")]
    private static string Station(string prefab)
    {
        Recipe r = ObjectDB.instance.m_recipes.FirstOrDefault(x =>
            x != null && x.m_item != null && x.m_item.name == prefab);
        if (r == null)
        {
            throw new InvalidOperationException("no recipe for " + prefab);
        }

        return (r.m_craftingStation != null ? r.m_craftingStation.name : "none") + " " + r.m_minStationLevel;
    }

    /// <summary>The recipe's cost to craft, "name:amount,..." at quality 1 (what the game charges).</summary>
    [TestHook("whipitup.cost")]
    private static string Cost(string prefab, int quality = 1)
    {
        Recipe r = ObjectDB.instance.m_recipes.FirstOrDefault(x =>
            x != null && x.m_item != null && x.m_item.name == prefab);
        if (r == null)
        {
            throw new InvalidOperationException("no recipe for " + prefab);
        }

        return string.Join(",",
            r.m_resources.Where(q => q != null && q.m_resItem != null)
                .Select(q => q.m_resItem.name + ":" + q.GetAmount(quality)).ToArray());
    }

    /// <summary>True when the player's inventory holds the item (any quality).</summary>
    [TestHook("whipitup.owned")]
    private static bool Owned(string prefab)
    {
        Inventory inv = Player.m_localPlayer != null ? Player.m_localPlayer.GetInventory() : null;
        return inv != null && inv.GetAllItems().Any(i => i.m_dropPrefab != null && i.m_dropPrefab.name == prefab);
    }

    /// <summary>True when the item in the player's hand is the prefab.</summary>
    [TestHook("whipitup.inHand")]
    [SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
        Justification = "The in-game test reads a private game field that has no public accessor; it only reads")]
    private static bool InHand(string prefab)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return false;
        }

        FieldInfo f = typeof(Humanoid).GetField("m_rightItem", BindingFlags.NonPublic | BindingFlags.Instance);
        ItemDrop.ItemData item = f != null ? f.GetValue(p) as ItemDrop.ItemData : null;
        return item != null && item.m_dropPrefab != null && item.m_dropPrefab.name == prefab;
    }

    /// <summary>
    ///     Skill level of the weapon's skill for the local player (the Whips skill is registered, level 0 at start).
    /// </summary>
    [TestHook("whipitup.skillLevel")]
    private static float SkillLevel(string prefab)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            throw new InvalidOperationException("no player");
        }

        return p.GetSkills().GetSkillLevel(Shared(prefab).m_skillType);
    }

    /// <summary>All prefab names of the families that are on (for a log line).</summary>
    [TestHook("whipitup.weapons")]
    private static string Weapons()
    {
        var names = new List<string>();
        foreach (string f in new[] { "Paddle", "Flogger", "Whip" })
        {
            for (int r = 1; r <= Number7; r++)
            {
                string n = f + "_V" + r;
                if (ObjectDB.instance.GetItemPrefab(n) != null)
                {
                    names.Add(n);
                }
            }
        }

        return names.Count + ": " + string.Join(",", names.ToArray());
    }
}
