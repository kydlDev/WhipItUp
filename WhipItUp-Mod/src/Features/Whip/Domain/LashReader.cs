// LashReader.cs - reads the lines of whip_lash_frames.txt into clips (bad lines are skipped and logged)

using System;
using System.Collections.Generic;
using System.Globalization;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     Line reader of the keyed lash text: "clip &lt;name&gt; &lt;frames&gt; &lt;nodes&gt;" starts a clip, "crack
///     &lt;frame&gt;" sets its crack frame, every other line is one frame of node positions. Split out of
///     WhipLashFrames.Parse. Logging goes through the injected log (null = silent).
/// </summary>
internal sealed class LashReader
{
    private const int ValuesPerNode = 3;

    private readonly Dictionary<string, WhipLashFrames.Clip> _clips;
    private readonly Action<string> _log;
    private WhipLashFrames.Clip _cur;
    private int _lineNo;
    private List<float[]> _rows = new();

    internal LashReader(Dictionary<string, WhipLashFrames.Clip> clips, Action<string> log)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LashReader.LashReader(): clips {clips.Count}, log set {log != null}");
        }

        _clips = clips;
        _log = log;
    }

    /// Lines that were not usable so far.
    internal int Skipped { get; private set; }

    /// Reads one raw line of the text.
    internal void Feed(string raw)
    {
        _lineNo++;
        string line = raw.Trim();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LashReader.Feed", LogPace.Often, $"LashReader.Feed(): line {_lineNo} is '{line}'");
        }

        if (line.Length == 0 || line[0] == '#')
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("LashReader.Feed:blank", LogPace.Often,
                    $"LashReader.Feed: returns (line {_lineNo} of {line.Length} chars is blank or a comment)");
            }
        }
        else if (line.StartsWith("clip ", StringComparison.Ordinal))
        {
            Close();
            StartClip(line);
        }
        else if (line.StartsWith("crack ", StringComparison.Ordinal) && _cur != null)
        {
            SetCrack(line);
        }
        else
        {
            AddRow(line);
        }
    }

    /// Finishes the clip being read: kept when all its frames are there, dropped otherwise.
    internal void Close()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LashReader.Close(): clip {_cur?.Name ?? "none"}, rows {_rows.Count}");
        }

        if (_cur != null)
        {
            Keep(_cur);
        }

        _rows = new List<float[]>();
        _cur = null;
    }

    private void Keep(WhipLashFrames.Clip clip)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LashReader.Keep(): clip {clip.Name}, rows {_rows.Count} of {clip.Frames}");
        }

        if (_rows.Count != clip.Frames)
        {
            Say("WhipLashFrames: clip " + clip.Name + " has " + _rows.Count + " frame line(s), expected " +
                clip.Frames + " - dropped");
        }
        else
        {
            clip.Data = _rows.ToArray();
            _clips[clip.Name] = clip;
            Say("WhipLashFrames: clip " + clip.Name + ": " + clip.Frames + " frames x " + clip.Nodes +
                " nodes, crack frame " + clip.Crack);
        }
    }

    private void StartClip(string line)
    {
        string[] p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        int frames = 0;
        int nodes = 0; // assigned up front: chained out-variables break Stryker mutants (Safe Mode)
        bool numbers = p.Length == 4 &&
                       int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out frames) &&
                       int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out nodes);
        bool valid = numbers && frames >= 1 && nodes >= 2;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LashReader.StartClip(): valid {valid}, frames {frames}, nodes {nodes}");
        }

        if (valid)
        {
            _cur = new WhipLashFrames.Clip { Name = p[1], Frames = frames, Nodes = nodes };
        }
        else
        {
            Skipped++;
            Say("WhipLashFrames: line " + _lineNo + " is not 'clip <name> <frames> <nodes>': " + line);
        }
    }

    private void SetCrack(string line)
    {
        int crack = 0;
        bool valid = int.TryParse(line.Substring(6).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture,
            out crack) && crack >= 0 && crack < _cur.Frames;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"LashReader.SetCrack(): valid {valid}, crack {crack} of {_cur.Frames} frames");
        }

        if (valid)
        {
            _cur.Crack = crack;
        }
        else
        {
            Skipped++;
            Say("WhipLashFrames: line " + _lineNo + " of " + _cur.Name + " is not 'crack <frame 0.." +
                (_cur.Frames - 1) + ">': " + line);
        }
    }

    private void AddRow(string line)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LashReader.AddRow", LogPace.Often,
                $"LashReader.AddRow(): line {_lineNo}, clip {_cur?.Name ?? "none"}");
        }

        float[] row = null;
        string problem = _cur == null ? "belongs to no clip" : ReadRow(line, out row);
        if (problem == null)
        {
            _rows.Add(row);
        }
        else
        {
            Skipped++;
            if (_cur != null)
            {
                Say("WhipLashFrames: line " + _lineNo + " of " + _cur.Name + " " + problem);
            }
        }
    }

    /// Parses one frame line into row. Expected outcome: null when the row is usable, else what is wrong with it.
    private string ReadRow(string line, out float[] row)
    {
        string[] v = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        row = new float[v.Length];
        string problem = null;
        if (v.Length != _cur.Nodes * ValuesPerNode)
        {
            problem = "has " + v.Length + " values, expected " + _cur.Nodes * ValuesPerNode;
        }
        else if (!AllNumbers(v, row))
        {
            problem = "has a value that is not a number";
        }
        else
        {
            // the row is usable: no problem
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LashReader.ReadRow", LogPace.Often,
                $"LashReader.ReadRow: returns {problem ?? "no problem"} ({v.Length} values)");
        }

        return problem;
    }

    private static bool AllNumbers(string[] values, float[] row)
    {
        bool allNumbers = true;
        for (int i = 0; i < values.Length && allNumbers; i++)
        {
            allNumbers = float.TryParse(values[i], NumberStyles.Float, CultureInfo.InvariantCulture, out row[i]);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("LashReader.AllNumbers", LogPace.Often,
                $"LashReader.AllNumbers: returns {allNumbers} ({values.Length} values)");
        }

        return allNumbers;
    }

    private void Say(string message)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("LashReader.Say", LogPace.Often, $"LashReader.Say(): {message}");
        }

        _log?.Invoke(message);
    }
}
