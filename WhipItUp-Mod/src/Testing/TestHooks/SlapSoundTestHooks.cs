// SlapSoundTestHooks.cs - TEST ONLY: does a slap sound start at its impact when the game makes a copy of its prefab?

using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Sounds;

namespace WhipItUp.Testing;

/// <summary>
///     TEST ONLY: makes a slap sound the way the game does (a copy of the prefab) and reads where it plays.
/// </summary>
internal static class SlapSoundTestHooks
{
    private static SoundStartOffset _copy;

    /// <summary>
    ///     Plays the flogger's or the whip's slap at the player. Expected outcome: "prefab X s, copy X s" with the same
    ///     number twice, more than 0.
    /// </summary>
    [TestHook("whipitup.slap.play")]
    private static string Play(string weapon)
    {
        GameObject prefab = weapon == "flogger" ? WeaponSounds.FloggerSlapPrefab : WeaponSounds.WhipSlapPrefab;
        Player player = Player.m_localPlayer;
        if (prefab == null || player == null)
        {
            return "Failed: prefab " + (prefab != null) + ", player " + (player != null);
        }

        SoundStartOffset original = prefab.GetComponentInChildren<SoundStartOffset>(true);
        GameObject made = Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
        _copy = made.GetComponentInChildren<SoundStartOffset>(true);
        string text = $"prefab {Seconds(original)} s, copy {Seconds(_copy)} s";
        ModLog.Info($"SlapSoundTestHooks: {weapon} slap: {text}");
        return text;
    }

    /// <summary>Expected outcome: true when the last slap plays from its impact on, not from its lead-in.</summary>
    [TestHook("whipitup.slap.atImpact")]
    private static bool AtImpact()
    {
        AudioSource source = _copy != null ? _copy.GetComponentInChildren<AudioSource>() : null;
        bool atImpact = source != null && _copy.StartSeconds > 0f && source.time >= _copy.StartSeconds;
        ModLog.Info($"SlapSoundTestHooks: source {source != null}, at {(source != null ? source.time : 0f)} s, " +
                    $"returns {atImpact}");
        return atImpact;
    }

    private static string Seconds(SoundStartOffset offset)
    {
        string seconds = offset != null ? offset.StartSeconds.ToString("0.000", CultureInfo.InvariantCulture) : "none";
        ModLog.Verbose($"SlapSoundTestHooks.Seconds: returns {seconds}");
        return seconds;
    }
}
