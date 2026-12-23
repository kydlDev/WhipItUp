// WhipCoil.cs - the idle coil of a whip visual: its points, its health check and the grab helix

using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     The idle coil of one whip visual in world space (loops hanging under the hand or lying on a board) with the
///     values the in-game health check reads. Split out of WhipMotion (PROJECT_RULES 7: classes under 500 lines).
/// </summary>
internal sealed class WhipCoil
{
    private const float ShiftEaseBones = 4f;
    private const float Epsilon10 = 1e-10f;
    private const float Epsilon8 = 1e-8f;
    private const float Epsilon5 = 1e-5f;
    private const float Epsilon0p0001 = 1e-4f;
    private const float Epsilon6 = 1e-6f;
    private const float LongAgo = 99f;

    private const double
        CoilMismatchTolerance =
            0.01; // m: more than 1 cm between a bone and its node = the bones do not follow the coil

    private const double
        CoilTurnToleranceDeg =
            3.0; // deg: the side shift and the radius ease bend a bone a little more than the pure chord angle

    private float _longest;
    private float _radiusUsed;
    private bool _radiusWarned;

    /// The coil points in world space, one per node; null until built.
    internal Vector3[] Points { get; private set; }

    /// True once the settled coil's points were logged; reset when the coil winds out again.
    internal bool Logged { get; set; }

    /// Zero = the hand rule (coil hangs under the handle); set = the coil lies in this plane (item stand board).
    internal Vector3 Normal { get; set; }

    /// Result of the last coil health check (every 3 s while coiled); null = not checked yet.
    internal bool? LastOk { get; private set; }

    internal string LastDetail { get; private set; }
    internal float LastAt { get; private set; } = -LongAgo;

    /// The coil's 'down' for a handle axis: in the hand the world down across the handle; on a board the in-plane
    /// perpendicular that points down.
    internal static Vector3 CoilDown(Vector3 axis, Vector3 planeNormal, Vector3 fallbackRight)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.CoilDown", LogPace.Often,
                $"WhipCoil.CoilDown(axis={axis}, planeNormal={planeNormal}, fallbackRight={fallbackRight})");
        }

        Vector3 down;
        if (planeNormal != Vector3.zero)
        {
            down = Vector3.Cross(planeNormal, axis);
            if (Vector3.Dot(down, Vector3.down) < 0f)
            {
                down = -down;
            }

            if (down.sqrMagnitude > Epsilon6)
            {
                Vector3 coilDown = down.normalized;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("WhipCoil.CoilDown:432", LogPace.Often,
                        $"WhipCoil.CoilDown: returns {coilDown} (line 432)");
                }

                return coilDown;
            }
        }

        down = Vector3.ProjectOnPlane(Vector3.down, axis);
        if (down.sqrMagnitude < Epsilon0p0001)
        {
            down = Vector3.ProjectOnPlane(fallbackRight, axis);
        }

        Vector3 coilDownResult = down.normalized;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.CoilDown:450", LogPace.Often,
                $"WhipCoil.CoilDown: returns {coilDownResult} (line 450)");
        }

        return coilDownResult;
    }

    /// The idle coil in world space, rebuilt every frame from the real chain (node spacing = the simulated bone
    /// lengths, so the length constraint never fights the targets): loops hanging under the hand in the vertical plane
    /// through the handle axis, side by side (each loop shifted along the plane normal). Expected outcome: a coil with
    /// one point per node.
    internal bool Build(FallChains chains, Transform visual)
    {
        bool primed = chains.ChainCount > 0 && chains.SegmentLength(0, 1) > Epsilon5; // not primed yet: no coil
        bool built = false;
        if (primed)
        {
            int n = chains.NodeCount(0);
            if (Points == null || Points.Length != n)
            {
                Points = new Vector3[n];
            }

            LayCoil(chains, visual, n);
            built = Points.Length == n;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.Build", LogPace.Often, $"WhipCoil.Build: returns {built} (primed {primed})");
        }

        return built;
    }

    /// The longest bone of the first chain (m).
    private static float LongestBone(FallChains chains, int n)
    {
        float longest = 0f;
        for (int i = 1; i < n; i++)
        {
            longest = Mathf.Max(longest, chains.SegmentLength(0, i));
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.LongestBone", LogPace.Often, $"WhipCoil.LongestBone: returns {longest} ({n} nodes)");
        }

        return longest;
    }

    /// Fills Points with the loops of the coil.
    private void LayCoil(FallChains chains, Transform visual, int n)
    {
        Vector3 start = chains.RootPosition(0);
        // handle axis from the model origin (middle of the grip) to where the lash starts - no reliance on transform
        // axes or lossyScale (the item's attach chain carries scales that made the coil metres wide: TEST-007 log,
        // mismatch 150 m)
        Vector3 axis = start - visual.position;
        if (axis.sqrMagnitude < Epsilon8)
        {
            axis = visual.up;
        }

        axis.Normalize();
        Vector3 down = CoilDown(axis, Normal, visual.right);
        Vector3 normal = Vector3.Cross(axis, down).normalized;
        float longest = LongestBone(chains, n);
        // a bone longer than the circle's diameter cannot be a chord of it: grow the radius instead of clamping the
        // angle
        float minR = longest * 0.5f * 1.05f;
        float wanted = Mathf.Max(0.03f, ModSettings.WhipCoilRadius.Value); // world metres
        float r = Mathf.Max(wanted, minR);
        if (wanted < minR && !_radiusWarned)
        {
            ModLog.Warn("WhipCoil: CoilRadius " + wanted.ToString("0.000", CultureInfo.InvariantCulture) +
                        " m is smaller than half the longest bone (" +
                        longest.ToString("0.000", CultureInfo.InvariantCulture) + " m) - using " +
                        minR.ToString("0.000", CultureInfo.InvariantCulture) + " m");
        }

        _radiusWarned = _radiusWarned || wanted < minR;
        _radiusUsed = r;
        _longest = longest;
        // centre straight below the lash start: the lash leaves the handle going forward (tangent = handle axis), loops
        // down, back and up - no sharp turn at the collar. CoilDrop slides the whole coil along the handle afterwards.
        Vector3 centre = start + down * r;
        Vector3 d0 = start - centre;
        float r0 = d0.magnitude;
        float a0 = Mathf.Atan2(Vector3.Dot(d0, down), Vector3.Dot(d0, axis));
        Points[0] = start;
        // points on the circle spaced by the CHORD of each bone (2 R sin(da/2) = bone length), so the targets keep the
        // bone lengths exactly; the first point sits on a circle of radius r0 through the lash start and the radius
        // eases to r
        float a = a0;
        float turned = 0f;
        for (int i = 1; i < n; i++)
        {
            float len = chains.SegmentLength(0, i);
            float rr = Mathf.Lerp(r0, r, Mathf.Clamp01(i / 3f));
            float da = 2f * Mathf.Asin(len / (2f * rr)); // len <= 2 rr guaranteed above (r0 = r here)
            a += da;
            turned += da;
            Vector3 p = centre + (axis * Mathf.Cos(a) + down * Mathf.Sin(a)) * rr +
                        normal * (0.02f * turned / (2f * Mathf.PI));
            // exact length from the previous point (the side shift and the radius change would stretch it a little)
            Vector3 d = p - Points[i - 1];
            Points[i] = d.sqrMagnitude > Epsilon10 ? Points[i - 1] + d.normalized * len : p;
        }

        Vector3 shift = axis * ModSettings.WhipCoilDrop.Value;
        for (int i = 1; i < n; i++)
        {
            // ease the shift in so the first bones stay attached
            Points[i] += shift * Mathf.Clamp01(i / ShiftEaseBones);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.LayCoil", LogPace.Often,
                $"WhipCoil.LayCoil(): {n} points, radius {r} (wanted {wanted}), longest bone {longest}");
        }
    }

    /// Distance s (m) along the lash: first straight to the target's body, then a helix around it (radius r, slowly
    /// going down).
    internal static Vector3 GrabTarget(Vector3 start, Vector3 head, float s, float r)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.GrabTarget", LogPace.Often,
                $"WhipCoil.GrabTarget(start={start}, head={head}, s={s}, r={r})");
        }

        Vector3 toHead = head - start;
        float reach = Mathf.Max(0.01f, toHead.magnitude - r);
        if (s <= reach)
        {
            Vector3 grabTarget = start + toHead.normalized * s;
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipCoil.GrabTarget:708", LogPace.Often,
                    $"WhipCoil.GrabTarget: returns {grabTarget} (line 708)");
            }

            return grabTarget;
        }

        float a = (s - reach) / r;
        Vector3 side = Vector3.Cross(Vector3.up, toHead.normalized).normalized;
        var back = Vector3.Cross(side, Vector3.up);
        Vector3 grabTargetResult =
            head + (side * Mathf.Cos(a) - back * Mathf.Sin(a)) * r + Vector3.down * (0.02f * a);
        Vector3 grabTarget2 = grabTargetResult;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.GrabTarget:723", LogPace.Often,
                $"WhipCoil.GrabTarget: returns {grabTarget2} (line 723)");
        }

        return grabTarget2;
    }


    /// Coil health with the values the code expects (user, 2026-10-24: a value that is not what the code expects is a
    /// WARNING, not info). mismatch: bones vs simulated nodes, expected 0 (the targets keep the bone lengths). max bone
    /// turn: the bend between two bones on a circle of radius r is the chord angle 2 asin(L / 2r) of the longest bone
    /// L. A CHECK OFF warning is written by ModLog when either is off. lossyScale is the item's attach-chain scale:
    /// only informative (the coil is sized in world metres, not by it). Expected outcome: returns whether both checks
    /// were inside their tolerance.
    internal bool LogHealth(FallChains chains, Transform visual)
    {
        float expectedTurn = _longest > 1e-5f && _radiusUsed > 1e-5f
            ? 2f * Mathf.Asin(Mathf.Clamp01(_longest / (2f * _radiusUsed))) * Mathf.Rad2Deg
            : 0f;
        bool mismatchOk = ModLog.Check("WhipCoil: coil bone/node mismatch", chains.LastMismatch, 0.0,
            CoilMismatchTolerance, "m");
        bool turnOk = ModLog.Check("WhipCoil: coil max bone turn (radius " +
                                   _radiusUsed.ToString("0.000", CultureInfo.InvariantCulture) +
                                   " m, longest bone "
                                   + _longest.ToString("0.000", CultureInfo.InvariantCulture) + " m)",
            chains.LastMaxTurn, expectedTurn,
            CoilTurnToleranceDeg, "deg");
        ModLog.Verbose("WhipCoil: coil - radius setting " + ModSettings.WhipCoilRadius.Value + " m, used " +
                       _radiusUsed.ToString("0.000", CultureInfo.InvariantCulture)
                       + " m, bone 0-1 " + chains.SegmentLength(0, 1).ToString("0.000", CultureInfo.InvariantCulture) +
                       " m, lossyScale " +
                       visual.lossyScale.ToString("F2", CultureInfo.InvariantCulture) +
                       " (info only, not used for sizing)");
        LastOk = mismatchOk && turnOk;
        LastAt = Time.time;
        LastDetail = "mismatch " + chains.LastMismatch.ToString("0.000", CultureInfo.InvariantCulture) +
                     " m (expected 0 +- " +
                     CoilMismatchTolerance + "), max bone turn "
                     + chains.LastMaxTurn.ToString("0.0", CultureInfo.InvariantCulture) + " deg (expected " +
                     expectedTurn.ToString("0.0", CultureInfo.InvariantCulture) +
                     " +- " + CoilTurnToleranceDeg + "), radius " +
                     _radiusUsed.ToString("0.000", CultureInfo.InvariantCulture) + " m";
        bool logCoilHealth = mismatchOk && turnOk;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipCoil.LogHealth:576", LogPace.Often,
                $"WhipCoil.LogHealth: returns {logCoilHealth} (line 576)");
        }

        return logCoilHealth;
    }
}
