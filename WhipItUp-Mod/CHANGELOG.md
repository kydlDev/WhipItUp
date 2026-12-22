# Changelog

## 2.0.4

### Changed
- Needs KydlCore 1.3.0 or newer. KydlCore 1.3.0 writes `config/WhipItUp/translation/English.json` when the game starts; to translate the mod, copy it to `German.json`, `French.json` and so on and translate the right-hand side. A line you leave out stays English.
- The name and the tooltip of the Bleeding effect are in the translation table now (they were fixed English text).
- Bleeding and the 3D view of the F6 page are the shared ones of KydlCore. A creature has one bleeding at a time, also when a weapon of another KydlDev mod (Riding Crop) hits it.
- Controller: the mod has no keys or menus of its own besides the game's attack buttons and KydlCore's hub, which already work with a controller, so nothing needed a new controller path.
- The settings page (F6) shows every section name, setting name and description in your language too: they are in `English.json` next to the other texts, and the `.cfg` file itself stays English.
- Every caught error is written to the log with its exact error, and the code was cleaned and checked with the same rules as KydlCore.
- Every weapon has recipe settings on the F6 page: crafting station, station level, amount and resources (for example `Wood:10, Stone:5`). Changes apply without a restart. The default recipes are unchanged. Only an admin can change them; other players get the admin's values.

### Testing
- Unit tests: 163 passed (the tests of the 3D view moved to KydlCore with its code).
- Integration tests: 65 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 14 tests per run, run 3 times in a row on the release build, all green.
- Visual tests: 4 (pictures of the 4 hub pages General, Viewer, Details and DebugLog, looked at in the test run: texts, values and the 3D weapon are right and nothing is cut off; only the first screen of the Details page is photographed).
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Static analysis (SonarQube): no Medium or High issues.

## 2.0.3

### Changed
- Needs KydlCore 1.2.1 or newer (it checks that no item shows a bare name or a wrong or shared icon).

### Fixed
- Whips, floggers and paddles had wrong, near-identical inventory icons. The 21 icons are now made in Unity (whips coiled, floggers hanging, paddles tilted, one colour per rank), packed in the mod's asset bundle and loaded from it. Nothing is rendered while the game runs any more.

### Testing
- The icon test also checks that every weapon has a real name and description (no `[key]`) and an icon of its own, and that the test run logged no errors.
- Unit tests: 175 passed.
- Integration tests: 46 passed.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 1 (screenshots of icons and views, looked at in the test run).

## 2.0.2

### Changed
- The BepInExPack dependency is now 5.4.2360 (the latest on Hexium), the same as KydlCore.
- Needs KydlCore 1.2.0 or newer (the version check on joining a server comes from KydlCore, as before: everyone must have the mod, same version).
- Debug log (`[DebugLog] Enable`): much more detailed. Every step says what it did and with which values, every early stop says why, and frequent lines are throttled so the log stays readable.

### Fixed
- The name of the Whips skill showed as `skill_-<number>` when the skill went up a level; it shows now (fixed in KydlCore 1.2.0, which this version needs).

### Docs
- The FAQ has 12 questions.

### Testing
- Unit tests: 175 passed.
- Integration tests: 46 passed.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 5.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 1 (screenshots of icons and views, looked at in the test run).

## 2.0.1

- Changed: the menus of this mod take their text sizes, text colours and font from KydlCore. Needs KydlCore 1.1.1 or newer.
- Changed: all the **Enable** switches are now together in `[General]` and have new names: `Enable Mod` (was `EnableAll`) and `Enable Paddle`, `Enable Flogger`, `Enable Whip`, `Enable Viewer` (each was `Enable` in its own section). The values you had set are taken over; the old entries are removed from your config file.
- Changed: `Enable Mod` is now the first setting of `[General]`, in the F1 menu and in the F6 hub (your value is taken over).

### Testing
- Unit tests: 175 passed. Integration tests: 38 passed.
- Property-based tests (FsCheck, included in the unit tests above): 5 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 5.
- Static analysis (SonarQube): no Medium or High issues.
- In game with DrakesTestLab: the full suite of 10 tests per run, run 3 times in a row on the release build, all green (the release requirement).

## 2.0.0
- Tested in game with the full TestLab suite (10 tests): 3 green runs in a row on 2026-11-05, plus the ecosystem run with all 12 KydlDev mods loaded together.
- Ported to the KydlDev layout (KydlCore feature switches, new source layout, TestLab suites). No gameplay change. Checked in game on 2026-11-04 (clean start and quit with all mods loaded, no errors from this mod).
- Network check is now `EveryoneMustHaveMod` with exact version match (Patch level; it was Minor).
- Breaking: WhipItUp now needs the KydlCore mod (hard dependency). Install KydlCore as well.
- The menu is now tabs (Viewer, Details, Settings) in the KY hub window of KydlCore (F6); the own menu window and the `[General] MenuKey` setting are gone.
- New config switches: `[General] EnableAll`, `[Paddle] Enable`, `[Flogger] Enable`, `[Whip] Enable`, `[Viewer] Enable`. A switched-off weapon family is not registered at all (restart the game after changing it); the viewer tabs are hidden when the viewer is off.
- `[DebugLog] Enable` writes detailed lines to the BepInEx log.

## 1.0.1
- Whips placed on an item stand or an armor stand now hang coiled instead of as a loose lash.
- On item stands the coiled whip lies flat on the stand, centred, and clear of the ground stand's block.

## 1.0.0
- First release.
- Paddle, Flogger and Whip in seven ranks each (21 weapons), crafted at the workbench, forge and black forge; the rank metal
  costs 6 to craft and a flat 2 for every upgrade.
- New Whips skill (flogger and whip).
- Whip: own attack animations (side flick, backhand, overhand finisher), keyed lash, coiled in the hand while idle, crack sound
  at full extension, one hit sound per swing, attack 2 wraps the enemy's body and pulls it in (x2 damage), shorter hit pause.
- F6 menu: 3D weapon viewer and full weapon details.

## 0.1.0
- Development version (2026-10-21 to 2026-10-24), not released.
