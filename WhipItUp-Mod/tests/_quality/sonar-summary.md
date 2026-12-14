# SonarQube WhipItUp - OK (Medium/High impact issues: 0; Sonar server gate: ERROR)

Run 2026-12-14 04:15:07, http://localhost:9000/dashboard?id=WhipItUp

| Measure | Value |
|---|---|
| branch_coverage | 100.0 |
| bugs | 0 |
| code_smells | 51 |
| coverage | 100.0 |
| duplicated_lines_density | 0.2 |
| line_coverage | 100.0 |
| ncloc | 9687 |
| reliability_rating | 1.0 |
| security_hotspots | 0 |
| security_rating | 1.0 |
| sqale_rating | 1.0 |
| vulnerabilities | 0 |

## Open issues (51), most severe first

- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipAnimations.cs :87 - Loop should be simplified by calling Select(kv => kv.Value) (csharpsquid:S3267)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Sounds/WeaponSounds.cs :88 - Define a constant instead of using this literal 'WeaponSounds: '' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Configuration/ModSettings.cs :105 - Define a constant instead of using this literal 'Flogger' 6 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Sounds/ClipTools.cs :154 - Define a constant instead of using this literal '0.000' 7 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Configuration/ModSettings.cs :203 - Define a constant instead of using this literal 'Viewer' 12 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Configuration/ModSettings.cs :189 - Define a constant instead of using this literal 'Falls' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Sounds/ClipTools.cs :107 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Bootstrap/Plugin.cs :63 - Remove the unused local variable 'adminShared'. (csharpsquid:S1481)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Core/Ladder.cs :181 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipAnimations.cs :194 - Define a constant instead of using this literal 'WhipAnimations: ' 6 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Unity/Assets/WhipItUp_UI/Runtime/ViewerPose.cs :56 - Define a constant instead of using this literal 'coiled' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/FallChains.Step.cs :147 - Make 'Simulate' a static method. (csharpsquid:S2325)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Configuration/ModSettings.cs :411 - Define a constant instead of using this literal 'General' 7 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/WeaponFamily.cs :291 - Change return type to 'void'; not a single caller uses the returned value. (csharpsquid:S3241)
- [MINOR CODE_SMELL] WhipItUp-Unity/Assets/WhipItUp_UI/Runtime/ViewerPose.cs :56 - Define a constant instead of using this literal 'straight' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Unity/Assets/WhipItUp_UI/Runtime/WeaponSelection.cs :63 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipItems.cs :172 - Change return type to 'void'; not a single caller uses the returned value. (csharpsquid:S3241)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/Bleed.cs :73 - Define a constant instead of using this literal 'Bleed: '' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipAnimations.cs :133 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipClipSlots.cs :113 - Define a constant instead of using this literal '0.000' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Configuration/ModSettings.cs :32 - Define a constant instead of using this literal 'Sound' 9 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Sounds/ClipTools.cs :72 - Define a constant instead of using this literal 'ClipTools: ' 15 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/WeaponArt.cs :79 - Define a constant instead of using this literal 'WeaponArt: ' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipCoil.cs :168 - Define a constant instead of using this literal '0.000' 9 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Sounds/WeaponSounds.Prefabs.cs :53 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Testing/InGameTests.cs :109 - Define a constant instead of using this literal 'SKIP: the whip is off in the config' 5 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipItems.cs :96 - Define a constant instead of using this literal 'WhipItems: ' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Configuration/ModSettings.cs :61 - Define a constant instead of using this literal 'Paddle' 15 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipStand.cs :110 - Define a constant instead of using this literal '0.000' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Configuration/ModSettings.cs :415 - Define a constant instead of using this literal 'Enable' 5 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Domain/HitStopMath.cs :35 - Extract this nested code block into a separate method. (csharpsquid:S1199)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/WeaponFamily.cs :164 - Define a constant instead of using this literal 'Items: ' 10 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Unity/Assets/WhipItUp_UI/Runtime/WeaponSelection.cs :32 - Define a constant instead of using this literal 'WeaponSelection: ' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipAnimations.cs :353 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Sounds/ClipTools.cs :202 - Define a constant instead of using this literal ') - used unchanged' 6 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/FallChains.Step.cs :197 - Make 'PointBones' a static method. (csharpsquid:S2325)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipClipSlots.cs :134 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Features/Whip/Infrastructure/WhipAnimations.Swap.cs :16 - Change return type to 'void'; not a single caller uses the returned value. (csharpsquid:S3241)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/Bleed.cs :18 - Rename class 'SE_WhipItUpBleed' to match pascal case naming rules, consider using 'SeWhipItUpBleed'. (csharpsquid:S101)
- [MINOR CODE_SMELL] WhipItUp-Mod/src/Shared/Weapons/IconPoseBaker.cs :108 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponCatalogTests.cs :31 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponNamesTests.cs :69 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponNamesTests.cs :43 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponDetailsBuilderTests.cs :260 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/ViewerMathTests.cs :188 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponNamesTests.cs :44 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/ViewerPoseTests.cs :68 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponNamesTests.cs :68 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponDetailsBuilderTests.cs :318 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponSelectionTests.cs :156 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] WhipItUp-Mod/tests/Unit/WeaponCatalogTests.cs :68 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
