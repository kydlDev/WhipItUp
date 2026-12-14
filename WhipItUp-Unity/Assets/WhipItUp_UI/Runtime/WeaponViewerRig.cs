// WeaponViewerRig.cs - The 3D viewer's scene (IWeaponScene)

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhipItUp.Ui;

/// <summary>
///     The 3D viewer's scene (IWeaponScene): one camera that only sees its own layer, two lights that only light that
///     layer, and the weapon model, parked far outside the world. The camera is never enabled; it renders on demand
///     into a RenderTexture the viewport shows, so nothing is drawn while the view does not change. The model comes
///     from `makeModel` (preview: FBX + rank textures; game: a copy of the item visual, S5). The model's longest side
///     is laid across the view (the viewport is wider than high), then the whole weapon is fitted
///     (ViewerMath.FitDistance). Unity types only, no Valheim types (compiled into the mod and used by the Unity
///     preview).
/// </summary>
internal sealed class WeaponViewerRig : IWeaponScene
{
    private const float Number1p2 = 1.2f;
    private const float Number45 = 45f;

    private const float Number2 = 2f;
    private const float Number0p01 = 0.01f;
    private const float Number0p45 = 0.45f;
    private const float Number0p5 = 0.5f;
    private const int Number4 = 4;
    private const float QuarterTurnDegrees = 90f;
    private const float Number10 = 10f;
    private const float Number1p1 = 1.1f;
    private const float Number200 = 200f;
    private const float Number0p02 = 0.02f;
    private const int Number31 = 31;

    internal const float FieldOfView = 30f;
    private const float LogEverySeconds = 0.5f;

    /// Where the rig stands: straight BELOW the world origin, under the sea floor (D-079). It used to stand 21 km away
    /// (-15000, 300, -15000); a float32 position that far from the origin is only exact to ~1 mm (2 mm at 20 km), the
    /// grip wrap lies only 1.6 mm over the wood core, so the two surfaces z-fought and the wood showed through the
    /// black wrap (user test 2026-10-24, F-3). At |y| = 1500 m the step is 0.12 mm. The game's main camera (deferred,
    /// far clip 20000 m) can see the layer, but a 1 m weapon 1500 m under the sea floor is hidden by the terrain and
    /// smaller than a pixel.
    internal static readonly Vector3 Park = new(0f, -1500f, 0f);

    private static readonly Color Ambient = new(0.38f, 0.36f, 0.34f);
    private readonly int _layer;
    private readonly List<Light> _lights = new(); // switched on only while the viewer camera renders (F-1 / F-2, D-077)
    private readonly Action<string> _log;

    private readonly Func<WeaponInfo, bool, GameObject> _makeModel;
    private readonly GameObject _pivot;
    private readonly ViewerSettings _settings;
    private Camera _camera;
    private float _halfWidth, _halfHeight, _radius;
    private float _lastLog = -100f, _lastLightLog = -100f;
    private GameObject _model;
    private int _renders;
    private GameObject _root;
    private RenderTexture _texture;
    private WeaponInfo _weapon;

    /// `layer` 0..31: the layer only this rig uses (the game's cameras must not draw it, S5). `background` = the clear
    /// colour of the view.
    internal WeaponViewerRig(Func<WeaponInfo, bool, GameObject> makeModel, int layer, ViewerSettings settings,
        Color background, Action<string> log)
    {
        _makeModel = makeModel;
        _settings = settings ?? new ViewerSettings();
        _log = log;
        _layer = Mathf.Clamp(layer, 0, Number31);
        if (_layer != layer)
        {
            Log("WeaponViewerRig: layer " + layer + " is outside 0..31, using " + _layer);
        }

        _root = new GameObject("WhipItUp_ViewerRig");
        _root.transform.position = Park;
        _pivot = new GameObject("Pivot");
        _pivot.transform.SetParent(_root.transform, false);

        var camGo = new GameObject("Camera");
        camGo.transform.SetParent(_root.transform, false);
        _camera = camGo.AddComponent<Camera>();
        _camera.enabled = false; // rendered on demand (Render)
        _camera.cullingMask = 1 << _layer;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = background;
        _camera.fieldOfView = FieldOfView;
        _camera.nearClipPlane = Number0p02;
        _camera.farClipPlane = Number200;
        _camera.allowHDR = false;
        _camera.useOcclusionCulling = false;
        _camera.renderingPath =
            RenderingPath.Forward; // light culling masks + MSAA only work in forward (the game may run deferred)

        AddLight(camGo.transform, "KeyLight", new Vector3(25f, 30f, 0f), Number1p1); // from up-left behind the camera
        AddLight(camGo.transform, "FillLight", new Vector3(-Number10, -Number45, 0f),
            Number0p45); // softer from the right
        Log("WeaponViewerRig: made at " + V(Park) + ", layer " + _layer + ", fov " + FieldOfView + " deg, background " +
            background + ", " + _settings);
    }

    public Texture Texture => _texture;

    public bool Show(WeaponInfo weapon, bool coiled)
    {
        bool shown = false;
        if (_root == null)
        {
            Log("WeaponViewerRig: Show(" + weapon + ", " + (coiled ? "coiled" : "rest pose") +
                ") after Dispose - ignored");
        }
        else
        {
            DiscardModel();
            _weapon = weapon;
            GameObject model = weapon != null ? MakeModel(weapon, coiled) : null;
            if (weapon == null)
            {
                Log("WeaponViewerRig: no weapon to show");
            }
            else if (model == null)
            {
                Log("WeaponViewerRig: no model for " + weapon + " (model maker gave null)");
            }
            else
            {
                shown = Place(model, weapon, coiled);
            }
        }

        return shown;
    }

    public bool Resize(int widthPx, int heightPx)
    {
        if (_root == null)
        {
            Log("WeaponViewerRig: Resize after Dispose - ignored");
            return false;
        }

        int w = Mathf.Clamp(widthPx, 16, 4096), h = Mathf.Clamp(heightPx, 16, 4096);
        if (_texture != null && _texture.width == w && _texture.height == h)
        {
            return true;
        }

        if (_texture != null)
        {
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        _texture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
        {
            name = "WhipItUp_Viewer",
            antiAliasing = Number4
        };
        _texture.Create();
        _camera.targetTexture = _texture;
        Log("WeaponViewerRig: texture " + w + "x" + h + " px (asked " + widthPx + "x" + heightPx + ")");
        return true;
    }

    public bool Render(float yawDeg, float pitchDeg, float zoom, float panX, float panY, float panZ)
    {
        if (_root == null || _texture == null)
        {
            Log("WeaponViewerRig: Render skipped (" + (_root == null ? "disposed" : "no texture yet") + ")");
            return false;
        }

        float aspect = (float)_texture.width / _texture.height;
        float fit = ViewerMath.FitDistance(_halfWidth, _halfHeight, _radius, FieldOfView, aspect, _settings.Margin);
        float distance = fit / Mathf.Max(0.01f, zoom);
        // pan is in view heights at zoom 1: one of them = the height the camera sees at the weapon's centre when it
        // stands `fit` metres away
        float viewHeight = 2f * fit * Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 pan = new Vector3(panX, panY, panZ) * viewHeight;
        float x, y, z;
        ViewerMath.Orbit(yawDeg, pitchDeg, distance, out x, out y, out z);
        Vector3
            target = _pivot.transform.position +
                     pan; // the point the camera looks at (the weapon's centre when not panned)
        _camera.transform.position = target + new Vector3(x, y, z);
        _camera.transform.LookAt(target, Vector3.up);
        // the nearest weapon point is at least this far from the camera; the near plane stays just in front of it
        _camera.nearClipPlane = Mathf.Clamp(distance - pan.magnitude - _radius * Number1p2, Number0p01, Number0p5);
        RenderLit();
        _renders++;
        float now = Time.realtimeSinceStartup;
        if (now - _lastLog >= LogEverySeconds)
        {
            _lastLog = now;
            Log("WeaponViewerRig: render #" + _renders + " of " + (_weapon != null ? _weapon.ToString() : "nothing") +
                ": yaw " + F(yawDeg) + " / pitch " + F(pitchDeg)
                + " deg, zoom x" + F(zoom) + ", fit " + F(fit) + " m, distance " + F(distance) + " m, aspect " +
                F(aspect) + ", pan " + V(pan) + " m (" + V(new Vector3(panX, panY, panZ))
                + " view heights of " + F(viewHeight) + " m), near " + F(_camera.nearClipPlane) + " m, model " +
                (_model != null ? "shown" : "none"));
        }

        return true;
    }

    public void Dispose()
    {
        if (_root == null)
        {
            return;
        }

        if (_camera != null)
        {
            _camera.targetTexture = null;
        }

        if (_texture != null)
        {
            _texture.Release();
            Object.Destroy(_texture);
            _texture = null;
        }

        Object.Destroy(_root); // camera, lights and model are its children
        _root = null;
        _model = null;
        _camera = null;
        Log("WeaponViewerRig: disposed after " + _renders + " render(s)");
    }

    /// The model of the last weapon goes away (inactive now: Destroy only happens at the frame's end).
    private void DiscardModel()
    {
        if (_model != null)
        {
            _model.SetActive(false);
            Object.Destroy(_model);
            _model = null;
        }
    }

    /// Asks the model maker for the weapon's model; a maker that throws gives no model.
    private GameObject MakeModel(WeaponInfo weapon, bool coiled)
    {
        GameObject model = null;
        Log("WeaponViewerRig: making the model of " + weapon + " in the " + (coiled ? "coiled" : "rest") + " pose");
        try
        {
            model = _makeModel != null ? _makeModel(weapon, coiled) : null;
        }
        catch (Exception e)
        {
            Log("WeaponViewerRig: making the model of " + weapon + " failed: " + e.GetType().Name + ": " + e.Message);
        }

        return model;
    }

    /// Puts the model on the pivot, longest side across the view, its centre on the pivot. False without renderers.
    private bool Place(GameObject model, WeaponInfo weapon, bool coiled)
    {
        _model = model;
        _pivot.transform.localRotation = Quaternion.identity;
        _model.transform.SetParent(_pivot.transform, false);
        _model.transform.localPosition = Vector3.zero;
        _model.transform.localRotation = Quaternion.identity;
        int renderers = Prepare(_model);
        if (renderers == 0)
        {
            Log("WeaponViewerRig: " + weapon + " model has no renderers - nothing to see");
        }
        else
        {
            Bounds raw = WorldBounds(_model);
            // the longest side across the view (world X): Y-long models turn -90 deg around Z (top to the right),
            // Z-long ones 90 deg around Y
            string axis = LongestAxis(raw.size);
            _model.transform.localRotation = LayRotation(axis);
            Bounds laid = WorldBounds(_model);
            _model.transform.position -=
                laid.center - _pivot.transform.position; // the weapon's centre on the pivot (the orbit's centre)
            Bounds placed = WorldBounds(_model);
            _halfWidth = placed.extents.x;
            _halfHeight =
                Mathf.Max(placed.extents.y,
                    placed.extents.z); // y or z can face the camera after turning: keep the bigger
            _radius = placed.extents.magnitude;
            Log("WeaponViewerRig: showing " + weapon + " (" + (coiled ? "coiled" : "rest pose") + "): " + renderers +
                " renderer(s), size " + V(raw.size) + " m, longest axis " + axis
                + " laid across, centre offset " + V(placed.center - _pivot.transform.position) + " m, half width " +
                F(_halfWidth) + " / height " + F(_halfHeight)
                + " / radius " + F(_radius) + " m");
        }

        return renderers > 0;
    }

    /// The turn that puts the longest axis across the view.
    private static Quaternion LayRotation(string axis)
    {
        Quaternion lay = Quaternion.identity;
        if (axis == "Y")
        {
            lay = Quaternion.Euler(0f, 0f, -QuarterTurnDegrees);
        }
        else if (axis == "Z")
        {
            lay = Quaternion.Euler(0f, QuarterTurnDegrees, 0f);
        }
        else
        {
            // X already lies across the view
        }

        return lay;
    }

    /// "Y", "Z" or "X": the longest side of the box (Y wins a tie with Z, either wins a tie with X).
    private static string LongestAxis(Vector3 size)
    {
        string axis = "X";
        if (size.y >= size.x && size.y >= size.z)
        {
            axis = "Y";
        }
        else if (size.z >= size.x && size.z >= size.y)
        {
            axis = "Z";
        }
        else
        {
            // X is the longest axis: the model already lies along it
        }

        return axis;
    }

    private void AddLight(Transform parent, string name, Vector3 euler, float intensity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(euler);
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.color = new Color(1f, 0.96f, 0.9f);
        light.shadows = LightShadows.None;
        light.cullingMask = 1 << _layer; // lights the weapon only, never the world
        light.renderMode = LightRenderMode.ForcePixel;
        // D-077 F-1 / F-2: a light that stays on can light the WORLD (the game's main camera does not honour the mask);
        // RenderLit switches it on for one render only
        light.enabled = false;
        _lights.Add(light);
    }

    // Puts every part on the viewer layer, without shadows; physics and scripts of a game copy must not run (S5 makes
    // the copy inert too).
    private int Prepare(GameObject model)
    {
        int renderers = 0, colliders = 0;
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = _layer;
        }

        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var skinned = r as SkinnedMeshRenderer;
            if (skinned != null)
            {
                skinned.updateWhenOffscreen = true; // bounds follow the bones, the rig is never on the game's screen
            }

            renderers++;
        }

        foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = false;
            colliders++;
        }

        Log("WeaponViewerRig: prepared model '" + model.name + "': " + renderers + " renderer(s) on layer " + _layer +
            ", " + colliders + " collider(s) off");
        return renderers;
    }

    private static Bounds WorldBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0)
        {
            return new Bounds(go.transform.position, Vector3.zero);
        }

        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++)
        {
            b.Encapsulate(rs[i].bounds);
        }

        return b;
    }

    // The scene's ambient light and fog belong to the world (night = dark, mist = grey): for this one render they are
    // set to a fixed studio look and put back right after, so the weapon looks the same at any time of day.
    private void RenderLit()
    {
        AmbientMode mode = RenderSettings.ambientMode;
        Color ambient = RenderSettings.ambientLight;
        float intensity = RenderSettings.ambientIntensity;
        bool fog = RenderSettings.fog;
        try
        {
            for (int i = 0; i < _lights.Count; i++)
            {
                if (_lights[i] != null)
                {
                    _lights[i].enabled = true;
                }
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
            _camera.Render();
        }
        finally
        {
            LightsOff(mode, ambient, intensity, fog);
            RenderSettings.ambientMode = mode;
            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientIntensity = intensity;
            RenderSettings.fog = fog;
        }
    }

    /// Switches the studio lights off again and logs (every 2 s) how many are still on; the ambient light and the fog
    /// are put back by the caller.
    private void LightsOff(AmbientMode mode, Color ambient, float intensity, bool fog)
    {
        int stillOn = 0;
        for (int i = 0; i < _lights.Count; i++)
        {
            if (_lights[i] != null)
            {
                _lights[i].enabled = false;
                stillOn += _lights[i].enabled ? 1 : 0;
            }
        }

        float now = Time.realtimeSinceStartup;
        if (now - _lastLightLog >= Number2)
        {
            _lastLightLog = now;
            Log("WeaponViewerRig: lights " + _lights.Count + " switched on for this render only, " + stillOn +
                " still on after it (expect 0); ambient put back to " + mode + " / " + ambient + " x" + intensity +
                ", fog " + fog);
        }
    }

    private static string F(float v)
    {
        return v.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string V(Vector3 v)
    {
        return "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")";
    }

    private void Log(string s)
    {
        if (_log != null)
        {
            _log(s);
        }
    }
}
