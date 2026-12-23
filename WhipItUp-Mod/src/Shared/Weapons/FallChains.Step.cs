// FallChains.Step.cs - the per-step simulation

using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

internal sealed partial class FallChains : MonoBehaviour
{
    /// The per-frame numbers of the simulation, after the driver has set Pull / GravityScale.
    private StepParams StepFor(float dt)
    {
        // shape keeping: a weak pull toward the rest shape per second (linear; at the user's 0.03 gravity wins and the
        // falls hang limp); a driver may replace it (the whip's coil / lash / grab)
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
                $"FallChains.StepFor: returns pull {sp.Pull}, ground {sp.Ground}, keep {sp.Keep}, inertia " +
                $"{sp.Inertia}");
        }

        return sp;
    }

    /// The y of the ground below a dropped item (a bone never goes under it); minus infinity when held or in the air.
    private float GroundHeight()
    {
        float ground = float.NegativeInfinity;
        RaycastHit hit;
        if (Grounded && Physics.Raycast(transform.position + Vector3.up * GroundRayLift,
                Vector3.down, out hit, GroundRayLength,
                GroundMask))
        {
            ground = hit.point.y + GroundClearance;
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
            ModLog.Every("FallChains.TargetsOf", LogPace.Often,
                $"FallChains.TargetsOf: returns {target.Length} targets");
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

    /// Verlet step: the root follows the handle, inertia &lt; 1 lets the falls partly move with it.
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
            if (Snap >= FullSnap)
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

    /// Debug log of a (re)prime: why, held or not, and every bone's name, measured length, parent and world position.
    private void LogPrime(int ci, Chain c, Vector3[] target, string why)
    {
        _primes++;
        if (!ModLog.DebugOn)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("FallChains.LogPrime", LogPace.Seldom,
                    $"FallChains.LogPrime: debug off, primes {_primes}");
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
                       + c.Bones.Length + " bones, total length " +
                       total.ToString("0.000", CultureInfo.InvariantCulture) + " m");
        for (int i = 0; i < c.Bones.Length; i++)
        {
            Transform b = c.Bones[i];
            ModLog.Verbose("FallChains:   " + b.name + " length " +
                           c.Length[i].ToString("0.0000", CultureInfo.InvariantCulture) + " m, parent " +
                           (b.parent != null ? b.parent.name : "none")
                           + ", world " + target[i].ToString("F3", CultureInfo.InvariantCulture) + ", local " +
                           b.localPosition.ToString("F4", CultureInfo.InvariantCulture) +
                           ", localScale " + b.localScale.ToString("F2", CultureInfo.InvariantCulture));
        }

        ModLog.Verbose("FallChains:   tip world " +
                       target[c.Bones.Length].ToString("F3", CultureInfo.InvariantCulture));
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
        if (angle < SmallestAngle)
        {
            Quaternion turnResult = Quaternion.identity;
            if (RuleLog.IsOn())
            {
                ModLog.Every("FallChains.Turn:368", LogPace.Often, $"FallChains.Turn: returns {turnResult} (line 368)");
            }

            return turnResult;
        }

        var axis = Vector3.Cross(f, t);
        if (axis.sqrMagnitude < Epsilon0p0001 || angle > OppositeAngle)
        {
            Vector3 last = c.LastAxis[i];
            axis = last.sqrMagnitude > MinAxisSquare ? Vector3.ProjectOnPlane(last, f) : Vector3.Cross(f, Vector3.up);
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
}
