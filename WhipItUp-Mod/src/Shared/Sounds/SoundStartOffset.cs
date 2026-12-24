// SoundStartOffset.cs - On a sound prefab

using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Sounds;

/// <summary>
///     On a sound prefab: once the game starts playing the clip, jump the playback position to StartSeconds (the
///     impact), so a sound with a lead-in lands on the hit without editing its data (the flogger slap, user: "don't cut
///     or anything, just sync it"). Checks a few frames because the game may start the AudioSource after Awake (ZSFX
///     delay / play logic).
/// </summary>
internal sealed class SoundStartOffset : MonoBehaviour
{
    private const float EndMargin = 0.01f;
    private const int MaxWaitFrames = 10;

    /// <summary>Where the clip starts (s); serialized, so the copies the game makes of the prefab keep it.</summary>
    [SerializeField]
    internal float StartSeconds;

    private int _frames;
    private AudioSource[] _sources;

    private void Update()
    {
        if (StartSeconds <= 0f || _sources == null || ++_frames > MaxWaitFrames)
        {
            enabled = false;
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundStartOffset.Update:32", LogPace.Often,
                    $"SoundStartOffset.Update: returns (line 32): StartSeconds={StartSeconds}");
            }

            return;
        }

        foreach (AudioSource s in _sources)
        {
            if (s == null || s.clip == null || !s.isPlaying || s.time >= StartSeconds)
            {
                continue;
            }

            s.time = Mathf.Min(StartSeconds, s.clip.length - EndMargin);
            ModLog.Verbose("Sound: '" + s.clip.name + "' jumped to " +
                           s.time.ToString("0.000", CultureInfo.InvariantCulture) + " s (frame " +
                           _frames + ")");
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundStartOffset.OnEnable(): {name}");
        }

        _sources = GetComponentsInChildren<AudioSource>(true);
        _frames = 0;
    }
}
