#Note

Mod requested by MissBeaHive from twitch.tv

# WhipItUp

Three new weapon families for Valheim, the **Paddle**, the **Flogger** and the **Whip**, each in seven colour ranks from the
Meadows to the Mountains, plus a new **Whips** skill. The whip has its own animations, a lash that coils in your hand and snaps
out when you attack, and a second attack that wraps the lash around an enemy and pulls it toward you.

## Features
- **21 craftable weapons**: Paddle, Flogger and Whip in seven ranks (V1 to V7), each rank with its own colours and name.
- **Paddle** (Clubs skill): blunt damage. Attack 2 is a heavy back-handed swing with a wrist roll (x2.5 damage).
- **Flogger** (Whips skill): slash damage plus bleeding (5 s). Attack 2 is a heavy overhead strike (x2.5 damage).
- **Whip** (Whips skill): slash damage plus bleeding, and almost twice the reach of a club (4.8 m).
  - Attack 1 is a three-hit combo with its own animations: side flick, backhand and an overhand finisher (x2 damage).
  - Attack 2 wraps the lash around the enemy's body and pulls it toward you (x2 damage, 5 m).
  - The lash coils in your hand while idle, cracks at full extension, and hit sounds play once per swing.
- **Whips skill**: a new skill that levels with the flogger and the whip.
- **Weapon viewer (KY hub, F6)**: look at every weapon in 3D (rotate, pan, zoom; the whip coiled or straight) and read its stats,
  attacks and recipe for every quality level.

## Weapons
All weapons: max quality 4, +6 damage per level, durability 200 to 500 (+40 per level).

| Rank | Station | Paddle (blunt) | Flogger / Whip (slash + bleed per s) | Materials to craft (upgrade to quality 2 / 3 / 4) |
|------|---------|----------------|--------------------------------------|--------------------------|
| V1 | Workbench 1 | 30 | 20 + 10 | 10 Leather scraps (5/10/20), 2 Resin (1/2/4), 5 Wood (3/6/12), 6 Tin (2/2/2) |
| V2 | Workbench 2 | 40.5 | 28 + 12.5 | 10 Deer hide (5/10/20), 2 Bronze (1/2/4), 5 Fine wood (3/6/12), 6 Copper (2/2/2) |
| V3 | Forge 1 | 54.8 | 39.2 + 15.6 | 10 Bear hide (5/10/20), 2 Surtling core (1/2/4), 5 Core wood (3/6/12), 6 Bronze (2/2/2) |
| V4 | Forge 2 | 74.4 | 54.9 + 19.5 | 10 Wolf pelt (5/10/20), 2 Obsidian (1/2/4), 5 Fine wood (3/6/12), 6 Iron (2/2/2) |
| V5 | Forge 3 | 101.3 | 76.8 + 24.4 | 10 Lox pelt (5/10/20), 2 Tar (1/2/4), 5 Ancient bark (3/6/12), 6 Black metal (2/2/2) |
| V6 | Black forge 1 | 138.1 | 107.6 + 30.5 | 10 Asksvin hide (5/10/20), 2 Charred bone (1/2/4), 5 Blackwood (3/6/12), 6 Flametal (2/2/2) |
| V7 | Black forge 2 | 188.7 | 150.6 + 38.2 | 10 Moose hide (5/10/20), 2 Seal hide (1/2/4), 5 Frostwood (3/6/12), 6 Gold (2/2/2) |

The F6 menu shows the exact numbers of every weapon at every quality level.

## How to use
- Craft the weapons at the workbench, forge or black forge (see the table); they show up once you know the materials.
- Press **F6** to open the KY hub (KydlCore); the WhipItUp tabs hold the weapon viewer, the details and the settings.

## Configuration
`BepInEx/config/com.kydldev.WhipItUp.cfg` (or the in-game configuration manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| General | Enable Paddle | true | Paddle family (restart the game after changing) |
| General | Enable Flogger | true | Flogger family and the Whips skill (restart the game after changing) |
| General | Enable Whip | true | Whip family and the Whips skill (restart the game after changing) |
| General | Enable Viewer | true | Weapon viewer and details tabs in the KY hub |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |
| Recipe - (each weapon) | Crafting station, Station level, Amount, Resources | the table above | One section per weapon: where it is crafted and what it costs (`Resources` is a list like `Leather scraps:10, Resin:2`) (admin only) |

Each recipe section has `Crafting station`, `Station level`, `Amount` and `Resources` (a list like `Wood:10, Stone:5`; an item name or its prefab name). Only an admin can change them; other players get the admin's values. Changes apply while the game runs, to the open build menu too. The materials in the Weapons table are the defaults.

Edits to the file are picked up while the game runs.

## Translation

WhipItUp writes `config/WhipItUp/translation/English.json` the first time the game starts (KydlCore 1.3.0). It lists the in-game texts and the settings page texts (section names, setting names and descriptions; the `.cfg` file itself stays English). To play it in your language, copy that file to `German.json`, `French.json` or the name of your language, and translate the right-hand side of each line. A line you leave out stays English. KydlCore's page has the list of language names.

## Multiplayer
Every player (and the server) needs WhipItUp and KydlCore, and the versions must match exactly (the mod checks this on connect). Weapons and the Whips skill are shared world state, so a player without the mod cannot join.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
