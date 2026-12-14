// FallChains.cs - Spring + gravity simulation of the fall bones of a skinned weapon (flogger, later the whip ...

using System.Collections.Generic;
using System.Globalization;
using System;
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

internal sealed class FallChains : MonoBehaviour
{
    private const float Number170 = 170f;

    private const float Epsilon6 = 1e-6f;
    private const float Number0p5 = 0.5f;
    private const float Epsilon0p0001 = 1e-4f;
    private const float Number0p01 = 0.01f;
    private const float Epsilon10 = 1e-10f;
    private const float Number0p999 = 0.999f;
    private const float Number3 = 3f;
    private const float Number0p1 = 0.1f;
    private const int Number2 = 2;

    private const float TeleportDistance = 2f;

    private static readonly int GroundMask =
        LayerMask.GetMask("Default", "static_solid", "terrain", "piece", "Default_small");

    /// When >= 0: pull toward the targets per second for this frame instead of the Falls Stiffness.
    internal float Pull = -1f;

    internal float GravityScale = 1f;

    /// 0..1 for this frame: how much the nodes are placed exactly on the Override targets after the simulation step (1
    /// = fully kinematic: no velocity, no wobble - the whip's settled coil). Targets must keep the bone lengths (the
    /// driver's job).
    internal float Snap;

    /// Keep nodes above the ground under the handle (dropped items: no falls through the floor).
    internal bool Grounded;

    private readonly List<Chain> _chains = new();

    /// When set: world-space target for (chain, node) instead of the rest pose (node 0 is always the handle end).
    internal Func<int, int, Vector3> Override;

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

    /// The bones named fall_<chain>_<index>, grouped by chain and ordered by index. Expected outcome: no entry for a
    /// malformed name.
    private SortedDictionary<string, SortedDictionary<int, Transform>> GroupBones()
    {
        var byChain = new SortedDictionary<string, SortedDictionary<int, Transform>>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string[] parts = t.name.Split('_');
            bool named = t.name.StartsWith("fall_", StringComparison.Ordinal) && t.name.Length >= 9 &&
                         parts.Length == 3;
            if (named && int.TryParse(parts[Number2], out int b))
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
            c.TailLocal = bones.Length > 1 ? bones[bones.Length - 1].localPosition : Vector3.up * Number0p1;
            c.Pos = new Vector3[bones.Length + 1];
            c.Prev = new Vector3[bones.Length + 1];
            c.LastAxis = new Vector3[bones.Length];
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

    /// The per-frame numbers of the simulation, after the driver has set Pull / GravityScale.
    private StepParams StepFor(float dt)
    {
        // shape keeping: a weak pull toward the rest shape per second (linear; at the user's 0.03 gravity wins and the
        // falls hang limp);
        // a driver may replace it (the whip's coil / lash / grab)
        var sp = new StepParams
        {
            Gravity = Vector3.down * ModSettings.FallGravity.Value * GravityScale * dt * dt,
            Pull = Mathf.Clamp01((Pull >= 0f ? Pull : ModSettings.FallStiffness.Value) * dt),
            Ground = GroundHeight(),
            Keep = Mathf.Clamp01(1f - ModSettings.FallDamping.Value),
            Inertia = Mathf.Clamp01(ModSettings.FallInertia.Value)
        };
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.StepFor", LogPace.Often,
                $"FallChains.StepFor: returns pull {sp.Pull}, ground {sp.Ground}, keep {sp.Keep}, inertia {sp.Inertia}");
        }

        return sp;
    }

    /// The y of the ground below a dropped item (a bone never goes under it); minus infinity when held or in the air.
    private float GroundHeight()
    {
        float ground = float.NegativeInfinity;
        RaycastHit hit;
        if (Grounded && Physics.Raycast(transform.position + Vector3.up * Number0p5, Vector3.down, out hit, Number3,
                GroundMask))
        {
            ground = hit.point.y + Number0p01;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.GroundHeight", LogPace.Often,
                $"FallChains.GroundHeight: returns {ground} (grounded {Grounded})");
        }

        return ground;
    }

    /// One chain per frame: rest pose, targets, prime or simulate, then the bones follow the simulated nodes.
    private void StepChain(int ci, Chain c, StepParams sp, ref float mismatch, ref float maxTurn)
    {
        // rest pose -> spring targets
        for (int i = 0; i < c.Bones.Length; i++)
        {
            c.Bones[i].localRotation = c.RestLocal[i];
        }

        Vector3[] target = TargetsOf(c);
        bool primedNow = PrimeIfNeeded(ci, c, target);
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.StepChain", LogPace.Often,
                $"FallChains.StepChain(): chain {ci}, primed now {primedNow}, nodes {c.Bones.Length + 1}");
        }

        if (!primedNow)
        {
            if (Override != null)
            {
                for (int i = 1; i <= c.Bones.Length; i++)
                {
                    target[i] = Override(ci, i);
                }
            }

            Simulate(c, target, sp);
            SnapToTargets(c, target);
            PointBones(c, ref mismatch, ref maxTurn);
        }
    }

    /// World positions of the bone heads and of the tip.
    private static Vector3[] TargetsOf(Chain c)
    {
        int n = c.Bones.Length;
        var target = new Vector3[n + 1];
        for (int i = 0; i < n; i++)
        {
            target[i] = c.Bones[i].position;
        }

        target[n] = c.Bones[n - 1].TransformPoint(c.TailLocal);
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.TargetsOf", LogPace.Often, $"FallChains.TargetsOf: returns {target.Length} targets");
        }

        return target;
    }

    /// Prime / teleport: start from the REST pose and measure the bone lengths there (before any driver override: the
    /// whip's coil is built from these lengths, so measuring the override made them 0 - lash stayed straight, TEST-007
    /// log). Expected outcome: true when the chain was primed this frame (nothing else is simulated then).
    private bool PrimeIfNeeded(int ci, Chain c, Vector3[] target)
    {
        int n = c.Bones.Length;
        bool teleport = _primed && (target[0] - c.Pos[0]).sqrMagnitude > TeleportDistance * TeleportDistance;
        bool prime = !_primed || teleport;
        if (prime)
        {
            float jump = _primed ? (target[0] - c.Pos[0]).magnitude : 0f;
            for (int i = 0; i <= n; i++)
            {
                c.Pos[i] = target[i];
                c.Prev[i] = target[i];
            }

            for (int i = 1; i <= n; i++)
            {
                c.Length[i - 1] = (target[i] - target[i - 1]).magnitude;
            }

            string why = teleport
                ? "re-prime (handle jumped " + jump.ToString("0.00", CultureInfo.InvariantCulture) + " m)"
                : "first prime";
            LogPrime(ci, c, target, why);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.PrimeIfNeeded", LogPace.Often,
                $"FallChains.PrimeIfNeeded: returns {prime} (teleport {teleport}, primed {_primed})");
        }

        return prime;
    }

    /// Verlet step: the root follows the handle, inertia < 1 lets the falls partly move with it.
    private void Simulate(Chain c, Vector3[] target, StepParams sp)
    {
        int n = c.Bones.Length;
        Vector3 rootMove = target[0] - c.Pos[0];
        c.Pos[0] = target[0];
        c.Prev[0] = target[0];
        for (int i = 1; i <= n; i++)
        {
            Vector3 v = (c.Pos[i] - c.Prev[i]) * sp.Keep; // verlet velocity of the last frame
            Vector3 p = c.Pos[i] + rootMove * (1f - sp.Inertia); // part of the hand's motion is carried along
            c.Prev[i] = p;
            p += v + sp.Gravity;
            p += (target[i] - p) * sp.Pull;
            Vector3 d = p - c.Pos[i - 1];
            float len = d.magnitude;
            c.Pos[i] = len > Epsilon6 ? c.Pos[i - 1] + d * (c.Length[i - 1] / len) : target[i];
            if (c.Pos[i].y < sp.Ground)
            {
                c.Pos[i].y = sp.Ground;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.Simulate", LogPace.Often,
                $"FallChains.Simulate(): {n} nodes, root moved {rootMove.magnitude} m");
        }
    }

    /// A driver that wants the exact shape (Snap > 0) pulls the nodes onto its targets.
    private void SnapToTargets(Chain c, Vector3[] target)
    {
        bool snapping = Override != null && Snap > 0f;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.SnapToTargets", LogPace.Often,
                $"FallChains.SnapToTargets(): snapping {snapping}, snap {Snap}");
        }

        for (int i = 1; snapping && i <= c.Bones.Length; i++)
        {
            c.Pos[i] = Vector3.Lerp(c.Pos[i], target[i], Snap);
            if (Snap >= Number0p999)
            {
                c.Prev[i] = c.Pos[i]; // settled: no velocity left to carry over
            }
        }
    }

    /// Bones point at their simulated child; keeps the largest mismatch and bone turn of the frame.
    private void PointBones(Chain c, ref float mismatch, ref float maxTurn)
    {
        int n = c.Bones.Length;
        for (int i = 0; i < n; i++)
        {
            Transform b = c.Bones[i];
            Vector3 restChild = i + 1 < n ? c.Bones[i + 1].position : b.TransformPoint(c.TailLocal);
            Vector3 from = restChild - b.position;
            Vector3 to = c.Pos[i + 1] - c.Pos[i];
            if (from.sqrMagnitude > Epsilon10 && to.sqrMagnitude > Epsilon10)
            {
                maxTurn = Mathf.Max(maxTurn, Vector3.Angle(from, to));
                b.rotation = Turn(c, i, from, to) * b.rotation;
            }

            mismatch = Mathf.Max(mismatch, (b.position - c.Pos[i]).magnitude);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.PointBones", LogPace.Often,
                $"FallChains.PointBones(): {n} bones, mismatch {mismatch}, max turn {maxTurn}");
        }
    }

    private sealed class StepParams
    {
        internal Vector3 Gravity;
        internal float Pull;
        internal float Ground;
        internal float Keep;
        internal float Inertia;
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

    internal int NodeCount(int chain)
    {
        int nodeCount = chain < _chains.Count ? _chains[chain].Bones.Length + 1 : 0;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.NodeCount:288", LogPace.Often, $"FallChains.NodeCount: returns {nodeCount} (line 288)");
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
            ModLog.Every("FallChains.SegmentLength", LogPace.Often, $"FallChains.SegmentLength(chain={chain}, node={node})");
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

    /// Debug log of a (re)prime: why, held or not, and every bone's name, measured length, parent and world position.
    private void LogPrime(int ci, Chain c, Vector3[] target, string why)
    {
        _primes++;
        if (!ModLog.DebugOn)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("FallChains.LogPrime", LogPace.Seldom, $"FallChains.LogPrime: debug off, primes {_primes}");
            }

            return;
        }

        Character holder = GetComponentInParent<Character>();
        float total = 0f;
        foreach (float l in c.Length)
        {
            total += l;
        }

        ModLog.Verbose("FallChains: " + name + " chain " + ci + " " + why + " #" + _primes + " - held " + _held +
                       " (holder " + (holder != null ? holder.name : "none")
                       + "), parent " + (transform.parent != null ? transform.parent.name : "none") + ", lossyScale " +
                       transform.lossyScale.ToString("F2", CultureInfo.InvariantCulture) + ", "
                       + c.Bones.Length + " bones, total length " + total.ToString("0.000", CultureInfo.InvariantCulture) + " m");
        for (int i = 0; i < c.Bones.Length; i++)
        {
            Transform b = c.Bones[i];
            ModLog.Verbose("FallChains:   " + b.name + " length " + c.Length[i].ToString("0.0000", CultureInfo.InvariantCulture) + " m, parent " +
                           (b.parent != null ? b.parent.name : "none")
                           + ", world " + target[i].ToString("F3", CultureInfo.InvariantCulture) + ", local " + b.localPosition.ToString("F4", CultureInfo.InvariantCulture) +
                           ", localScale " + b.localScale.ToString("F2", CultureInfo.InvariantCulture));
        }

        ModLog.Verbose("FallChains:   tip world " + target[c.Bones.Length].ToString("F3", CultureInfo.InvariantCulture));
    }

    /// Rotation turning 'from' onto 'to' around a stable axis. Quaternion.FromToRotation picks an arbitrary axis when
    /// the two are (nearly) opposite - in a coil that happens every frame and made the lash twist / spin; then the
    /// bone's last axis is reused.
    private static Quaternion Turn(Chain c, int i, Vector3 from, Vector3 to)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Chain.Turn", LogPace.Often, $"Chain.Turn(c={c}, i={i}, from={from}, to={to})");
        }

        Vector3 f = from.normalized;
        Vector3 t = to.normalized;
        float angle = Vector3.Angle(f, t);
        if (angle < Number0p01)
        {
            Quaternion turnResult = Quaternion.identity;
            if (RuleLog.IsOn())
            {
                ModLog.Every("FallChains.Turn:368", LogPace.Often, $"FallChains.Turn: returns {turnResult} (line 368)");
            }

            return turnResult;
        }

        var axis = Vector3.Cross(f, t);
        if (axis.sqrMagnitude < Epsilon0p0001 || angle > Number170)
        {
            Vector3 last = c.LastAxis[i];
            axis = last.sqrMagnitude > Number0p5 ? Vector3.ProjectOnPlane(last, f) : Vector3.Cross(f, Vector3.up);
            if (axis.sqrMagnitude < Epsilon6)
            {
                axis = Vector3.Cross(f, Vector3.right);
            }
        }

        axis.Normalize();
        c.LastAxis[i] = axis;
        var angleAxis = Quaternion.AngleAxis(angle, axis);
        if (RuleLog.IsOn())
        {
            ModLog.Every("FallChains.Turn:391", LogPace.Often, $"FallChains.Turn: returns {angleAxis} (line 391)");
        }

        return angleAxis;
    }

    private sealed class Chain
    {
        internal Transform[] Bones;
        internal Vector3[] LastAxis; // last turn axis per bone: keeps near-180-degree turns from picking a random axis
        internal float[] Length;
        internal Vector3[] Pos;
        internal Vector3[] Prev; // nodes 0..n (node i = head of bone i, node n = tip)
        internal Quaternion[] RestLocal;
        internal Vector3 TailLocal; // tip of the last bone in its own space
    }
}
