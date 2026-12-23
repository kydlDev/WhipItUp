using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using WhipItUp.Weapons;

namespace WhipItUp.Benchmarks;

/// <summary>
///     The keyed lash data: parsed once at game start (cold path), sampled every frame while a lash plays (hot path).
///     Real shipped file.
/// </summary>
[MemoryDiagnoser]
public class LashFramesBenchmarks
{
    private const int LashNodes = 39;
    private string _clip;
    private WhipLashFrames _frames;
    private int _node;
    private float _t;
    private string _text;

    [GlobalSetup]
    public void Setup()
    {
        _text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "whip_lash_frames.txt"));
        _frames = WhipLashFrames.Parse(_text, null);
        _clip = "W1_SideFlick";
        _t = 0.4137f;
        _node = 20;
    }

    // Runs: game start
    [Benchmark]
    public int ParseShippedFile()
    {
        return WhipLashFrames.Parse(_text, null).Count;
    }

    // Runs: every frame
    [Benchmark]
    public float SampleOneNode()
    {
        _frames.Sample(_clip, _t, _node, out float x, out float y, out float z);
        return x + y + z;
    }

    /// What one frame of a playing lash really does: every node of the lash (39 in the shipped file) once.
    // Runs: every frame
    [Benchmark]
    public float SampleTheWholeLash()
    {
        float sum = 0f;
        for (int node = 0; node < LashNodes; node++)
        {
            _frames.Sample(_clip, _t, node, out float x, out float y, out float z);
            sum += x + y + z;
        }

        return sum;
    }
}
