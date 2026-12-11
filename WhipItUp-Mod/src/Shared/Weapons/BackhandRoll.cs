using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
/// T-005: the paddle's secondary attack (the Flametal mace's "mace_secondary", user 2026-10-21) gets a wrist roll so the paddle face
/// hits back-handed and upright. Sits on every Player (local and remote: it reads the animator, which plays on every client, so other
/// players see the roll too - nothing is sent over the network). In LateUpdate (after the animator has posed the bones) it adds a
/// rotation to the right hand bone, blended in and out over the clip's normalised time (MaceAltAttack: 2.13 s, wind-up until ~0.46,
/// trail 0.46..0.68, hit at 0.57). Angle, axis and timing are Tunables (ModSettings, Paddle section) for live tuning in KydlTools.
/// </summary>
internal sealed class BackhandRoll : MonoBehaviour
{
    public const string SecondaryState = "mace_secondary";
    static readonly int StateHash = Animator.StringToHash(SecondaryState);
    static readonly AccessTools.FieldRef<Character, Animator> AnimatorRef = AccessTools.FieldRefAccess<Character, Animator>("m_animator");
    static readonly AccessTools.FieldRef<Humanoid, VisEquipment> VisRef = AccessTools.FieldRefAccess<Humanoid, VisEquipment>("m_visEquipment");
    static readonly AccessTools.FieldRef<VisEquipment, int> RightItemRef = AccessTools.FieldRefAccess<VisEquipment, int>("m_rightItem");
    /// Stable hashes of every item with the mace attack 2 (Paddle_V#, Flogger_V#) (VisEquipment.m_rightItem holds the hash of the equipped item's prefab name).
    static readonly HashSet<int> RollItems = new HashSet<int>();

    Player _player;
    string _phase = "idle";

    public static bool RegisterItem(string prefabName) { return RollItems.Add(prefabName.GetStableHashCode()); }

    void Awake() { _player = GetComponent<Player>(); }

    void LateUpdate()
    {
        if (_player == null || !ModSettings.On) { if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.LateUpdate:35", 2d, $"BackhandRoll.LateUpdate: returns (line 35) - when _player == null || !ModSettings.On: _player={(_player)}, ModSettings.On={(ModSettings.On)}"); return; }
        var vis = VisRef(_player);
        if (vis == null || !RollItems.Contains(RightItemRef(vis))) { SetPhase("idle", 0f, 0f); { if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.LateUpdate:37", 2d, $"BackhandRoll.LateUpdate: returns (line 37) - when vis == null || !RollItems.Contains(RightItemRef(vis)): vis={(vis)}"); return; } }
        var animator = AnimatorRef(_player);
        float t = 0f;
        if (animator == null || !TryStateTime(animator, out t)) { SetPhase("idle", 0f, 0f); { if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.LateUpdate:40", 2d, $"BackhandRoll.LateUpdate: returns (line 40) - when animator == null || !TryStateTime(animator, out t): animator={(animator)}, t={(t)}"); return; } }
        float w = Weight(t);
        if (w <= 0f) { SetPhase(t < ModSettings.BackhandInFull.Value ? "wind-up" : "done", t, w); { if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.LateUpdate:42", 2d, $"BackhandRoll.LateUpdate: returns (line 42) - when w <= 0f: w={(w)}"); return; } }
        var hand = vis.m_rightHand != null ? vis.m_rightHand.parent : null;     // m_rightHand = the attach point; its parent = the hand bone
        if (hand == null) { ModLog.Warn("BackhandRoll: no right hand bone on " + _player.GetPlayerName()); return; }
        hand.localRotation = hand.localRotation * Quaternion.AngleAxis(ModSettings.BackhandAngle.Value * w, ModSettings.BackhandAxis);
        SetPhase(w >= 1f ? "rolled" : "rolling", t, w);
    }

    /// Normalised time (0..1) of mace_secondary on any layer (current state, or the next one while blending into it).
    static bool TryStateTime(Animator a, out float t)
    {
        if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.TryStateTime", 2d, $"BackhandRoll.TryStateTime(a={a})");
        for (int layer = 0; layer < a.layerCount; layer++)
        {
            var cur = a.GetCurrentAnimatorStateInfo(layer);
            if (cur.shortNameHash == StateHash) { t = cur.normalizedTime; { var tryStateTime = t >= 0f; if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.TryStateTime:56", 2d, $"BackhandRoll.TryStateTime: returns {tryStateTime} (line 56)"); return tryStateTime; } }
            if (a.IsInTransition(layer))
            {
                var next = a.GetNextAnimatorStateInfo(layer);
                if (next.shortNameHash == StateHash) { t = next.normalizedTime; { var tryStateTimeResult = t >= 0f; if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.TryStateTime:60", 2d, $"BackhandRoll.TryStateTime: returns {tryStateTimeResult} (line 60)"); return tryStateTimeResult; } }
            }
        }
        t = -1f;
        { var tryStateTimeValue = t >= 0f; if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.TryStateTime:64", 2d, $"BackhandRoll.TryStateTime: returns {tryStateTimeValue} (line 64)"); return tryStateTimeValue; }
    }

    /// 0 before InStart, smooth ramp to 1 at InFull, 1 until OutStart, smooth ramp to 0 at OutEnd.
    internal static float Weight(float t)
    {
        if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.Weight", 2d, $"BackhandRoll.Weight(t={t})");
        float a = ModSettings.BackhandInStart.Value, b = ModSettings.BackhandInFull.Value;
        float c = ModSettings.BackhandOutStart.Value, d = ModSettings.BackhandOutEnd.Value;
        if (t <= a || t >= d) { if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.Weight:73", 2d, $"BackhandRoll.Weight: returns 0f (line 73) - inputs (t={t})"); return 0f; }
        if (t < b) { var weightResult = Mathf.SmoothStep(0f, 1f, (t - a) / Mathf.Max(0.001f, b - a)); if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.Weight:74", 2d, $"BackhandRoll.Weight: returns {weightResult} (line 74)"); return weightResult; }
        if (t <= c) { if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.Weight:75", 2d, $"BackhandRoll.Weight: returns 1f (line 75) - inputs (t={t})"); return 1f; }
        { var weightValue = Mathf.SmoothStep(1f, 0f, (t - c) / Mathf.Max(0.001f, d - c)); if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.Weight:76", 2d, $"BackhandRoll.Weight: returns {weightValue} (line 76)"); return weightValue; }
    }

    void SetPhase(string phase, float t, float w)
    {
        if (phase == _phase) { if (RuleLog.IsOn()) ModLog.Every("BackhandRoll.SetPhase:81", 2d, $"BackhandRoll.SetPhase: returns (line 81) - inputs (phase={phase}, t={t}, w={w})"); return; }
        _phase = phase;
        ModLog.Verbose("BackhandRoll: " + (_player != null ? _player.GetPlayerName() : "?") + " " + phase + " at t " + t.ToString("0.00") + " (weight " + w.ToString("0.00")
            + ", angle " + ModSettings.BackhandAngle.Value + " around " + ModSettings.BackhandAxis + ")");
    }
}
