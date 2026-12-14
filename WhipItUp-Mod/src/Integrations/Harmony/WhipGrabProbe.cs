// WhipGrabProbe.cs - T-020 (D-101) diagnosis, debug log only

using System.Globalization;
using System;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

/// <summary>
///     T-020 (D-101) diagnosis, debug log only: when the local player's whip attack 2 runs its melee hit check, log the
///     nearest creature in front (distance, angle off the aim, its height) and the attack's ray shape. A 'grabbed' line
///     (GrabPullPatch) right after = hit; none = miss, and this line says where the creature was.
/// </summary>
[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
internal static class WhipGrabProbe
{
    private const float Number0p5 = 0.5f;
    private const float Number3 = 3f;
    private const float Number60 = 60f;

    private static readonly AccessTools.FieldRef<Attack, Humanoid> CharacterRef =
        AccessTools.FieldRefAccess<Attack, Humanoid>("m_character");

    private static readonly AccessTools.FieldRef<Humanoid, bool> SecondaryRef =
        AccessTools.FieldRefAccess<Humanoid, bool>("m_currentAttackIsSecondary");

    [HarmonyPrefix]
    private static void Prefix(Attack __instance)
    {
        Humanoid who = ProbedHumanoid(__instance);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipGrabProbe.Prefix", LogPace.Often,
                $"WhipGrabProbe.Prefix: whip attack 2 of the local player {who != null} - inputs (__instance={__instance})");
        }

        if (who != null)
        {
            Character best = NearestInFront(__instance, who, out float bestDist, out float bestAngle);
            ModLog.Verbose(Describe(__instance, who, best, bestDist, bestAngle));
        }
    }

    /// The local player when this is the whip's attack 2 and debug logging is on; otherwise null.
    private static Humanoid ProbedHumanoid(Attack attack)
    {
        Humanoid who = null;
        if (ModSettings.On && ModSettings.DebugLog.Value && attack != null)
        {
            Humanoid h = CharacterRef(attack);
            ItemDrop.ItemData w = h != null && h == Player.m_localPlayer && SecondaryRef(h) ? h.GetCurrentWeapon() : null;
            bool isWhip = w != null && w.m_dropPrefab != null &&
                          w.m_dropPrefab.name.StartsWith(WhipItems.FamilyName + "_V", StringComparison.Ordinal);
            who = isWhip ? h : null;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipGrabProbe.ProbedHumanoid", LogPace.Often,
                $"WhipGrabProbe.ProbedHumanoid: returns {who} - inputs (attack={attack})");
        }

        return who;
    }

    /// The living non-player creature closest in front of the player (within range + 3 m and 60 degrees), or null.
    private static Character NearestInFront(Attack attack, Humanoid who, out float bestDist, out float bestAngle)
    {
        Character best = null;
        bestDist = float.MaxValue;
        bestAngle = 0f;
        Vector3 me = who.transform.position;
        Vector3 fwd = who.transform.forward;
        foreach (Character c in Character.GetAllCharacters())
        {
            bool candidate = c != null && c != who && !c.IsDead() && !c.IsPlayer();
            Vector3 d = candidate ? c.transform.position - me : Vector3.zero;
            d.y = 0f;
            float dist = d.magnitude;
            float angle = Vector3.Angle(fwd, d);
            if (candidate && dist <= attack.m_attackRange + Number3 && angle <= Number60 && dist < bestDist)
            {
                best = c;
                bestDist = dist;
                bestAngle = angle;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipGrabProbe.NearestInFront", LogPace.Often,
                $"WhipGrabProbe.NearestInFront: returns {best} at {bestDist} m, {bestAngle} deg");
        }

        return best;
    }

    /// One log line: the attack's ray shape and where the nearest creature is.
    private static string Describe(Attack attack, Humanoid who, Character best, float bestDist, float bestAngle)
    {
        string shape = "range " + attack.m_attackRange + ", angle " + attack.m_attackAngle + ", height " +
                       attack.m_attackHeight + ", width " + attack.m_attackRayWidth
                       + ", char heights " + attack.m_attackHeightChar1 + " / " + attack.m_attackHeightChar2;
        string line;
        if (best == null)
        {
            line = "Whip: attack 2 hit check (" + shape + ") - no creature within " +
                   (attack.m_attackRange + Number3) + " m / 60 deg in front";
        }
        else
        {
            float centre = best.GetCenterPoint().y - who.transform.position.y;
            bool inside = bestDist <= attack.m_attackRange && bestAngle <= attack.m_attackAngle * Number0p5;
            line = "Whip: attack 2 hit check (" + shape + ") - nearest in front: " + best.name + " at " +
                   bestDist.ToString("0.0", CultureInfo.InvariantCulture) + " m, " +
                   bestAngle.ToString("0", CultureInfo.InvariantCulture) + " deg off the aim, height " +
                   best.GetHeight().ToString("0.0", CultureInfo.InvariantCulture) + " m, centre " +
                   centre.ToString("0.0", CultureInfo.InvariantCulture) + " m above your feet" +
                   (inside ? " (inside range + cone)" : " (OUTSIDE range or cone)");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipGrabProbe.Describe", LogPace.Often, $"WhipGrabProbe.Describe: returns {line}");
        }

        return line;
    }
}
