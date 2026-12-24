# WhipItUp

Three weapon families, the **Paddle**, the **Flogger** and the **Whip**, each in seven ranks from the Meadows to the Mountains and beyond, plus a new **Whips** skill.

*Requested by MissBeaHive from twitch.tv.*

## Features
- **Paddle** (Clubs skill): blunt damage. Second attack: a heavy back-handed swing (x2.5).
- **Flogger** (Whips skill): slash damage and bleeding. Second attack: a heavy overhead strike (x2.5).
- **Whip** (Whips skill): slash damage, bleeding and almost twice the reach of a club (4.8 m). A three-hit combo with its own animations; the last hit deals double damage. Second attack: the lash wraps around an enemy up to 5 m away and pulls it to you (x2).
- **Bleeding:** once a second for 5 seconds; armour and resistances do not reduce it. A creature has one bleeding at a time, also when a weapon of another KydlDev mod hits it.
- **Weapon viewer (F6):** every weapon in 3D, with its stats, attacks and costs.

## Weapons

| Rank | Station | Paddle | Flogger / Whip (slash + bleed per second) | Materials |
|---|---|--:|--:|---|
| V1 | Workbench 1 | 30 | 20 + 10 | 10 Leather scraps, 2 Resin, 5 Wood, 6 Tin |
| V2 | Workbench 2 | 40.5 | 28 + 12.5 | 10 Deer hide, 2 Bronze, 5 Fine wood, 6 Copper |
| V3 | Forge 1 | 54.8 | 39.2 + 15.6 | 10 Bear hide, 2 Surtling core, 5 Core wood, 6 Bronze |
| V4 | Forge 2 | 74.4 | 54.9 + 19.5 | 10 Wolf pelt, 2 Obsidian, 5 Fine wood, 6 Iron |
| V5 | Forge 3 | 101.3 | 76.8 + 24.4 | 10 Lox pelt, 2 Tar, 5 Ancient bark, 6 Black metal |
| V6 | Black forge 1 | 138.1 | 107.6 + 30.5 | 10 Asksvin hide, 2 Charred bone, 5 Blackwood, 6 Flametal |
| V7 | Black forge 2 | 188.7 | 150.6 + 38.2 | 10 Moose hide, 2 Seal hide, 5 Frostwood, 6 Gold |

Up to quality 4, +6 damage and +40 durability per level (durability 200 to 500). The Details tab in F6 shows what each upgrade costs.

## Settings
Press **F6** and pick WhipItUp, or edit `BepInEx/config/com.kydldev.WhipItUp.cfg`.

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | The whole mod, also while playing |
| Enable Paddle, Enable Flogger, Enable Whip | true | One weapon family (needs a game restart) |
| Enable Viewer | true | The viewer and details tabs |
| Recipe - (each weapon) | see the table | Station, station level, amount and materials (admin only, applies at once) |
| DebugLog / Enable | false | Detailed log lines for bug reports |

Materials are written as `LeatherScraps:10:5, Resin:2:1`: prefab name, amount to craft, amount to upgrade. The FAQ on the mod page explains it in full.

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Every player and the server need WhipItUp and KydlCore, in exactly the same version.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
