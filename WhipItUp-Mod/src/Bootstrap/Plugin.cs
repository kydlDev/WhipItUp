// Plugin.cs - WhipItUp

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using KydlCore.Common;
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
[BepInDependency(KydlCore.Bootstrap.Plugin.ModGuid, "1.2.4")] // hub, windows, translations; same as the manifest
// Network check: ModSync.cs (KydlCore 1.2.0 KyNetwork, EveryoneMustHave - MIGRATION_PLAN part 0).
[SuppressMessage("Major Code Smell", "S3881:\"IDisposable\" should be implemented correctly",
    Justification = "Dispose() carries one log line because every method of the mod logs (project rule)")]
[SuppressMessage("Major Code Smell", "S2339:Public constant members should not be used",
    Justification = "BepInEx reads ModGuid, ModName and ModVersion from attributes, which need compile-time constants")]
public class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    public const string ModGuid = "com.kydldev.WhipItUp";
    public const string ModName = "WhipItUp";
    public const string ModVersion = "2.0.4";
    public const string BundleName = "whipitup";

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
            ModSync.ShareAdminOnly(Config); // network check + server-decided settings (KydlCore KyNetwork)
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(WeaponNames.MergeInto(UiText.En)); // English only (PROJECT_RULES 15)

        Bundle = LoadBundle();
        WeaponSounds.Load(Bundle);
        // Harmony patches live in src/Integrations/Harmony; each one asks ModSettings whether the mod is on
        PatchInstaller.Apply(ModGuid, typeof(Plugin).Assembly);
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
        Dispose(true);
        GC.SuppressFinalize(this);
        string watcher = _cfgWatcher == null ? "gone" : "still set";
        ModLog.Verbose($"Plugin.Dispose: done, finalizer suppressed (config watcher {watcher})");
    }

    /// <summary>The dispose pattern: only the managed config watcher is owned here.</summary>
    protected virtual void Dispose(bool disposing)
    {
        bool had = disposing && _cfgWatcher != null;
        if (had)
        {
            _cfgWatcher.Dispose();
            _cfgWatcher = null;
        }

        ModLog.Verbose($"Plugin.Dispose({disposing}): config watcher {(had ? "disposed" : "nothing to dispose")}");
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

    // 1) embedded in the DLL (Kydl.Mod.targets embeds Assets\<bundle>; read fully into memory: LoadFromStream breaks
    // once the stream
    //    is disposed), 2) the file next to the DLL (the Gale test profile gets both). No bundle at all is normal for a
    //    new mod.
    private static AssetBundle LoadBundle()
    {
        Assembly asm = typeof(Plugin).Assembly;
        AssetBundle bundle = FromResource(asm);
        bundle = bundle != null ? bundle : FromFile(asm);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.LoadBundle: returns {bundle}");
        }

        return bundle;
    }

    /// The bundle embedded in the DLL, or null.
    private static AssetBundle FromResource(Assembly asm)
    {
        AssetBundle bundle = null;
        foreach (string res in asm.GetManifestResourceNames())
        {
            bool ours = res == BundleName || res.EndsWith("." + BundleName, StringComparison.Ordinal);
            bundle = bundle == null && ours ? LoadResource(asm, res) : bundle;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.FromResource: returns {bundle}");
        }

        return bundle;
    }

    /// One embedded resource read fully into memory and loaded as a bundle (null when it cannot be loaded).
    private static AssetBundle LoadResource(Assembly asm, string res)
    {
        AssetBundle b;
        using (Stream stream = asm.GetManifestResourceStream(res))
        {
            using (var ms = new MemoryStream())
            {
                if (stream != null)
                {
                    stream.CopyTo(ms);
                }

                b = AssetBundle.LoadFromMemory(ms.ToArray());
            }
        }

        if (b != null)
        {
            ModLog.Verbose("Plugin: bundle '" + BundleName + "' loaded from the DLL (" +
                           b.GetAllAssetNames().Length + " asset(s))");
        }
        else
        {
            ModLog.Warn("Plugin: the embedded bundle '" + res + "' could not be loaded");
        }

        return b;
    }

    /// The bundle file next to the DLL, or null (normal for a mod without assets).
    private static AssetBundle FromFile(Assembly asm)
    {
        string path = Path.Combine(Path.GetDirectoryName(asm.Location) ?? "", BundleName);
        AssetBundle fromFile = null;
        if (File.Exists(path))
        {
            fromFile = AssetBundle.LoadFromFile(path);
            if (fromFile == null)
            {
                ModLog.Warn("Plugin: bundle file " + path + " could not be loaded");
            }
            else
            {
                ModLog.Verbose("Plugin: bundle loaded from " + path);
            }
        }
        else
        {
            ModLog.Verbose("Plugin: no bundle '" + BundleName + "' (not embedded, not at " + path +
                           ") - fine until the mod has assets");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.FromFile: returns {fromFile}: path={path}");
        }

        return fromFile;
    }
}
