// ExactOutputTests.cs - The recipes, the rows of the Details tab and the debug lines, compared word for word ...

using System;
using System.Collections.Generic;
using System.Linq;
using WhipItUp.Testing;
using WhipItUp.Ui;
using WhipItUp.Weapons;

namespace WhipItUp.Tests.Unit;

/// <summary>
///     The recipes, the rows of the Details tab and the debug lines, compared word for word: a wrong item id, a swapped
///     number or a log line without its values fails here (found by mutation testing, 2026-12-23).
/// </summary>
[TestFixture]
public class ExactOutputTests
{
    private static string Key(string key)
    {
        return key;
    }

    private static WeaponInfo Weapon(string family, int rank)
    {
        return new WeaponInfo(family, rank, family + " " + rank, "desc");
    }

    private static WeaponStats Stats()
    {
        var s = new WeaponStats
        {
            Family = "Whip",
            Rank = 3,
            Skill = "Whips",
            Weight = 1.5f,
            MaxQuality = 4,
            AttackForce = 20f,
            Station = "Forge",
            StationLevel = 2
        };
        s.Damage.Add(new WeaponStats.DamageLine("slash", 10f, 0f));
        s.Attack1.ForceMultiplier = 3f;
        s.Attack1.StaggerMultiplier = 2f;
        s.Attack1.Range = 4.5f;
        return s;
    }

    private static string[] Rows(DetailGroup group)
    {
        return group.Rows.Select(r => r.Label + "=" + r.Value + "/" + r.MaxValue).ToArray();
    }

    private static WeaponInfo Filled(WeaponStats s, List<string> log = null)
    {
        WeaponInfo info = Weapon("Whip", 3);
        WeaponDetailsBuilder.Fill(info, s, Key, log == null ? null : log.Add);
        return info;
    }

    [Test]
    public void EveryRank_IsMadeAtItsStation()
    {
        Assert.That(Ladder.Station,
            Is.EqualTo(new[]
                { "piece_workbench", "piece_workbench", "forge", "forge", "forge", "blackforge", "blackforge" }));
    }

    [Test]
    public void EveryRank_HasItsOwnIngredients()
    {
        Assert.That(Ladder.Ingredients.Select(r => string.Join(", ", r.Select(i => i.ToString()))),
            Is.EqualTo(new[]
            {
                "10 LeatherScraps (+5/upgrade), 2 Resin (+1/upgrade), 5 Wood (+3/upgrade), 6 Tin (+2 every upgrade)",
                "10 DeerHide (+5/upgrade), 2 Bronze (+1/upgrade), 5 FineWood (+3/upgrade), 6 Copper (+2 every upgrade)",
                "10 BjornHide (+5/upgrade), 2 SurtlingCore (+1/upgrade), 5 RoundLog (+3/upgrade), 6 Bronze (+2 every " +
                "upgrade)",
                "10 WolfPelt (+5/upgrade), 2 Obsidian (+1/upgrade), 5 FineWood (+3/upgrade), 6 Iron (+2 every upgrade)",
                "10 LoxPelt (+5/upgrade), 2 Tar (+1/upgrade), 5 ElderBark (+3/upgrade), 6 BlackMetal (+2 every " +
                "upgrade)",
                "10 AskHide (+5/upgrade), 2 CharredBone (+1/upgrade), 5 Blackwood (+3/upgrade), 6 Flametal_New (+2 " +
                "every upgrade)",
                "10 MooseHide (+5/upgrade), 2 SealHide (+1/upgrade), 5 Frostwood (+3/upgrade), 6 Gold (+2 every " +
                "upgrade)"
            }));
    }

    [Test]
    public void Describe_GivesOneFullLinePerRank()
    {
        string[] lines = Ladder.Describe("Paddle", Ladder.PaddleBlunt).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lines.Select(l => l.Substring(0, "Paddle_V1:".Length)),
                Is.EqualTo(Enumerable.Range(1, 7).Select(r => "Paddle_V" + r + ":")));
            Assert.That(lines[2],
                Is.EqualTo("Paddle_V3: blunt 54.8 (+6/level, max q4 72.8), stagger 35, knockback 80, stamina 10, " +
                           "block 21 (parry x2), durability 300 (+40/level), forge 1, 10 BjornHide (+5/upgrade), 2 " +
                           "SurtlingCore (+1/upgrade), 5 RoundLog (+3/upgrade), 6 Bronze (+2 every upgrade), colours " +
                           "of crop_Albedo_V3"));
        }
    }

    /// The game's rule from quality 4 on: 4 + (quality - 4) / 2 times the amount per level (5 for the first
    /// ingredient).
    [TestCase(6, 25)]
    [TestCase(8, 30)]
    public void UpgradeAmount_AboveQuality4_GrowsByHalfALevel(int quality, int expected)
    {
        Assert.That(Ladder.UpgradeAmount(Ladder.Ingredients[0][0], quality), Is.EqualTo(expected));
    }

    [Test]
    public void ABadRankOrDamage_IsHandled()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => Ladder.Index(8), Throws.InstanceOf<ArgumentOutOfRangeException>().With.Message
                .StartWith("rank is 1..7"));
            Assert.That(Ladder.StaggerMultiplier(1, 0f), Is.Zero);
        }
    }

    [Test]
    public void GeneralRows_NameTheWeapon()
    {
        WeaponStats s = Stats();
        string[] oneHand = Rows(Filled(s).Groups[0]);
        s.OneHanded = false;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(oneHand,
                Is.EqualTo(new[]
                {
                    "whipitup_row_family=whipitup_family_whip/", "whipitup_row_rank=V3/", "whipitup_row_skill=Whips/",
                    "whipitup_row_weight=1.5 kg/", "whipitup_row_hands=whipitup_hands_one/"
                }));
            Assert.That(Rows(Filled(s).Groups[0]).Last(), Is.EqualTo("whipitup_row_hands=whipitup_hands_two/"));
        }
    }

    [Test]
    public void AttackRows_UseTheMultipliers_AndHaveNoMaxColumnWhenNothingGrows()
    {
        Assert.That(Rows(Filled(Stats()).Groups[1]),
            Is.EqualTo(new[]
            {
                "whipitup_dmg_slash=10/", "whipitup_row_knockback=60/", "whipitup_row_stagger=20/",
                "whipitup_row_stamina=0/", "whipitup_row_reach=4.5 m/"
            }));
    }

    [Test]
    public void ADamageTypeThatOnlyComesWithUpgrades_IsShown()
    {
        WeaponStats s = Stats();
        s.Damage.Add(new WeaponStats.DamageLine("fire", 0f, 2f));

        Assert.That(Rows(Filled(s).Groups[1]), Does.Contain("whipitup_dmg_fire=0/6"));
    }

    [TestCase(10f, 0f)]
    [TestCase(0f, 5f)]
    public void BleedingWithoutDamageOrTime_IsNotShown(float perSecond, float seconds)
    {
        WeaponStats s = Stats();
        s.BleedPerSecond = perSecond;
        s.BleedSeconds = seconds;

        Assert.That(Rows(Filled(s).Groups[1]), Has.None.StartsWith("whipitup_row_bleed"));
    }

    [Test]
    public void ARecipeWithOnlyAStationOrOnlyIngredients_IsStillShown()
    {
        WeaponStats onlyStation = Stats();
        WeaponStats onlyItems = Stats();
        onlyItems.Station = "";
        onlyItems.Ingredients.Add(new WeaponStats.IngredientLine("Resin", 2, 1));
        onlyItems.Ingredients.Add(new WeaponStats.IngredientLine("Wood", 5)); // no upgrades: only the amount
        onlyItems.Ingredients.Add(new WeaponStats.IngredientLine("Tin", 6, null));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Rows(Filled(onlyStation).Groups.Last()),
                Is.EqualTo(new[] { "whipitup_row_station=whipitup_station_value/" }));
            Assert.That(Rows(Filled(onlyItems).Groups.Last()),
                Is.EqualTo(new[]
                {
                    "whipitup_row_station=whipitup_station_value/",
                    "Resin=whipitup_ingredient_value/",
                    "Wood=5/",
                    "Tin=6/"
                }));
        }
    }

    [Test]
    public void AMissingTextTemplate_GivesAnEmptyValue()
    {
        WeaponInfo info = Weapon("Whip", 3);
        WeaponDetailsBuilder.Fill(info, Stats(), k => k == "whipitup_station_value" ? null : k);

        Assert.That(Rows(info.Groups.Last()), Is.EqualTo(new[] { "whipitup_row_station=/" }));
    }

    [Test]
    public void Details_LogWhatTheyShow()
    {
        var log = new List<string>();
        WeaponStats grows = Stats();
        grows.Durability = 200f;
        grows.DurabilityPerLevel = 50f;
        grows.Attack2 = new WeaponStats.AttackLine();
        WeaponInfo info = Filled(Stats(), log);
        bool six = WeaponDetailsBuilder.Fill(info, grows, Key, log.Add);
        WeaponDetailsBuilder.Fill(info, null, Key, log.Add);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(six, Is.True, "six groups with an attack 2");
            Assert.That(log, Is.EqualTo(new[]
            {
                "WeaponDetailsBuilder: Whip V3 'Whip 3': 5 group(s) [whipitup_group_general 5, " +
                "whipitup_group_attack1 5, whipitup_group_defence 3, whipitup_group_durability 2, " +
                "whipitup_group_crafting 1], 16 row(s), max quality 4, max column not needed",
                "WeaponDetailsBuilder: Whip V3 'Whip 3': 6 group(s) [whipitup_group_general 5, " +
                "whipitup_group_attack1 5, whipitup_group_attack2 6, whipitup_group_defence 3, " +
                "whipitup_group_durability 2, whipitup_group_crafting 1], 22 row(s), max quality 4, max column shown",
                "WeaponDetailsBuilder: Whip V3 'Whip 3' has no stats, no detail groups"
            }));
            Assert.That(info.QualityHeader + info.MaxQualityHeader, Is.Empty, "no headers without stats");
        }
    }

    [Test]
    public void Selection_StartsOnTheFirstWeaponOfTheList_AndLogsEveryDecision()
    {
        var log = new List<string>();
        var s = new WeaponSelection(new[] { Weapon("Flogger", 3), Weapon("Whip", 2) }, log.Add);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(s.Family + s.Rank, Is.EqualTo("Flogger3"));
            Assert.That(s.Set("Flogger", 3), Is.True);
            Assert.That(s.Set("Flogger", 4), Is.False);
            Assert.That(s.Set("Whip", 3), Is.False);
            Assert.That(s.SetFamily("Paddle"), Is.False);
            Assert.That(s.SetFamily("Whip"), Is.True);
            Assert.That(log, Is.EqualTo(new[]
            {
                "WeaponSelection: 2 weapon(s), start Flogger V3",
                "WeaponSelection: Flogger V3 is already selected, no change",
                "WeaponSelection: no weapon Flogger V4 in the list of 2, selection stays Flogger V3",
                "WeaponSelection: no weapon Whip V3 in the list of 2, selection stays Flogger V3",
                "WeaponSelection: family 'Paddle' has no weapons, selection stays Flogger V3",
                "WeaponSelection: Whip has no V3, taking its weakest V2",
                "WeaponSelection: Flogger V3 -> Whip V2"
            }));
        }
    }

    [Test]
    public void Catalog_LogsAnOffFamilyAndMissingStats()
    {
        var log = new List<string>();
        Func<string, bool> noWhips = f => f != "Whip";
        Func<string, int, WeaponStats> stats = (f, r) => f == "Paddle" && r == 1 ? null : Stats();
        List<WeaponInfo> list = WeaponCatalog.Build(k => "t", log.Add, stats, noWhips);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(list, Has.Count.EqualTo(14));
            Assert.That(log.Where(l => l.StartsWith("WeaponCatalog", StringComparison.Ordinal)), Is.EqualTo(new[]
            {
                "WeaponCatalog: no stats for Paddle V1 't' - its Details tab shows no numbers",
                "WeaponCatalog: Whip is off, its weapons are not listed",
                "WeaponCatalog: 14 weapon(s) built (3 families x 7 ranks, off families left out), 13 with details"
            }));
            Assert.That(WeaponCatalog.Build(k => "t", null, (_, _) => null, noWhips), Has.Count.EqualTo(14),
                "without a log nothing is written and nothing fails");
        }
    }

    [Test]
    public void Catalog_WithoutAStatsProvider_DoesNotMissStats_AndNamesAMissingText()
    {
        var log = new List<string>();
        WeaponCatalog.Build(k => k == "whipitup_whip_v1" ? "$" + k : "costs 5 $", log.Add);

        Assert.That(log, Is.EqualTo(new[]
        {
            "WeaponCatalog: no text for 'whipitup_whip_v1' (got '$whipitup_whip_v1')",
            "WeaponCatalog: 21 weapon(s) built (3 families x 7 ranks, off families left out), 0 with details"
        }));
    }

    [Test]
    public void AnimationVerdicts_SayWhatWasFound()
    {
        const string noReturn = " whip slot(s)) - the original controller did not come back";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(WhipAnimChecks.Clips(4, 4, 3, 3), Is.EqualTo("PASS: 4 of 4 body clip(s), 3 of 3 lash clip(s)"));
            Assert.That(WhipAnimChecks.Clips(1, 4, 2, 3),
                Is.EqualTo("FAIL: 1 of 4 body clip(s), 2 of 3 lash clip(s) - rebuild the bundle / check " +
                           "whip_lash_frames.txt"));
            Assert.That(WhipAnimChecks.Controller(true, true, true, true, 4, 4),
                Is.EqualTo("PASS: whip on the player (hand or back), whip clips active (4 of 4 slot(s) replaced)"));
            Assert.That(WhipAnimChecks.Controller(true, true, true, false, 4, 4),
                Is.EqualTo("FAIL: whip on the player but attached True, override False, 4 of 4 slot(s) replaced"));
            Assert.That(WhipAnimChecks.Controller(true, false, true, false, 2, 4),
                Is.EqualTo("FAIL: no whip on the player but attached True, override False (2" + noReturn));
            Assert.That(WhipAnimChecks.Swaps(6, 0, null),
                Is.EqualTo("PASS: 6 swap(s), every layer state carried over"));
            Assert.That(WhipAnimChecks.Swaps(6, 1, "idle"),
                Is.EqualTo("FAIL: 1 of 6 swap(s) lost layer states (last: idle)"));
        }
    }

    [Test]
    public void ThePoseSwitch_LogsBothWays()
    {
        var log = new List<string>();
        var pose = new ViewerPose(log.Add);
        pose.Toggle();
        pose.Toggle();

        Assert.That(log, Is.EqualTo(new[]
        {
            "ViewerPose: coiled -> straight (switch button, default coiled)",
            "ViewerPose: straight -> coiled (switch button, default coiled)"
        }));
    }
}
