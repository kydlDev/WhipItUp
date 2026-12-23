// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using WhipItUp.Features.Flogger.Infrastructure;
using WhipItUp.Features.Paddle.Infrastructure;
using WhipItUp.Features.Skill.Infrastructure;
using WhipItUp.Features.Viewer.Infrastructure;
using WhipItUp.Features.Whip.Infrastructure;
using WhipItUp.Ui;

namespace WhipItUp.Bootstrap;

/// <summary>
///     The start and the end of the mod: its page in the F6 menu and its features (how that works: KydlCore's
///     KyModInstaller).
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    private const int SettingsPlace = 10;

    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override int SettingsOrder => SettingsPlace;

    /// <inheritdoc />
    protected override string SettingsTitle => Loc.T("whipitup_tab_settings");

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        var features = new IFeature[]
        {
            new SkillFeature(),
            new PaddleFeature(),
            new FloggerFeature(),
            new WhipFeature(),
            new ViewerFeature()
        };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }

    /// <inheritdoc />
    protected override bool UnregisterPage()
    {
        bool pageGone = base.UnregisterPage();
        bool tabsGone = HubTabs.RemoveWeaponTabs();
        bool gone = pageGone && tabsGone;
        ModLog.Verbose($"ModInstaller.UnregisterPage: returns {gone}");
        return gone;
    }
}
