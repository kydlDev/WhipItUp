// WhipMotion.cs - Drives the whip's lash (one FallChains chain) by what its holder does (D-034), on every client ...

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using WhipItUp.Sounds;

namespace WhipItUp.Weapons;

/// <summary>
///     Drives the whip's lash (one FallChains chain) by what its holder does (D-034), on every client from the holder's
///     animator:
///     * idle (held, not attacking): the lash is gathered in coils at the hand (coil targets in the whip's own space,
///     strong pull);
///     * grab (attack 2 hit, attacker's client only): the lash runs to the target and wraps its body (helix, D-086) for
///     GrabSeconds;
///     * attacking (club combo, attack 2): the lash snaps straight along the swing (pull toward the straight rest
///     shape, little gravity),
///     then winds back into the coil over CoilReturnSeconds;
///     * dropped: plain hanging physics on the ground (FallChains defaults). Tunables: ModSettings "Whip".
/// </summary>
internal sealed class WhipMotion : MonoBehaviour, IFallDriver
{
    private const float Number3 = 3f;
    private const int Number4 = 4;
    private const float Number0p5 = 0.5f;
    private const float Number0p25 = 0.25f;
    private const double Number0p03 = 0.03;
    private const float Number60 = 60f;
    private const float Number0p01 = 0.01f;
    private const float Epsilon5 = 1e-5f;
    private const float Number99 = 99f;

    private static readonly AccessTools.FieldRef<Character, Animator> AnimatorRef =
        AccessTools.FieldRefAccess<Character, Animator>("m_animator");

    /// Animator states that count as "attacking" (club combo + the spear-throw clip of attack 2).
    private static readonly Dictionary<int, string> AttackStates = new();

    // ---- read by the in-game tests (Testing/InGameTests, run by the user's GameProbe)
    // ----------------------------------------------
    /// Every enabled whip visual (held, dropped, in the viewer).
    internal static readonly List<WhipMotion> Live = new();

    private bool _attachTried;

    // ---- custom whip clips (T-013): attached to the holder's animator while this visual exists
    // ---------------------------------
    private Animator _attached;

    private readonly WhipCoil _coil = new();
    private readonly WhipCrack _crack = new();

    private Character _grabLogged;
    private Character _grabTarget;
    private float _grabTime = -99f;

    private string _keyedClip;
    private float _nextDiag;
    private float _nextKeyedLog;
    private float _sinceAttack = 99f;
    private string _stand;

    private int _standChecked = -1;
    private float _standNextCheck;

    private bool _standPosed;
    static WhipMotion()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipMotion.WhipMotion(): attack states {AttackStates.Count}");
        }

        foreach (string n in new[]
                 {
                     "swing_sword 0", "swing_sword 1", "swing_sword 2", "swing_longsword0", "swing_longsword1",
                     "swing_longsword2", "spear_throw"
                 })
        {
            AttackStates[Animator.StringToHash(n)] = n;
        }
    }

    internal string Mode { get; private set; } = "";

    internal Character Holder { get; private set; }

    /// Result of the last coil health check (every 3 s while coiled); null = not checked yet.
    internal bool? LastCoilOk => _coil.LastOk;

    internal string LastCoilDetail => _coil.LastDetail;
    internal float LastCoilAt => _coil.LastAt;

    private void OnEnable()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipMotion.OnEnable(): {name}");
        }

        Holder = GetComponentInParent<Character>();
        _sinceAttack = Number99;
        _grabTarget = null;
        _attachTried = false;
        _standChecked = -1;
        _standPosed = false;
        _coil.Normal = Vector3.zero;
        Live.Add(this);
    }

    private void OnDisable()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WhipMotion.OnDisable(): live {Live.Count}");
        }

        Live.Remove(this);
        if (_attachTried)
        {
            WhipAnimations.Detach(_attached, Holder != null ? Holder.name : "a whip holder");
        }

        _attachTried = false;
        _attached = null;
    }

    public void Drive(FallChains chains, float dt)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.Drive", LogPace.Often,
                $"WhipMotion.Drive(): holder {(Holder != null ? Holder.name : "none")}, dt {dt}, mode {Mode}");
        }

        // the game instantiates the equipped visual first and parents it to the hand afterwards: look the holder up
        // until found
        if (Holder == null)
        {
            Holder = GetComponentInParent<Character>();
        }

        if (Holder == null)
        {
            DriveWithoutHolder(chains);
        }
        else
        {
            DriveHeld(chains, dt);
        }
    }

    /// User bug report 2026-10-25 (D-108): a whip on an item stand or an armor stand must hang coiled, not as a loose
    /// rope. Those stands show the item's visual without a Character; a dropped whip (ItemDrop) stays free.
    private void DriveWithoutHolder(FallChains chains)
    {
        string stand = StandName();
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.DriveWithoutHolder", LogPace.Often,
                $"WhipMotion.DriveWithoutHolder(): stand {stand ?? "none"}, chains {chains.ChainCount}");
        }

        if (stand == null)
        {
            SetMode("free (dropped)");
        }
        else
        {
            if (stand == "item stand" && !_standPosed && chains.ChainCount > 0 && chains.SegmentLength(0, 1) > Epsilon5)
            {
                _standPosed = true;
                _coil.Normal = WhipStand.LayIntoBoard(transform, GetComponentInParent<ItemStand>(),
                    chains.RootPosition(0));
            }

            DriveCoil(chains, 1f, "coiled (" + stand + ")");
        }
    }

    /// The whip in a character's hand: grab, keyed lash, plain lash or the idle coil, in that order.
    private void DriveHeld(FallChains chains, float dt)
    {
        if (!_attachTried)
        {
            _attachTried = true;
            _attached = AnimatorRef(Holder);
            WhipAnimations.Attach(_attached, Holder.name);
        }

        bool attacking = IsAttacking();
        _sinceAttack = attacking ? 0f : _sinceAttack + dt;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.DriveHeld", LogPace.Often,
                $"WhipMotion.DriveHeld(): attacking {attacking}, since attack {_sinceAttack}, grab {_grabTarget != null}");
        }

        if (_grabTarget != null && Time.time - _grabTime < ModSettings.WhipGrabSeconds.Value && !_grabTarget.IsDead())
        {
            DriveGrab(chains);
        }
        else
        {
            _grabTarget = null;
            DriveLash(chains, attacking);
        }
    }

    /// The lash of a held whip that grabs nothing: the keyed clip, a plain lash while attacking, else the idle coil.
    private void DriveLash(FallChains chains, bool attacking)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.DriveLash", LogPace.Often,
                $"WhipMotion.DriveLash(): attacking {attacking}, mode {Mode}, since attack {_sinceAttack}");
        }

        if (DriveKeyed(chains))
        {
            _sinceAttack = 0f;
        }
        else if (attacking)
        {
            chains.Pull = ModSettings.WhipLashStiffness.Value;
            chains.GravityScale = ModSettings.WhipLashGravity.Value;
            SetMode("lash");
        }
        else
        {
            // idle: wind into the coil quickly (linear blend over CoilReturnSeconds), no gravity once coiled
            DriveCoil(chains, Mathf.Clamp01(_sinceAttack / Mathf.Max(Number0p01, ModSettings.WhipCoilReturnSeconds.Value)),
                null);
        }
    }

    /// D-086: the lash wraps the target's BODY (centre point, its collider radius); GetHeadPoint threw for a Seeker
    /// (no head).
    private void DriveGrab(FallChains chains)
    {
        Vector3 centre = _grabTarget.GetCenterPoint();
        float radius = Mathf.Max(ModSettings.WhipGrabRadius.Value, _grabTarget.GetRadius() * 1.05f);
        Vector3 start = transform.position;
        float seg = chains.ChainCount > 0 ? chains.SegmentLength(0, 1) : 0.1f;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.DriveGrab", LogPace.Often,
                $"WhipMotion.DriveGrab(): target {_grabTarget.name}, centre {centre}, radius {radius}");
        }

        if (_grabLogged != _grabTarget)
        {
            _grabLogged = _grabTarget;
            ModLog.Verbose("WhipMotion: grab wraps " + _grabTarget.name + " at its centre " +
                           centre.ToString("F2", CultureInfo.InvariantCulture) + ", radius " +
                           radius.ToString("0.00", CultureInfo.InvariantCulture) + " m (collider " +
                           _grabTarget.GetRadius().ToString("0.00", CultureInfo.InvariantCulture) + " m, setting " +
                           ModSettings.WhipGrabRadius.Value + " m), " +
                           (centre - start).magnitude.ToString("0.00", CultureInfo.InvariantCulture) + " m away");
        }

        chains.Override = (_, i) => WhipCoil.GrabTarget(start, centre, i * seg, radius);
        chains.Pull = ModSettings.WhipGrabPull.Value;
        chains.GravityScale = 0f;
        SetMode("grab");
    }

    /// The keyed lash of the custom clip that plays now (WhipAnimations / whip_lash_frames.txt): every node on its
    /// keyed position in this visual's space (the model data is in Whip.fbx model units, the visual's scale makes it
    /// game size). Expected outcome: true when it drives.
    private bool DriveKeyed(FallChains chains)
    {
        string clip;
        float t;
        bool drives = WhipAnimations.CurrentLash(_attached, out clip, out t);
        if (drives)
        {
            ApplyKeyed(chains, WhipAnimations.Lash, clip, t);
        }
        else
        {
            _keyedClip = null;
            _crack.Forget();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.DriveKeyed", LogPace.Often,
                $"WhipMotion.DriveKeyed: returns {drives} - inputs (chains={chains})");
        }

        return drives;
    }

    /// Puts every node on its keyed position of this frame and plays the crack of the lash.
    private void ApplyKeyed(FallChains chains, WhipLashFrames lash, string clip, float t)
    {
        Transform self = transform;
        chains.Override = (c, i) => KeyedPoint(lash, clip, t, self, chains, c, i);
        chains.Pull = Number60;
        chains.GravityScale = 0f;
        chains.Snap = 1f; // exactly on the keys: the lash shape is the animation, not physics
        _crack.Play(lash, clip, t, transform, Holder != null ? Holder.name : "?");
        SetMode("keyed lash " + clip);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.ApplyKeyed", LogPace.Often, $"WhipMotion.ApplyKeyed(): clip {clip}, t {t}");
        }

        if (clip != _keyedClip || Time.time >= _nextKeyedLog)
        {
            LogKeyed(chains, lash, clip, t);
            _nextKeyedLog = Time.time + Number0p25;
            _keyedClip = clip;
        }
    }

    /// One node's keyed world position (its own position when the clip has no key for it).
    private static Vector3 KeyedPoint(WhipLashFrames lash, string clip, float t, Transform self, FallChains chains,
        int c, int i)
    {
        float x;
        float y;
        float z;
        Vector3 point = lash.Sample(clip, t, i, out x, out y, out z)
            ? self.TransformPoint(new Vector3(x, y, z))
            : chains.NodePosition(c, i);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.KeyedPoint", LogPace.Often, $"WhipMotion.KeyedPoint: returns {point} (node {i})");
        }

        return point;
    }

    /// The keyed lash's start (checked against the real lash start when the clip changed) and tip, for the log.
    private void LogKeyed(FallChains chains, WhipLashFrames lash, string clip, float t)
    {
        float x;
        float y;
        float z;
        Transform self = transform;
        lash.Sample(clip, t, 0, out x, out y, out z);
        Vector3 start = self.TransformPoint(new Vector3(x, y, z));
        if (clip != _keyedClip && chains.ChainCount > 0)
        {
            ModLog.Check("WhipMotion: keyed lash start vs the real lash start (" + clip + ")",
                (start - chains.RootPosition(0)).magnitude, 0.0, Number0p03, "m");
        }

        lash.Sample(clip, t, chains.ChainCount > 0 ? chains.NodeCount(0) - 1 : 0, out x, out y, out z);
        ModLog.Verbose("WhipMotion: keyed lash " + clip + " t " + t.ToString("0.00", CultureInfo.InvariantCulture) + ", tip " +
                       self.TransformPoint(new Vector3(x, y, z)).ToString("F2", CultureInfo.InvariantCulture) + ", lash start " +
                       start.ToString("F2", CultureInfo.InvariantCulture)
                       + ", visual scale " + self.lossyScale.x.ToString("0.00", CultureInfo.InvariantCulture));
    }

    /// Attack 2 hit on the attacker's client: wrap the target's body (visual).
    internal void StartGrab(Character target)
    {
        _grabTarget = target;
        _grabTime = Time.time;
        ModLog.Verbose("WhipMotion: grab " + (target != null ? target.name : "null"));
    }

    /// "item stand" / "armor stand" when this visual sits on one, else null. A found stand is kept (until the next
    /// enable);
    /// "none" is looked up again every 0.5 s, because the game may parent the visual to the stand after creating it.
    /// Logged when it changes.
    private string StandName()
    {
        bool known = _standChecked == 1 && (_stand != null || Time.time < _standNextCheck);
        if (!known)
        {
            LookUpStand();
        }

        string standName = _stand;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.StandName", LogPace.Often,
                $"WhipMotion.StandName: returns {standName} (looked up now {!known})");
        }

        return standName;
    }

    /// Looks for the stand this visual sits on and logs when the answer changed.
    private void LookUpStand()
    {
        string was = _standChecked == 1 ? _stand ?? "none" : "unknown";
        _standChecked = 1;
        _standNextCheck = Time.time + Number0p5;
        string armorStand = GetComponentInParent<ArmorStand>() != null ? "armor stand" : null;
        _stand = GetComponentInParent<ItemStand>() != null ? "item stand" : armorStand;
        if ((_stand ?? "none") != was)
        {
            ModLog.Verbose("WhipMotion: no character holds this whip - " +
                           (_stand != null ? "on an " + _stand + ": coiled" : "not on a stand (dropped): free") + " (" +
                           transform.root.name + ")");
        }
    }

    /// The idle coil. back = 0..1 blend from the lash into the coil (1 = settled, kinematic). standMode = the mode name
    /// for a stand, null in a hand.
    private void DriveCoil(FallChains chains, float back, string standMode)
    {
        bool built = _coil.Build(chains, transform);
        if (built)
        {
            chains.Override = (c, i) => _coil.Points[Mathf.Clamp(i, 0, _coil.Points.Length - 1)];
            chains.Pull = Mathf.Lerp(ModSettings.WhipLashStiffness.Value, ModSettings.WhipCoilPull.Value, back);
            chains.GravityScale = 1f - back;
            chains.Snap = back * back; // ends fully kinematic: the settled coil does not wobble or spin
            // first health check 1 s after the coil settled: the very first coiled frame still has the un-primed chain
            // (false CHECK OFF, TEST-020)
            if (back >= 1f && Mode != "coiled" && Mode != standMode)
            {
                _nextDiag = Time.time + 1f;
            }

            SetMode(standMode ?? (back < 1f ? "coiling" : "coiled"));
            CoilBookkeeping(chains, back);
        }
        else
        {
            SetMode("free (no chain)");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.DriveCoil", LogPace.Often,
                $"WhipMotion.DriveCoil: built {built} - inputs (chains={chains}, back={back}, standMode={standMode})");
        }
    }

    /// Once the coil has settled: its points are logged once and its health every 3 s.
    private void CoilBookkeeping(FallChains chains, float back)
    {
        if (back >= 1f && _coil.Points != null && !_coil.Logged)
        {
            _coil.Logged = true;
            var sb = new StringBuilder("WhipMotion: coil points (world): ");
            for (int i = 0; i < _coil.Points.Length; i += Number4)
            {
                sb.Append(i).Append('=').Append(_coil.Points[i].ToString("F2", CultureInfo.InvariantCulture)).Append(' ');
            }

            ModLog.Verbose(sb.ToString());
        }

        _coil.Logged = _coil.Logged && back >= 1f;
        if (back >= 1f && Time.time >= _nextDiag)
        {
            _nextDiag = Time.time + Number3; // coil health every 3 s while coiled
            _coil.LogHealth(chains, transform);
        }
    }

    /// Whether any layer of the animator is in (or moving into) an attack state.
    private static bool AnimatorInAttack(Animator a)
    {
        bool found = false;
        for (int l = 0; a != null && l < a.layerCount && !found; l++)
        {
            found = AttackStates.ContainsKey(a.GetCurrentAnimatorStateInfo(l).shortNameHash)
                    || (a.IsInTransition(l) && AttackStates.ContainsKey(a.GetNextAnimatorStateInfo(l).shortNameHash));
        }

        ModLog.Verbose($"WhipMotion.AnimatorInAttack: {found} ({(a != null ? a.name : "no animator")})");
        return found;
    }

    private bool IsAttacking()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.IsAttacking", LogPace.Often,
                $"WhipMotion.IsAttacking(): holder {(Holder != null ? Holder.name : "none")}");
        }

        var h = Holder as Humanoid;
        bool local = h != null && h.IsOwner() && h.InAttack();
        if (local)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipMotion.IsAttacking:local", LogPace.Often,
                    $"WhipMotion.IsAttacking: returns {local} (the local player is in an attack)");
            }

            return local;
        }

        bool found = AnimatorInAttack(AnimatorRef(Holder));
        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipMotion.IsAttacking:animator", LogPace.Often,
                $"WhipMotion.IsAttacking: returns {found} (an attack state of the animator)");
        }

        return found;
    }

    private void SetMode(string mode)
    {
        if (mode == Mode)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("WhipMotion.SetMode:same", LogPace.Often,
                    $"WhipMotion.SetMode: returns (the mode stays {mode})");
            }

            return;
        }

        Mode = mode;
        ModLog.Verbose("WhipMotion: " + (Holder != null ? Holder.name : "dropped whip") + " -> " + mode);
    }
}
