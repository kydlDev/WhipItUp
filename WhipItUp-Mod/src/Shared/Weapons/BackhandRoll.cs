// BackhandRoll.cs - T-005

using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     T-005: the paddle's secondary attack (the Flametal mace's "mace_secondary", user 2026-10-21) gets a wrist roll
///     so the paddle face hits back-handed and upright. Sits on every Player (local and remote: it reads the animator,
///     which plays on every client, so other players see the roll too - nothing is sent over the network). In
///     LateUpdate (after the animator has posed the bones) it adds a rotation to the right hand bone, blended in and
///     out over the clip's normalised time (MaceAltAttack: 2.13 s, wind-up until ~0.46, trail 0.46..0.68, hit at 0.57).
///     Angle, axis and timing are Tunables (ModSettings, Paddle section) for live tuning in KydlTools.
/// </summary>
internal sealed class BackhandRoll : MonoBehaviour
{
    internal const string SecondaryState = "mace_secondary";
    private static readonly int StateHash = Animator.StringToHash(SecondaryState);

    private static readonly AccessTools.FieldRef<Character, Animator> AnimatorRef =
        AccessTools.FieldRefAccess<Character, Animator>("m_animator");

    private static readonly AccessTools.FieldRef<Humanoid, VisEquipment> VisRef =
        AccessTools.FieldRefAccess<Humanoid, VisEquipment>("m_visEquipment");

    private static readonly AccessTools.FieldRef<VisEquipment, int> RightItemRef =
        AccessTools.FieldRefAccess<VisEquipment, int>("m_rightItem");

    /// Stable hashes of every item with the mace attack 2 (Paddle_V#, Flogger_V#) (VisEquipment.m_rightItem holds the
    /// hash of the equipped item's prefab name).
    private static readonly HashSet<int> RollItems = new();

    private string _phase = "idle";

    private Player _player;

    private void Awake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BackhandRoll.Awake(): {name}");
        }

        _player = GetComponent<Player>();
    }

    private void LateUpdate()
    {
        if (_player == null || !ModSettings.On)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.LateUpdate:56", LogPace.Often,
                    $"BackhandRoll.LateUpdate: returns (line 56): _player={_player}");
            }

            return;
        }

        VisEquipment vis = VisRef(_player);
        if (vis == null || !RollItems.Contains(RightItemRef(vis)))
        {
            SetPhase("idle", 0f, 0f);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.LateUpdate:71", LogPace.Often,
                    $"BackhandRoll.LateUpdate: returns (line 71): _player={_player}");
            }

            return;
        }

        Animator animator = AnimatorRef(_player);
        float t = 0f;
        if (animator == null || !TryStateTime(animator, out t))
        {
            SetPhase("idle", 0f, 0f);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.LateUpdate:88", LogPace.Often,
                    $"BackhandRoll.LateUpdate: returns (line 88): _player={_player}");
            }

            return;
        }

        float w = Weight(t);
        if (w <= 0f)
        {
            SetPhase(t < ModSettings.BackhandInFull.Value ? "wind-up" : "done", t, w);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.LateUpdate:103", LogPace.Often,
                    $"BackhandRoll.LateUpdate: returns (line 103): _player={_player}");
            }

            return;
        }

        Transform
            hand = vis.m_rightHand != null
                ? vis.m_rightHand.parent
                : null; // m_rightHand = the attach point; its parent = the hand bone
        if (hand == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Warn("BackhandRoll: no right hand bone on " + _player.GetPlayerName());
            }

            return;
        }

        hand.localRotation = hand.localRotation *
                             Quaternion.AngleAxis(ModSettings.BackhandAngle.Value * w, ModSettings.BackhandAxis);
        SetPhase(w >= 1f ? "rolled" : "rolling", t, w);
    }

    internal static bool RegisterItem(string prefabName)
    {
        bool add = RollItems.Add(prefabName.GetStableHashCode());
        if (RuleLog.IsOn())
        {
            ModLog.Every("BackhandRoll.RegisterItem:125", LogPace.Often,
                $"BackhandRoll.RegisterItem: returns {add} (line 125)");
        }

        return add;
    }

    /// Normalised time (0..1) of mace_secondary on any layer (current state, or the next one while blending into it).
    private static bool TryStateTime(Animator a, out float t)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BackhandRoll.TryStateTime", LogPace.Often, $"BackhandRoll.TryStateTime(a={a})");
        }

        for (int layer = 0; layer < a.layerCount; layer++)
        {
            AnimatorStateInfo cur = a.GetCurrentAnimatorStateInfo(layer);
            if (cur.shortNameHash == StateHash)
            {
                t = cur.normalizedTime;
                bool tryStateTime = t >= 0f;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BackhandRoll.TryStateTime:150", LogPace.Often,
                        $"BackhandRoll.TryStateTime: returns {tryStateTime} (line 150)");
                }

                return tryStateTime;
            }

            if (a.IsInTransition(layer))
            {
                AnimatorStateInfo next = a.GetNextAnimatorStateInfo(layer);
                if (next.shortNameHash == StateHash)
                {
                    t = next.normalizedTime;
                    bool tryStateTimeResult = t >= 0f;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BackhandRoll.TryStateTime:168", LogPace.Often,
                            $"BackhandRoll.TryStateTime: returns {tryStateTimeResult} (line 168)");
                    }

                    return tryStateTimeResult;
                }
            }
        }

        t = -1f;
        bool tryStateTimeValue = t >= 0f;
        if (RuleLog.IsOn())
        {
            ModLog.Every("BackhandRoll.TryStateTime:183", LogPace.Often,
                $"BackhandRoll.TryStateTime: returns {tryStateTimeValue} (line 183)");
        }

        return tryStateTimeValue;
    }

    /// 0 before InStart, smooth ramp to 1 at InFull, 1 until OutStart, smooth ramp to 0 at OutEnd.
    internal static float Weight(float t)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BackhandRoll.Weight", LogPace.Often, $"BackhandRoll.Weight(t={t})");
        }

        float a = ModSettings.BackhandInStart.Value;
        float b = ModSettings.BackhandInFull.Value;
        float c = ModSettings.BackhandOutStart.Value;
        float d = ModSettings.BackhandOutEnd.Value;
        if (t <= a || t >= d)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.Weight:205", LogPace.Often,
                    $"BackhandRoll.Weight: returns 0f (line 205) - inputs (t={t})");
            }

            return 0f;
        }

        if (t < b)
        {
            float weightResult = Mathf.SmoothStep(0f, 1f, (t - a) / Mathf.Max(0.001f, b - a));
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.Weight:216", LogPace.Often, $"BackhandRoll.Weight: returns {weightResult} (line 216)");
            }

            return weightResult;
        }

        if (t <= c)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.Weight:227", LogPace.Often,
                    $"BackhandRoll.Weight: returns 1f (line 227) - inputs (t={t})");
            }

            return 1f;
        }

        float weightValue = Mathf.SmoothStep(1f, 0f, (t - c) / Mathf.Max(0.001f, d - c));
        if (RuleLog.IsOn())
        {
            ModLog.Every("BackhandRoll.Weight:237", LogPace.Often, $"BackhandRoll.Weight: returns {weightValue} (line 237)");
        }

        return weightValue;
    }

    private void SetPhase(string phase, float t, float w)
    {
        if (phase == _phase)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BackhandRoll.SetPhase:251", LogPace.Often,
                    $"BackhandRoll.SetPhase: returns (line 251) - inputs (phase={phase}, t={t}, w={w})");
            }

            return;
        }

        _phase = phase;
        ModLog.Verbose("BackhandRoll: " + (_player != null ? _player.GetPlayerName() : "?") + " " + phase + " at t " +
                       t.ToString("0.00", CultureInfo.InvariantCulture) + " (weight " + w.ToString("0.00", CultureInfo.InvariantCulture)
                       + ", angle " + ModSettings.BackhandAngle.Value + " around " + ModSettings.BackhandAxis + ")");
    }
}
