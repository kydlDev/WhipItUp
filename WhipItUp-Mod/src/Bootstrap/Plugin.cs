// Plugin.cs - WhipItUp

using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using UnityEngine;
using WhipItUp.Bootstrap;
using WhipItUp.Configuration;
using WhipItUp.Core;
using WhipItUp.Sounds;
using WhipItUp.Ui;
using WhipItUp.Weapons;

namespace WhipItUp;

/// <summary>
///     WhipItUp: Adds three craftable weapon families: Paddle, Flogger and Whip, seven colour ranks each, with a new
///     Whips skill. Entry point. Order in Awake matters: log first, then the config (player settings), then text, then
///     everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
[BepInDependency("com.kydldev.KydlCore", "1.3.0")] // hub, windows, translations; same as the manifest
// Network check: ModSync.cs (KydlCore 1.2.0 KyNetwork, EveryoneMustHave - MIGRATION_PLAN part 0).
public sealed class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.WhipItUp";
    internal const string ModName = "WhipItUp";
    internal const string ModVersion = "2.0.4";
    internal const string BundleName = "whipitup";

    private ConfigReloader _cfgWatcher;
    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location)
                        .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                    ")");
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (PROJECT_RULES 8, KydlCore D-103)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;

        ModSettings.Bind(Config);

        int adminShared =
            KyNetwork.ShareAdminOnly(ModSync.Sync,
                Config); // network check + server-decided settings (KydlCore KyNetwork)
        // 1.3.0: section names, setting names, descriptions and drop-down values go into the translation table, so the
        // F6 page shows them in the player's language (the .cfg file stays English)
        KyConfigText.Register(Config);
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(WeaponNames.MergeInto(UiText.En)); // English only (PROJECT_RULES 15)

        Bundle = KyBundles.Load(BundleName);
        WeaponSounds.Load(Bundle);
        // Harmony patches live in src/Integrations/Harmony; each one asks ModSettings whether the mod is on
        KyPatches.ApplyAll(new HarmonyLib.Harmony(ModGuid),
            "sounds, flat upgrade cost, whip hit-stop and whip grab may not work");
        // the features (Whips skill, paddle, flogger, whip, viewer) and the mod's tabs in the KY hub of KydlCore (it
        // owns the menu key, window and input lock). A weapon family that is off ([Paddle] / [Flogger] / [Whip] Enable,
        // or EnableMod) is not added to the game (needs a restart to change).
        _installer = new ModInstaller(Config);
        bool installed = _installer.Install();
        Config.SettingChanged += OnSettingChanged;
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag + ", installer " +
                       (installed ? "ok" : "had failures") + "; paddle " + ModSettings.PaddleOn + ", flogger " +
                       ModSettings.FloggerOn + ", whip " + ModSettings.WhipOn + ", viewer " + ModSettings.ViewerOn +
                       ")");
    }

    private void Update()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Plugin.Update", LogPace.Often, $"Plugin.Update(): watcher {_cfgWatcher != null}");
        }

        if (_cfgWatcher != null)
        {
            _cfgWatcher.Tick();
        }

        WhipAnimations
            .Tick(); // T-013: put the game's controller back one frame after a whip visual went away (also when off)
    }

    private void OnDestroy()
    {
        Config.SettingChanged -= OnSettingChanged;
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        Dispose();
        ModLog.Verbose($"Plugin: destroyed (installer gone {_installer == null}, watcher gone {_cfgWatcher == null})");
    }

    /// <summary>Releases what the plugin owns: the config file watcher.</summary>
    public void Dispose()
    {
        bool had = _cfgWatcher != null;
        _cfgWatcher?.Dispose();
        _cfgWatcher = null;
        ModLog.Verbose($"Plugin.Dispose: config watcher {(had ? "disposed" : "was not set")}");
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        ModLog.Verbose("Plugin: config [" + e.ChangedSetting.Definition.Section + "] " +
                       e.ChangedSetting.Definition.Key + " changed - refreshing the features");
        if (_installer != null)
        {
            _installer.Refresh();
        }
    }
}
