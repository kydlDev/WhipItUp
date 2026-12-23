using BenchmarkDotNet.Attributes;
using WhipItUp.Weapons;

namespace WhipItUp.Benchmarks;

/// <summary>
///     The hit stop duration is computed for every whip hit (comparison axis: the three branches of the clamp).
///     Runs: key press
/// </summary>
[MemoryDiagnoser]
public class HitStopBenchmarks
{
    private float _above;
    private float _below;
    private float _inside;
    private float _vanilla;

    [GlobalSetup]
    public void Setup()
    {
        _vanilla = 0.12f;
        _below = -1f;
        _inside = 0.05f;
        _above = 0.5f;
    }

    [Benchmark(Baseline = true)]
    public float SettingInside()
    {
        return HitStopMath.Duration(_vanilla, _inside);
    }

    [Benchmark]
    public float SettingBelowZero()
    {
        return HitStopMath.Duration(_vanilla, _below);
    }

    [Benchmark]
    public float SettingAboveVanilla()
    {
        return HitStopMath.Duration(_vanilla, _above);
    }
}
