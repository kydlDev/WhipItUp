// FallChains.cs - Spring + gravity simulation of the fall bones of a skinned weapon (flogger, later the whip ...

using System;
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     Spring + gravity simulation of the fall bones of a skinned weapon (flogger, later the whip thong). Bones named
///     fall_KK_B (chain KK, bone B from the handle out; made by build_flogger.py). Every LateUpdate (after the hand
///     pose): each chain's bones are put back in their rest pose, those rest positions are the spring targets, verlet
///     points follow with gravity / damping / inertia, keep their bone lengths, and each bone is turned to point at its
///     simulated child. Purely visual and local (each client simulates its own copy, nothing is sent over the network).
///     Tunables: ModSettings "Falls" (live).
/// </summary>
/// Optional per-frame controller on the same GameObject (the whip's WhipMotion): sets the targets / strength before
/// each step.
internal interface IFallDriver
{
    /// Called at the start of every FallChains step. Set chains.Override / Pull / GravityScale / Grounded for this
    /// frame.
    void Drive(FallChains chains, float dt);
}

internal sealed partial class FallChains : MonoBehaviour
{
    private const float OppositeAngle = 170f;

    private const float Epsilon6 = 1e-6f;
    private const float GroundRayLift = 0.5f;
    private const float MinAxisSquare = 0.5f;
    private const float Epsilon0p0001 = 1e-4f;
    private const float GroundClearance = 0.01f;
    private const float SmallestAngle = 0.01f;
    private const float Epsilon10 = 1e-10f;
    private const float FullSnap = 0.999f;
    private const float GroundRayLength = 3f;
    private const float UsualTailLength = 0.1f;
    private const int BoneNumberPart = 2;

    private const float TeleportDistance = 2f;

    private static readonly int GroundMask =
        LayerMask.GetMask("Default", "static_solid", "terrain", "piece", "Default_small");

    private readonly List<Chain> _chains = new();
    private readonly StepParams _step = new(); // one object, filled again every frame

    internal float GravityScale = 1f;

    /// Keep nodes above the ground under the handle (dropped items: no falls through the floor).
    internal bool Grounded;

    /// When set: world-space target for (chain, node) instead of the rest pose (node 0 is always the handle end).
    internal Func<int, int, Vector3> Override;

    /// When >= 0: pull toward the targets per second for this frame instead of the Falls Stiffness.
    internal float Pull = -1f;

    /// 0..1 for this frame: how much the nodes are placed exactly on the Override targets after the simulation step (1
    /// = fully kinematic: no velocity, no wobble - the whip's settled coil). Targets must keep the bone lengths (the
    /// driver's job).
    internal float Snap;

    private IFallDriver _driver;

    private bool _held;

    private bool _primed;

    private int _primes;

    /// Chain count / node count of a chain (nodes = bones + 1) / world position of a node in the last simulated frame.
    internal int ChainCount => _chains.Count;

    /// After the last step: the largest distance (m) between a bone head and its simulated node (should stay ~0; big =
    /// the mesh does not follow the simulation), and the largest single-bone turn in degrees.
    internal float LastMismatch { get; private set; }

    internal float LastMaxTurn { get; private set; }

    private void Awake()
    {
        SortedDictionary<string, SortedDictionary<int, Transform>> byChain = GroupBones();

        foreach (KeyValuePair<string, SortedDictionary<int, Transform>> kv in byChain)
        {
            Transform[] bones = new List<Transform>(kv.Value.Values).ToArray();
            if (bones.Length == 0)
            {
                continue;
            }

            var c = new Chain
            {
                Bones = bones,
                RestLocal = new Quaternion[bones.Length],
                Length = new float[bones.Length]
            };
            for (int i = 0; i < bones.Length; i++)
            {
                c.RestLocal[i] = bones[i].localRotation;
            }

            // tip: same local offset as the last bone's head is from its parent bone (chains are evenly split)
            c.TailLocal = bones.Length > 1 ? bones[bones.Length - 1].localPosition : Vector3.up * UsualTailLength;
            c.Pos = new Vector3[bones.Length + 1];
            c.Prev = new Vector3[bones.Length + 1];
            c.LastAxis = new Vector3[bones.Length];
            c.Target = new Vector3[bones.Length + 1];
            _chains.Add(c);
        }

        _driver = GetComponent<IFallDriver>();
        ModLog.Verbose("FallChains: " + _chains.Count + " chain(s) on " + name +
                       (_driver != null ? " (driver " + _driver.GetType().Name + ")" : "") + (_chains.Count == 0
                           ? " - no fall_KK_B bones found"
                           : ", " + _chains[0].Bones.Length + " bone(s) each"));
    }

    private void LateUpdate()
    {
        if (_chains.Count == 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("FallChains.LateUpdate:134", LogPace.Often,
                    $"FallChains.LateUpdate: returns (line 134): _chains.Count={_chains.Count}");
            }

            return;
        }

        float dt = BeginFrame();
        if (_driver != null)
        {
            _driver.Drive(this, dt);
        }

        StepParams sp = StepFor(dt);
        float mismatch = 0f;
        float maxTurn = 0f;
        for (int ci = 0; ci < _chains.Count; ci++)
        {
            StepChain(ci, _chains[ci], sp, ref mismatch, ref maxTurn);
        }

        LastMismatch = mismatch;
        LastMaxTurn = maxTurn;
        if (!_primed)
        {
            _primed = true;
            ModLog.Verbose("FallChains: " + name + " primed (" + _chains.Count + " chains)");
        }
    }

    private void OnEnable()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FallChains.OnEnable(): {name}");
        }

        _primed = false;
        _held = GetComponentInParent<Character>() != null;
        if (_driver == null)
        {
            _driver = GetComponent<IFallDriver>();
        }
    }

    /// The bones named fall_ &lt;chain&gt; _ &lt;index&gt;, grouped by chain and ordered by index. Expected outcome: no
    /// entry for a malformed name.
    private SortedDictionary<string, SortedDictionary<int, Transform>> GroupBones()
    {
        var byChain = new SortedDictionary<string, SortedDictionary<int, Transform>>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string[] parts = t.name.Split('_');
            bool named = t.name.StartsWith("fall_", StringComparison.Ordinal) && t.name.Length >= 9 &&
                         parts.Length == 3;
            if (named && int.TryParse(parts[BoneNumberPart], out int b))
            {
                if (!byChain.ContainsKey(parts[1]))
                {
                    byChain[parts[1]] = new SortedDictionary<int, Transform>();
                }

                byChain[parts[1]][b] = t;
            }
        }

        ModLog.Verbose($"FallChains.GroupBones: {byChain.Count} chain(s) on {name}");
        return byChain;
    }

    /// Resets what a driver may set for this frame. Expected outcome: the clamped frame time.
    private float BeginFrame()
    {
        float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 1f / 30f);
        Override = null;
        Pull = -1f;
        GravityScale = 1f;
        Snap = 0f;
        if (!_held)
        {
            _held = GetComponentInParent<Character>() != null; // parented to the hand after OnEnable
        }

        Grounded = !_held;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.BeginFrame", LogPace.Often,
                $"FallChains.BeginFrame: returns {dt} (held {_held}, grounded {Grounded})");
        }

        return dt;
    }

    internal int NodeCount(int chain)
    {
        int nodeCount = chain < _chains.Count ? _chains[chain].Bones.Length + 1 : 0;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.NodeCount:288", LogPace.Often,
                $"FallChains.NodeCount: returns {nodeCount} (line 288)");
        }

        return nodeCount;
    }

    internal Vector3 NodePosition(int chain, int node)
    {
        Vector3 nodePosition = _chains[chain].Pos[node];
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.NodePosition:294", LogPace.Often,
                $"FallChains.NodePosition: returns {nodePosition} (line 294)");
        }

        return nodePosition;
    }

    /// World length of the segment that ends at node (node >= 1), measured from the rest pose (includes the visual's
    /// scale).
    internal float SegmentLength(int chain, int node)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.SegmentLength", LogPace.Often,
                $"FallChains.SegmentLength(chain={chain}, node={node})");
        }

        Chain c = _chains[chain];
        float segmentLength = node >= 1 && node <= c.Length.Length ? c.Length[node - 1] : 0f;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.SegmentLength:303", LogPace.Often,
                $"FallChains.SegmentLength: returns {segmentLength} (line 303)");
        }

        return segmentLength;
    }

    /// World position of the first lash node (where the lash leaves the handle).
    internal Vector3 RootPosition(int chain)
    {
        Vector3 rootPosition = _chains[chain].Bones[0].position;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.RootPosition:310", LogPace.Often,
                $"FallChains.RootPosition: returns {rootPosition} (line 310)");
        }

        return rootPosition;
    }

    private sealed class StepParams
    {
        internal Vector3 Gravity;
        internal float Ground;
        internal float Inertia;
        internal float Keep;
        internal float Pull;
    }

    private sealed class Chain
    {
        internal Transform[] Bones;
        internal Vector3[] LastAxis; // last turn axis per bone: keeps near-180-degree turns from picking a random axis
        internal float[] Length;
        internal Vector3[] Pos;
        internal Vector3[] Prev; // nodes 0..n (node i = head of bone i, node n = tip)
        internal Quaternion[] RestLocal;
        internal Vector3[] Target; // where the nodes want to be this frame (one array, filled again every frame)
        internal Vector3 TailLocal; // tip of the last bone in its own space
    }
}
