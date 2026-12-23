// ClipTools.cs - Runtime edits of sound data (ported from RidingCropMod, where they fixed a late and quiet slap)

using System;
using System.Globalization;
using System.Reflection;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Sounds;

/// <summary>
///     Runtime edits of sound data (ported from RidingCropMod, where they fixed a late and quiet slap):
///     * TrimLeadIn: cut the quiet lead-in before the impact and normalise to full scale, so the hit is heard the
///     moment it lands.
///     * Boost: multiply the samples (AudioSource volume cannot go above 1), peaks above the knee are soft-limited
///     (tanh), no clipping. Both need the clip's samples (import setting "Decompress On Load", set by
///     WhipItUpAssetSetup.cs). Any problem returns the clip unchanged.
/// </summary>
internal static class ClipTools
{
    private const float Epsilon0p001 = 0.001f;
    private const float MillisecondsPerSecond = 1000f;
    private const float Epsilon0p0001 = 0.0001f;

    private const float OnsetFraction = 0.10f; // impact = first sample at 10% of the peak (-20 dB)
    private const float KeepBeforeSeconds = 0.005f;
    private const float FadeInSeconds = 0.003f;
    private const float LimiterKnee = 0.7f;

    // AudioClip.GetData / SetData have float[] and Span<float> overloads in the game's UnityEngine; with LangVersion
    // latest the compiler binds to the Span one, which the game's Mono mscorlib does not have (CS7069). The float[]
    // overloads are called through reflection instead (looked up once).
    private static readonly MethodInfo GetDataArray =
        typeof(AudioClip).GetMethod("GetData", new[] { typeof(float[]), typeof(int) });

    private static readonly MethodInfo SetDataArray =
        typeof(AudioClip).GetMethod("SetData", new[] { typeof(float[]), typeof(int) });

    private static bool CallData(MethodInfo m, AudioClip clip, float[] data)
    {
        if (m == null)
        {
            ModLog.Warn(
                $"ClipTools: AudioClip float[] Get/SetData not found in this Unity version (method found {m != null})");
            bool callData = m != null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipTools.CallData:39", LogPace.Often,
                    $"ClipTools.CallData: returns {callData} (line 39)");
            }

            return callData;
        }

        bool called = (bool)m.Invoke(clip, new object[] { data, 0 });
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ClipTools.CallData: {m.Name} on {clip.name} with {data.Length} samples returned {called}");
        }

        return called;
    }

    private static bool Read(AudioClip clip, out float[] data, string label)
    {
        data = null;
        if (clip == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Warn("ClipTools: " + label + ": no clip");
            }

            return data != null;
        }

        clip.LoadAudioData();
        data = new float[clip.samples * clip.channels];
        if (clip.samples == 0 || !CallData(GetDataArray, clip, data))
        {
            ModLog.Warn("ClipTools: " + label + ": the samples of '" + clip.name +
                        "' cannot be read (is it 'Decompress On Load' in Unity?) - used unchanged");
            data = null;
        }

        bool readResult = data != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.Read:72", LogPace.Often, $"ClipTools.Read: returns {readResult} (line 72)");
        }

        return readResult;
    }

    private static AudioClip Make(string name, float[] data, int channels, int frequency)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.Make", LogPace.Often,
                $"ClipTools.Make(name={name}, data={data}, channels={channels}, frequency={frequency})");
        }

        var clip = AudioClip.Create(name, data.Length / channels, channels, frequency, false);
        CallData(SetDataArray, clip, data);
        clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // runtime-made clip: Unity must not clean it up
        {
            AudioClip make = clip;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipTools.Make:94", LogPace.Often, $"ClipTools.Make: returns {make} (line 94)");
            }

            return make;
        }
    }

    /// Where the impact starts (seconds): first sample at OnsetFraction of the peak, minus KeepBeforeSeconds. Reads the
    /// data, changes nothing.
    internal static float OnsetSeconds(AudioClip clip, string label)
    {
        try
        {
            float[] data;
            if (!Read(clip, out data, label))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ClipTools.OnsetSeconds:113", LogPace.Often,
                        $"ClipTools.OnsetSeconds: returns 0f (line 113) - inputs (clip={clip}, label={label})");
                }

                return 0f;
            }

            float peak = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }

            int first = 0;
            for (int i = 0; i < data.Length; i++)
            {
                if (Mathf.Abs(data[i]) >= OnsetFraction * peak)
                {
                    first = i / clip.channels;
                    break;
                }
            }

            float t = Mathf.Max(0f, (float)first / clip.frequency - KeepBeforeSeconds);
            ModLog.Verbose("ClipTools: " + label + ": impact of '" + clip.name + "' at " +
                           t.ToString("0.000", CultureInfo.InvariantCulture) +
                           " s (peak " + peak.ToString("0.000", CultureInfo.InvariantCulture) + ")");
            float onsetSeconds = t;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipTools.OnsetSeconds:135", LogPace.Often,
                    $"ClipTools.OnsetSeconds: returns {onsetSeconds} (line 135)");
            }

            return onsetSeconds;
        }
        catch (TargetInvocationException ex)
        {
            ModLog.Warn("ClipTools: " + label + ": Get/SetData failed (" + (ex.InnerException ?? ex).Message +
                        ") - plays from 0");
            if (RuleLog.IsOn())
            {
                ModLog.Every("ClipTools.OnsetSeconds:141", LogPace.Often,
                    $"ClipTools.OnsetSeconds: returns 0f (line 141) - inputs (clip={clip}, label={label})");
            }

            return 0f;
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Warn("ClipTools: " + label + ": onset search failed (" + ex.Message + ") - plays from 0");
            }

            return 0f;
        }
    }

    internal static AudioClip TrimLeadIn(AudioClip source, string label)
    {
        AudioClip result = source;
        try
        {
            float[] data;
            if (Read(source, out data, label))
            {
                result = Trim(source, label, data);
            }
        }
        catch (TargetInvocationException ex)
        {
            ModLog.Warn("ClipTools: " + label + ": Get/SetData failed (" + (ex.InnerException ?? ex).Message +
                        ") - used unchanged");
        }
        catch (UnityException ex)
        {
            ModLog.Warn("ClipTools: " + label + ": Unity refused the clip data (" + ex.Message + ") - used unchanged");
        }
        catch (Exception ex)
        {
            ModLog.Warn("ClipTools: " + label + ": trim failed (" + ex.Message + ") - used unchanged");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.TrimLeadIn", LogPace.Often,
                $"ClipTools.TrimLeadIn: returns {result} (changed {result != source}) - inputs (label={label})");
        }

        return result;
    }

    /// The loudest sample (absolute value).
    private static float PeakOf(float[] data)
    {
        float peak = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.PeakOf", LogPace.Often,
                $"ClipTools.PeakOf: returns {peak} ({data.Length} samples)");
        }

        return peak;
    }

    /// The frame of the first sample that reaches OnsetFraction of the peak (0 when none does).
    private static int FirstLoudFrame(float[] data, int channels, float peak)
    {
        int firstLoud = 0;
        for (int i = 0; i < data.Length; i++)
        {
            if (Mathf.Abs(data[i]) >= OnsetFraction * peak)
            {
                firstLoud = i / channels;
                break;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.FirstLoudFrame", LogPace.Often,
                $"ClipTools.FirstLoudFrame: returns {firstLoud} (channels {channels}, peak {peak})");
        }

        return firstLoud;
    }

    /// The clip without its silent lead-in, louder (up to 0.98 of full scale) and with a short fade-in.
    private static AudioClip Trim(AudioClip source, string label, float[] data)
    {
        int ch = source.channels;
        float peak = PeakOf(data);
        AudioClip result = source;
        if (peak < Epsilon0p0001)
        {
            ModLog.Warn("ClipTools: " + label + ": '" + source.name + "' is silent - used unchanged");
        }
        else
        {
            int start = Mathf.Max(0, FirstLoudFrame(data, ch, peak) - (int)(source.frequency * KeepBeforeSeconds));
            int fade = Mathf.Max(1, (int)(source.frequency * FadeInSeconds));
            float gain = Mathf.Max(1f, 0.98f / peak);
            int frames = data.Length / ch - start;
            float[] outData = new float[frames * ch];
            for (int f = 0; f < frames; f++)
            {
                float k = f < fade ? (float)f / fade : 1f;
                for (int c = 0; c < ch; c++)
                {
                    outData[f * ch + c] = Mathf.Clamp(data[(start + f) * ch + c] * gain * k, -1f, 1f);
                }
            }

            result = Make(source.name + "_trimmed", outData, ch, source.frequency);
            ModLog.Verbose("ClipTools: " + label + ": '" + source.name + "' peak " +
                           peak.ToString("0.000", CultureInfo.InvariantCulture) + ", x" +
                           gain.ToString("0.00", CultureInfo.InvariantCulture) + ", "
                           + (start * MillisecondsPerSecond / source.frequency).ToString("0",
                               CultureInfo.InvariantCulture) +
                           " ms lead-in removed (" +
                           source.length.ToString("0.000", CultureInfo.InvariantCulture) + " s -> " +
                           result.length.ToString("0.000", CultureInfo.InvariantCulture) + " s)");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.Trim", LogPace.Often, $"ClipTools.Trim: returns {result} (peak {peak})");
        }

        return result;
    }

    internal static AudioClip Boost(AudioClip source, float gain, string label)
    {
        AudioClip result = source;
        if (source == null || Mathf.Abs(gain - 1f) < Epsilon0p001)
        {
            ModLog.Verbose("ClipTools: " + label + ": gain x" + gain.ToString("0.##", CultureInfo.InvariantCulture) +
                           " - nothing to do");
        }
        else
        {
            try
            {
                float[] data;
                if (Read(source, out data, label))
                {
                    result = Amplify(source, data, gain, label);
                }
            }
            catch (TargetInvocationException ex)
            {
                ModLog.Warn("ClipTools: " + label + ": Get/SetData failed (" + (ex.InnerException ?? ex).Message +
                            ") - used unchanged");
            }
            catch (UnityException ex)
            {
                ModLog.Warn("ClipTools: " + label + ": Unity refused the clip data (" + ex.Message +
                            ") - used unchanged");
            }
            catch (Exception ex)
            {
                ModLog.Warn("ClipTools: " + label + ": gain failed (" + ex.Message + ") - used unchanged");
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.Boost", LogPace.Often,
                $"ClipTools.Boost: returns {result} (changed {result != source}) - inputs (gain={gain}, " +
                $"label={label})");
        }

        return result;
    }

    /// The samples times the gain, with a soft limiter (tanh) above LimiterKnee.
    private static AudioClip Amplify(AudioClip source, float[] data, float gain, string label)
    {
        float before = 0f;
        float after = 0f;
        int limited = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float a = Mathf.Abs(data[i]);
            before = Mathf.Max(before, a);
            float amp = a * gain;
            if (amp > LimiterKnee)
            {
                limited++;
                const float head = 1f - LimiterKnee;
                amp = LimiterKnee + head * (float)Math.Tanh((amp - LimiterKnee) / head);
            }

            after = Mathf.Max(after, amp);
            data[i] = data[i] < 0f ? -amp : amp;
        }

        AudioClip boosted = Make(source.name + "_gain", data, source.channels, source.frequency);
        ModLog.Verbose("ClipTools: " + label + ": x" + gain.ToString("0.##", CultureInfo.InvariantCulture) + " on '" +
                       source.name + "', peak " +
                       before.ToString("0.000", CultureInfo.InvariantCulture) + " -> " +
                       after.ToString("0.000", CultureInfo.InvariantCulture)
                       + (limited > 0
                           ? ", soft limiter on " + limited + " of " + data.Length + " samples"
                           : ", no limiting"));
        if (RuleLog.IsOn())
        {
            ModLog.Every("ClipTools.Amplify", LogPace.Often,
                $"ClipTools.Amplify: returns {boosted} (limited {limited})");
        }

        return boosted;
    }
}
