// ModSettings.cs - All settings in one place (user rule, every mod)

using System;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using BepInEx.Configuration;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using WhipItUp.Ui;

namespace WhipItUp;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
internal static class ModSettings
{
    private const int Number2 = 2;
    private const float Epsilon6 = 1e-6f;

    // --- dev-only fixed values (Tunables): not in the config file, KydlTools changes them for testing
    // ----------------------------------- Weapon sounds (whoosh = swing, slap = hit). Live: a change applies to the
    // next sound played.
    internal static readonly Tunable<float> WhooshVolume =
        new("Sound", "WhooshVolume", 1f, 0f, 3f, "Swing (whoosh) volume 0..1.");

    internal static readonly Tunable<float> SlapVolume = new("Sound", "SlapVolume", 2.2f, 0f, 3f,
        "Hit (slap) volume (user setting 2.2; the game plays anything above 1 at full volume - SlapGain makes it " +
        "louder still).");

    internal static readonly Tunable<float> WhooshGain = new("Sound", "WhooshGain", 1.5f, 0.5f, 3f,
        "Loudness multiplier on the whoosh data (above ~0.7 peaks are soft-limited).");

    internal static readonly Tunable<float> SlapGain = new("Sound", "SlapGain", 1f, 0.5f, 3f,
        "Loudness multiplier on the slap data (1 = the file as it is; more squashes the peaks).");

    internal static readonly Tunable<float> FloggerSlapVolume = new("Sound", "FloggerSlapVolume", 1f, 0f, 3f,
        "Flogger hit volume (the file is played as it is).");

    internal static readonly Tunable<bool> FloggerSlapSync = new("Sound", "FloggerSlapSync", true,
        "Start the flogger hit sound at its impact (skips the lead-in at playback, the file is not changed).");

    internal static readonly Tunable<float> WhipSlapVolume = new("Sound", "WhipSlapVolume", 1f, 0f, 3f,
        "Whip hit volume (the file is played as it is).");

    internal static readonly Tunable<bool> WhipSlapSync = new("Sound", "WhipSlapSync", true,
        "Start the whip hit sound at its impact (skips the lead-in at playback, the file is not changed).");

    internal static readonly Tunable<bool> SlapTrim = new("Sound", "SlapTrim", true,
        "Cut the quiet 50 ms lead-in of the slap so it lands on the hit (also normalises it).");

    // Paddle in the hand (degrees around the model's own axes; grip in metres along the handle, + = hand toward the
    // blade; scale 1 = as modelled, 0.65 m)
    internal static readonly Tunable<float> PaddleRotX = new("Paddle", "RotationX", 270f, -360f, 360f,
        "Paddle model rotation X (degrees) in the hand.");

    internal static readonly Tunable<float> PaddleRotY = new("Paddle", "RotationY", 180f, -360f, 360f,
        "Paddle model rotation Y (degrees) in the hand.");

    internal static readonly Tunable<float> PaddleRotZ = new("Paddle", "RotationZ", 0f, -360f, 360f,
        "Paddle model rotation Z (degrees) in the hand.");

    internal static readonly Tunable<float> PaddleGrip = new("Paddle", "GripOffset", 0.15f, -0.3f, 0.3f,
        "Metres the hand sits from the middle of the grip (+ = toward the blade).");

    internal static readonly Tunable<float> PaddleScale = new("Paddle", "Scale", 1f, 0.5f, 2f,
        "Paddle model scale (1 = 0.65 m as modelled).");

    // Paddle attack 2 (mace_secondary + wrist roll, T-005). Times = normalised clip time 0..1. Live.
    internal static readonly Tunable<float> BackhandAngle = new("Paddle", "BackhandAngle", 90f, -360f, 360f,
        "Wrist roll in degrees during attack 2 (0 = no roll, negative = the other way).");

    internal static readonly Tunable<float> BackhandAxisX =
        new("Paddle", "BackhandAxisX", 0f, -1f, 1f, "Roll axis X in the hand bone's own space.");

    internal static readonly Tunable<float> BackhandAxisY = new("Paddle", "BackhandAxisY", 1f, -1f, 1f,
        "Roll axis Y in the hand bone's own space (Y = along the forearm on Valheim's rig).");

    internal static readonly Tunable<float> BackhandAxisZ =
        new("Paddle", "BackhandAxisZ", 0f, -1f, 1f, "Roll axis Z in the hand bone's own space.");

    internal static readonly Tunable<float> BackhandInStart =
        new("Paddle", "BackhandInStart", 0.30f, 0f, 1f, "Clip time where the roll starts.");

    internal static readonly Tunable<float> BackhandInFull = new("Paddle", "BackhandInFull", 0.45f, 0f, 1f,
        "Clip time where the roll is complete (just before the swing).");

    internal static readonly Tunable<float> BackhandOutStart = new("Paddle", "BackhandOutStart", 0.68f, 0f, 1f,
        "Clip time where the roll starts to unwind (after the hit).");

    internal static readonly Tunable<float> BackhandOutEnd = new("Paddle", "BackhandOutEnd", 0.85f, 0f, 1f,
        "Clip time where the hand is back to normal.");

    internal static readonly Tunable<float> BackhandStaminaFactor = new("Paddle", "BackhandStaminaFactor", 1.75f, 0.5f,
        3f, "Attack 2 stamina = rank attack-1 stamina x this (the Flametal mace: 28 / 16). Game restart.");

    // Flogger in the hand (same meaning as the paddle values; falls point along the model's +Y)
    internal static readonly Tunable<float> FloggerRotX = new("Flogger", "RotationX", 270f, -360f, 360f,
        "Flogger model rotation X (degrees) in the hand.");

    internal static readonly Tunable<float> FloggerRotY = new("Flogger", "RotationY", 180f, -360f, 360f,
        "Flogger model rotation Y (degrees) in the hand.");

    internal static readonly Tunable<float> FloggerRotZ = new("Flogger", "RotationZ", 0f, -360f, 360f,
        "Flogger model rotation Z (degrees) in the hand.");

    internal static readonly Tunable<float> FloggerGrip = new("Flogger", "GripOffset", 0.15f, -0.3f, 0.3f,
        "Metres the hand sits from the middle of the grip (+ = toward the falls).");

    internal static readonly Tunable<float> FloggerScale =
        new("Flogger", "Scale", 1f, 0.5f, 2f, "Flogger model scale (1 = 0.76 m as modelled).");

    // Whip in the hand + lash behaviour (WhipMotion). Live unless marked "game restart".
    internal static readonly Tunable<float> WhipRotX = new("Whip", "RotationX", 270f, -360f, 360f,
        "Whip model rotation X (degrees) in the hand.");

    internal static readonly Tunable<float> WhipRotY = new("Whip", "RotationY", 180f, -360f, 360f,
        "Whip model rotation Y (degrees) in the hand.");

    internal static readonly Tunable<float> WhipRotZ = new("Whip", "RotationZ", 0f, -360f, 360f,
        "Whip model rotation Z (degrees) in the hand.");

    internal static readonly Tunable<bool> WhipCustomAnimations = new("Whip", "CustomAnimations", true,
        "Whip attacks play the whip's own clips with the keyed lash (T-013); off = the club / spear clips with the " +
        "physics lash. Applies the next time a whip is equipped.");

    internal static readonly Tunable<float> WhipGrip = new("Whip", "GripOffset", 0.11f, -0.3f, 0.3f,
        "Metres the hand sits from the middle of the grip (+ = toward the lash).");

    internal static readonly Tunable<float> WhipScale = new("Whip", "Scale", 1.5f, 0.5f, 2.5f,
        "Whip model scale (user default 1.5 = 2.7 m lash; 1 = 1.8 m as modelled).");

    internal static readonly Tunable<float> WhipReach = new("Whip", "Reach", 4.8f, 1f, 8f,
        "Attack 1 range in metres (club: 2.4). Game restart.");

    internal static readonly Tunable<float> WhipGrabRange = new("Whip", "GrabRange", 5f, 1f, 10f,
        "Attack 2 range in metres: an enemy within it gets the lash around the body and is pulled in. Game restart.");

    internal static readonly Tunable<float> WhipHitStop = new("Whip", "HitStop", 0.05f, 0f, 0.15f,
        "How long your swing pauses when a whip hit lands, in seconds (game default for every melee weapon: 0.15; 0 " +
        "= no pause; T-019).");

    internal static readonly Tunable<float> WhipGrabDamage = new("Whip", "GrabDamage", 2f, 0.5f, 5f,
        "Attack 2 damage as a multiple of attack 1 (2 = twice the damage of a normal hit; T-017 / D-061). Game " +
        "restart.");

    internal static readonly Tunable<float> WhipGrabAngle =
        new("Whip", "GrabAngle", 25f, 5f, 90f, "Attack 2 cone in degrees. Game restart.");

    internal static readonly Tunable<float> WhipPullForce = new("Whip", "PullForce", 80f, 0f, 300f,
        "How hard attack 2 pulls the enemy toward you (push force; heavy enemies move less).");

    internal static readonly Tunable<float> WhipGrabSeconds = new("Whip", "GrabSeconds", 0.9f, 0.1f, 3f,
        "How long the lash stays wrapped around the body (visual).");

    internal static readonly Tunable<float> WhipGrabPull =
        new("Whip", "GrabPull", 25f, 1f, 60f, "How fast the lash snaps around the body (1/s).");

    internal static readonly Tunable<float> WhipGrabRadius = new("Whip", "GrabRadius", 0.14f, 0.05f, 0.5f,
        "Least radius of the wrap around the grabbed body (m); bigger creatures use their own body radius.");

    internal static readonly Tunable<float> WhipLashStiffness = new("Whip", "LashStiffness", 6f, 0f, 20f,
        "While attacking: pull toward the straight lash (1/s; higher = snappier).");

    internal static readonly Tunable<float> WhipLashGravity = new("Whip", "LashGravity", 2f, 0f, 5f,
        "While attacking: gravity on the lash (x Falls Gravity).");

    internal static readonly Tunable<float> WhipCoilPull = new("Whip", "CoilPull", 40f, 1f, 80f,
        "While idle: pull into the coil (1/s; 40+ = it snaps into the coil).");

    internal static readonly Tunable<float> WhipCoilReturnSeconds = new("Whip", "CoilReturnSeconds", 0.3f, 0.05f, 2f,
        "Time after an attack until the lash is fully coiled again.");

    internal static readonly Tunable<float> WhipCoilRadius =
        new("Whip", "CoilRadius", 0.18f, 0.08f, 0.5f, "Coil loop radius in metres (world size).");

    internal static readonly Tunable<float> WhipCoilDrop = new("Whip", "CoilDrop", 0f, -0.5f, 0.5f,
        "Slides the coil along the handle in metres (negative = back toward the hand; the first bones stay at the " +
        "collar).");

    // Fall physics (FallChains: springs + gravity on the fall bones). Live.
    internal static readonly Tunable<float> FallGravity = new("Falls", "Gravity", 9.8f, 0f, 20f,
        "Downward pull on the falls (m/s2; the world's is 9.81).");

    internal static readonly Tunable<float> FallStiffness = new("Falls", "Stiffness", 0.03f, 0f, 2f,
        "Pull back toward the straight rest shape per second (0 = fully limp; above ~1 the falls stop hanging).");

    internal static readonly Tunable<float> FallDamping = new("Falls", "Damping", 0.08f, 0f, 0.5f,
        "Velocity lost per frame (0..1; higher = calmer falls).");

    internal static readonly Tunable<float> FallInertia = new("Falls", "Inertia", 0.6f, 0f, 1f,
        "How much of the hand's motion the falls lag behind (0 = rigid, 1 = full).");

    // Viewer tab of the F6 menu (T-015 S5): ranges = ViewerSettings (shared with the Unity preview). Read when the menu
    // opens.
    internal static readonly Tunable<float> ViewerRotateSpeed = new("Viewer", "RotateSpeed",
        ViewerSettings.RotateSpeedDefault, ViewerSettings.RotateSpeedMin, ViewerSettings.RotateSpeedMax,
        "Degrees the weapon turns per UI pixel you drag.");

    internal static readonly Tunable<float> ViewerZoomStep = new("Viewer", "ZoomStep", ViewerSettings.ZoomStepDefault,
        ViewerSettings.ZoomStepMin, ViewerSettings.ZoomStepMax,
        "Magnification factor per mouse-wheel notch or +/- press (1.2 = 20 % closer).");

    internal static readonly Tunable<float> ViewerZoomMax = new("Viewer", "ZoomMax", ViewerSettings.ZoomMaxDefault,
        ViewerSettings.ZoomMaxMin, ViewerSettings.ZoomMaxMax,
        "Most magnification (x times; 1 = the whole weapon fits the frame).");

    internal static readonly Tunable<float> ViewerZoomMin = new("Viewer", "ZoomMin", ViewerSettings.ZoomMinDefault,
        ViewerSettings.ZoomMinMin, ViewerSettings.ZoomMinMax,
        "Least magnification (x times; below 1 the weapon is smaller than the frame).");

    internal static readonly Tunable<float> ViewerPitchLimit = new("Viewer", "PitchLimit",
        ViewerSettings.PitchLimitDefault, ViewerSettings.PitchLimitMin, ViewerSettings.PitchLimitMax,
        "Degrees the view may tilt up or down.");

    internal static readonly Tunable<float> ViewerFrameHeight = new("Viewer", "FrameHeight",
        ViewerSettings.FrameHeightDefault, ViewerSettings.FrameHeightMin, ViewerSettings.FrameHeightMax,
        "Height of the 3D view in UI pixels (1080p reference; reopen the menu to apply).");

    internal static readonly Tunable<float> ViewerMargin = new("Viewer", "Margin", ViewerSettings.MarginDefault,
        ViewerSettings.MarginMin, ViewerSettings.MarginMax, "Room around the weapon at zoom 1 (0.08 = 8 %).");

    internal static readonly Tunable<float> ViewerStartYaw = new("Viewer", "StartYaw", ViewerSettings.StartYawDefault,
        ViewerSettings.StartYawMin, ViewerSettings.StartYawMax, "Degrees the default view (and Reset) is turned.");

    internal static readonly Tunable<float> ViewerStartPitch = new("Viewer", "StartPitch",
        ViewerSettings.StartPitchDefault, ViewerSettings.StartPitchMin, ViewerSettings.StartPitchMax,
        "Degrees the default view (and Reset) looks down on the weapon.");

    internal static readonly Tunable<float> ViewerPanSpeed = new("Viewer", "PanSpeed", ViewerSettings.PanSpeedDefault,
        ViewerSettings.PanSpeedMin, ViewerSettings.PanSpeedMax,
        "How far the weapon moves per pixel you right-drag (x times; 1 = it follows the mouse exactly).");

    internal static readonly Tunable<float> ViewerPanLimit = new("Viewer", "PanLimit", ViewerSettings.PanLimitDefault,
        ViewerSettings.PanLimitMin, ViewerSettings.PanLimitMax,
        "Farthest the weapon may be moved from the middle, in view heights at zoom 1 (0.8 = about half a weapon " +
        "length).");

    static ModSettings()
    {
        foreach (Tunable<float> t in new[] { PaddleRotX, PaddleRotY, PaddleRotZ, PaddleGrip, PaddleScale })
        {
            t.SettingChanged += (s, e) =>
            {
                ModLog.Verbose("Config: paddle alignment " + (Tunable<float>)s);
                PaddleAlignmentChanged?.Invoke(null, EventArgs.Empty);
            };
        }

        foreach (Tunable<float> t in new[] { WhipRotX, WhipRotY, WhipRotZ, WhipGrip, WhipScale })
        {
            t.SettingChanged += (s, e) =>
            {
                ModLog.Verbose("Config: whip alignment " + (Tunable<float>)s);
                WhipAlignmentChanged?.Invoke(null, EventArgs.Empty);
            };
        }

        foreach (Tunable<float> t in new[] { FloggerRotX, FloggerRotY, FloggerRotZ, FloggerGrip, FloggerScale })
        {
            t.SettingChanged += (s, e) =>
            {
                ModLog.Verbose("Config: flogger alignment " + (Tunable<float>)s);
                FloggerAlignmentChanged?.Invoke(null, EventArgs.Empty);
            };
        }
    }

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    // [Paddle] / [Flogger] / [Whip] / [Viewer]: one Enable per functionality (D-074)
    internal static ConfigEntry<bool> PaddleEnable { get; private set; }
    internal static ConfigEntry<bool> FloggerEnable { get; private set; }
    internal static ConfigEntry<bool> WhipEnable { get; private set; }
    internal static ConfigEntry<bool> ViewerEnable { get; private set; }

    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects, no menus; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// A functionality is on only when EnableMod AND its own Enable are on (D-074; the rule itself is Functions.IsOn).
    internal static bool PaddleOn => Functions.IsOn(On, PaddleEnable == null || PaddleEnable.Value);

    internal static bool FloggerOn => Functions.IsOn(On, FloggerEnable == null || FloggerEnable.Value);
    internal static bool WhipOn => Functions.IsOn(On, WhipEnable == null || WhipEnable.Value);

    /// The Whips skill belongs to the flogger and the whip: it is registered when at least one of them is on
    /// (Functions.SkillNeeded).
    internal static bool SkillOn => Functions.SkillNeeded(FloggerOn, WhipOn);

    internal static bool ViewerOn => Functions.IsOn(On, ViewerEnable == null || ViewerEnable.Value);

    /// Are the viewer / details tabs shown in the hub?
    internal static bool ViewerShown => Functions.ViewerShown(ViewerOn, PaddleOn, FloggerOn, WhipOn);

    internal static Vector3 BackhandAxis
    {
        get
        {
            var v = new Vector3(BackhandAxisX.Value, BackhandAxisY.Value, BackhandAxisZ.Value);
            return v.sqrMagnitude > Epsilon6 ? v.normalized : Vector3.up;
        }
    }

    internal static Vector3 PaddleRotation => new(PaddleRotX.Value, PaddleRotY.Value, PaddleRotZ.Value);
    internal static Vector3 FloggerRotation => new(FloggerRotX.Value, FloggerRotY.Value, FloggerRotZ.Value);
    internal static Vector3 WhipRotation => new(WhipRotX.Value, WhipRotY.Value, WhipRotZ.Value);

    /// Is that weapon family on (Paddle / Flogger / Whip)?
    internal static bool FamilyOn(string family)
    {
        bool familyOn = Functions.FamilyOn(family, PaddleOn, FloggerOn, WhipOn);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.FamilyOn: returns {familyOn} (line 314)");
        }

        return familyOn;
    }

    /// Raised when any paddle alignment Tunable changes (KydlTools): the visuals are re-aligned live.
    internal static event EventHandler PaddleAlignmentChanged;

    internal static event EventHandler FloggerAlignmentChanged;
    internal static event EventHandler WhipAlignmentChanged;

    /// The viewer values as the menu uses them (read fresh at every menu open, so KydlTools changes apply on the next
    /// open).
    internal static ViewerSettings Viewer()
    {
        var v = new ViewerSettings
        {
            RotateSpeed = ViewerRotateSpeed.Value,
            ZoomStep = ViewerZoomStep.Value,
            ZoomMax = ViewerZoomMax.Value,
            ZoomMin = ViewerZoomMin.Value,
            PitchLimit = ViewerPitchLimit.Value,
            FrameHeight = ViewerFrameHeight.Value,
            Margin = ViewerMargin.Value,
            StartYaw = ViewerStartYaw.Value,
            StartPitch = ViewerStartPitch.Value,
            PanSpeed = ViewerPanSpeed.Value,
            PanLimit = ViewerPanLimit.Value
        };
        v.Clamp(ModLog.Verbose);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Viewer(): viewer settings read, {v != null}");
        }

        return v;
    }

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    [SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
        Justification = "BepInEx 5 builds differ in whether OrphanedEntries is public; it is only read")]
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old(c={c})");
        }

        // OrphanedEntries is not a public member of every BepInEx 5 build (ConfigTools.DropRemoved reaches it the same
        // way)
        PropertyInfo orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += Number2)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            bool b;
            if (dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out b))
            {
                bool oldResult = b;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ModSettings.Old: returns {oldResult} (line 373)");
                }

                return oldResult;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old: returns true (line 384) - inputs (c={c})");
        }

        return true;
    }

    /// Expected outcome: every player entry is bound (returns that check).
    internal static bool Bind(ConfigFile c)
    {
        string[]
            savedLines =
                ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        EnableMod = c.Bind("General", "Enable Mod", Old(c, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First(
                "Switches the whole mod on / off while playing. Off: no effects and no menus from this mod; things " +
                "already built stay in the world."));
        PaddleEnable = c.Bind("General", "Enable Paddle", Old(c, "Paddle", "Enable"),
            "The Paddle weapons (7 ranks, Clubs skill). Off: they are not added to the game. Needs a game restart.");
        FloggerEnable = c.Bind("General", "Enable Flogger", Old(c, "Flogger", "Enable"),
            "The Flogger weapons (7 ranks, Whips skill). Off: they are not added to the game. Needs a game restart.");
        WhipEnable = c.Bind("General", "Enable Whip", Old(c, "Whip", "Enable"),
            "The Whip weapons (7 ranks, Whips skill) with their own animations and lash. Off: they are not added to " +
            "the game. Needs a game restart.");
        ViewerEnable = c.Bind("General", "Enable Viewer", Old(c, "Viewer", "Enable"),
            "The weapon viewer and details tabs in the KY hub (F6). Off: the tabs are not shown. Needs a game " +
            "restart.");
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no effects or menus)"));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", paddle " + PaddleOn + ", flogger " +
                           FloggerOn + ", whip " + WhipOn + ", skill " + SkillOn + ", viewer " + ViewerOn +
                           ", debug log " +
                           DebugLog.Value + ")");
        }

        return Array.TrueForAll(
            new object[] { EnableMod, PaddleEnable, FloggerEnable, WhipEnable, ViewerEnable, DebugLog },
            entry => entry != null);
    }
}
