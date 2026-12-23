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
    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        IFeature[] features = new IFeature[]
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
    protected override bool RegisterPage()
    {
        bool added = HubTabs.RegisterModPage(Config);
        ModLog.Verbose($"ModInstaller.RegisterPage: returns {added}");
        return added;
    }

    /// <inheritdoc />
    protected override bool UnregisterPage()
    {
        bool gone = HubTabs.UnregisterModPage();
        ModLog.Verbose($"ModInstaller.UnregisterPage: returns {gone}");
        return gone;
    }
}
