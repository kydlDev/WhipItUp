// WeaponViewportView.cs - The Viewer tab

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhipItUp.Ui;

/// <summary>
///     The Viewer tab: the two drop-downs, then a fixed-size viewport with the selected weapon in 3D (IWeaponScene
///     renders it into a texture). Left-drag turns it, right-drag moves it inside the view (D-056), the mouse wheel and
///     [+] / [-] zoom, [Reset] returns to the default view; a new weapon also starts at the default view. The viewport
///     keeps its size: zoomed in, the weapon simply runs past the edges (the texture is the viewport, nothing outside
///     it is drawn). Without a scene (null) the frame only shows the weapon's name and a note.
/// </summary>
[SuppressMessage("Major Code Smell", "S4055:String literals should not be duplicated or localized",
    Justification = "Log lines are developer text; player-facing text goes through KydlCore Loc (gate G22 checks it)")]
internal static class WeaponViewportView
{
    private const int Number42 = 4;
    private const int Number102 = 10;

    internal static VisualElement Build(Func<string, string> text, WeaponSelection selection,
        Func<IWeaponScene> makeScene = null, ViewerSettings settings = null, bool withPicker = true)
    {
        settings = settings ?? new ViewerSettings();
        settings.Clamp(UiLog.Verbose);
        var tab = new VisualElement { name = "whipitup-viewer-tab" };
        tab.style.flexShrink = 0;
        if (withPicker)
        {
            tab.Add(WeaponPicker.Build(text, selection));
        }

        var frame = new VisualElement { name = "whipitup-viewport" };
        frame.style.flexShrink = 0;
        frame.style.height = settings.FrameHeight;
        frame.style.marginTop = Number102;
        frame.style.backgroundColor = UiKit.Track;
        UiKit.Borders(frame, 1, UiKit.Border);
        UiKit.Radius(frame, Number42);
        frame.style.overflow = Overflow.Hidden; // what is zoomed past the frame is never shown
        tab.Add(frame);

        IWeaponScene scene = null;
        try
        {
            scene = makeScene != null ? makeScene() : null;
        }
        catch (Exception e)
        {
            UiLog.Error("WeaponViewportView: making the 3D scene failed: " + e.GetType().Name + ": " + e.Message);
        }

        if (scene == null)
        {
            BuildPlaceholder(text, selection, frame);
            return tab;
        }

        _ = new Viewport(text, selection, scene, settings, frame);
        return tab;
    }

    // No 3D scene: the weapon's name in the middle of the frame and a note why there is no model.
    private static void BuildPlaceholder(Func<string, string> text, WeaponSelection selection, VisualElement frame)
    {
        frame.style.justifyContent = Justify.Center;
        frame.style.alignItems = Align.Center;
        Label name = UiKit.TextLabel("", TextRole.SectionMuted);
        frame.Add(name);
        frame.Add(UiKit.TextLabel(text("whipitup_viewer_unavailable"), TextRole.Note));
        Action show = () =>
        {
            WeaponInfo w = selection.Current;
            name.text = w != null ? w.Name : "";
            UiLog.Verbose("WeaponViewportView: no 3D scene, showing the name of " +
                          (w != null ? w.ToString() : "no weapon"));
        };
        selection.Changed += (_, _) => show();
        show();
    }

    /// The live viewport: owns the scene (disposed when the window goes away), the orbit and the input.
    private sealed class Viewport
    {
        private const float Number0p25 = 0.25f;
        private const int Number16 = 16;
        private const int Number4 = 4;
        private const int Number6 = 6;
        private const int Number8 = 8;
        private const int Number10 = 10;

        private readonly VisualElement _frame;
        private readonly Image _image;
        private readonly Label _name;
        private readonly ViewerOrbit _orbit;

        private readonly ViewerPose
            _pose = new(UiLog.Verbose); // coiled by default, only the whip has the switch (D-057)

        private readonly Button _poseButton;
        private readonly IWeaponScene _scene;
        private readonly WeaponSelection _selection;
        private readonly Func<string, string> _text;
        private int _dragButton = -1;
        private bool _dragging;
        private Vector2 _last;
        private bool _panning; // the drag in progress: right button = pan, left button = rotate
        private int _pointer = -1;

        internal Viewport(Func<string, string> text, WeaponSelection selection, IWeaponScene scene,
            ViewerSettings settings, VisualElement frame)
        {
            _selection = selection;
            _text = text;
            _scene = scene;
            _frame = frame;
            _orbit = new ViewerOrbit(settings, UiLog.Verbose);

            _image = new Image { name = "whipitup-viewport-image", scaleMode = ScaleMode.StretchToFill };
            _image.style.position = Position.Absolute;
            _image.style.left = 0;
            _image.style.top = 0;
            _image.style.right = 0;
            _image.style.bottom = 0;
            frame.Add(_image);

            _name = UiKit.TextLabel("", TextRole.Section);
            _name.style.position = Position.Absolute;
            _name.style.left = Number10;
            _name.style.top = Number6;
            _name.pickingMode = PickingMode.Ignore;
            frame.Add(_name);

            Label hint = UiKit.TextLabel(text("whipitup_viewer_hint"), TextRole.SmallNote);
            hint.style.position = Position.Absolute;
            hint.style.left = Number10;
            hint.style.bottom = Number8;
            hint.pickingMode = PickingMode.Ignore;
            frame.Add(hint);

            var buttons = new VisualElement { name = "whipitup-viewport-buttons" };
            buttons.style.position = Position.Absolute;
            buttons.style.right = Number6;
            buttons.style.bottom = Number4;
            buttons.style.flexDirection = FlexDirection.Row;
            _poseButton = UiControls.Button(text(_pose.ButtonKey), TogglePose);
            buttons.Add(_poseButton);
            buttons.Add(UiControls.Button("+", () => Changed(_orbit.StepZoom(1f), "zoom in button")));
            buttons.Add(UiControls.Button("-", () => Changed(_orbit.StepZoom(-1f), "zoom out button")));
            buttons.Add(UiControls.Button(text("whipitup_viewer_reset"),
                () => Changed(_orbit.Reset(), "reset button")));
            frame.Add(buttons);

            _image.RegisterCallback<PointerDownEvent>(OnDown);
            _image.RegisterCallback<PointerMoveEvent>(OnMove);
            _image.RegisterCallback<PointerUpEvent>(OnUp);
            _image.RegisterCallback<PointerCaptureOutEvent>(e => EndDrag("capture lost"));
            frame.RegisterCallback<WheelEvent>(OnWheel);
            frame.RegisterCallback<GeometryChangedEvent>(e => OnResized(frame));
            frame.RegisterCallback<DetachFromPanelEvent>(e => Teardown());

            _selection.Changed += ShowSelected;
            ShowSelected(this, EventArgs.Empty);
            UiLog.Verbose("WeaponViewportView: 3D viewport built (" + settings + ")");
        }

        private void ShowSelected(object sender, EventArgs e)
        {
            WeaponInfo w = _selection.Current;
            _name.text = w != null ? w.Name : "";
            string family = w != null ? w.Family : null;
            bool coiled = _pose.ShowsCoiled(family);
            bool shown = _scene.Show(w, coiled);
            _orbit.Reset();
            bool hasSwitch = ViewerPose.HasSwitch(family);
            _poseButton.style.display = hasSwitch ? DisplayStyle.Flex : DisplayStyle.None;
            string switchText = hasSwitch ? "shown, set to " + _pose : "hidden: " + family + " has none";
            string modelText = shown ? "shown" : "NOT shown (see the WeaponViewerRig lines above)";
            UiLog.Verbose("WeaponViewportView: selected " + (w != null ? w.ToString() : "no weapon") + ", pose " +
                          (coiled ? "coiled" : "rest") + " (switch " + switchText + "), model " + modelText);
            Draw("weapon changed");
        }

        // The Straight / Coiled button: only the model is made again - the view (rotation, zoom, pan) stays as it is
        // (D-057).
        private void TogglePose()
        {
            WeaponInfo w = _selection.Current;
            string family = w != null ? w.Family : null;
            if (!ViewerPose.HasSwitch(family))
            {
                UiLog.Verbose("WeaponViewportView: pose button pressed on " + (w != null ? w.ToString() : "no weapon") +
                              ", which has no switch - ignored");
                return;
            }

            bool flipped = _pose.Toggle();
            _poseButton.text = _text(_pose.ButtonKey);
            bool shown = _scene.Show(w, _pose.ShowsCoiled(family));
            UiLog.Verbose("WeaponViewportView: pose switch of " + w + " -> " + _pose + " (flipped " + flipped +
                          "), model " + (shown ? "shown" : "NOT shown (see the WeaponViewerRig lines above)")
                          + ", view kept: yaw " + _orbit.Yaw.ToString("0.#", CultureInfo.InvariantCulture) +
                          ", pitch " + _orbit.Pitch.ToString("0.#", CultureInfo.InvariantCulture) + ", zoom " +
                          _orbit.Zoom.ToString("0.##", CultureInfo.InvariantCulture));
            Draw("pose changed");
        }

        private void OnDown(PointerDownEvent e)
        {
            if (e.button != 0 && e.button != 1)
            {
                return; // left = rotate, right = pan, other buttons are not ours
            }

            if (_dragging)
            {
                UiLog.Verbose("WeaponViewportView: button " + e.button + " pressed during a " +
                              (_panning ? "pan" : "rotate") + " drag (button " + _dragButton + ") - ignored");
                return;
            }

            _dragging = true;
            _panning = e.button == 1;
            _dragButton = e.button;
            _pointer = e.pointerId;
            _last = new Vector2(e.position.x, e.position.y);
            _image.CapturePointer(e.pointerId);
            e.StopPropagation();
            UiLog.Verbose("WeaponViewportView: " + (_panning ? "pan" : "rotate") + " drag started at " + P(_last) +
                          " (button " + e.button + ", pointer " + e.pointerId + ", frame " +
                          FrameHeightPx().ToString("0", CultureInfo.InvariantCulture) + " UI px high)");
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (!_dragging || e.pointerId != _pointer)
            {
                return;
            }

            var now = new Vector2(e.position.x, e.position.y);
            Vector2 d = now - _last;
            _last = now;
            if (d.sqrMagnitude <= 0f)
            {
                return;
            }

            bool changed = _panning ? _orbit.Pan(d.x, d.y, FrameHeightPx()) : _orbit.Drag(d.x, d.y);
            if (changed)
            {
                Draw(null);
            }

            e.StopPropagation();
        }

        private void OnUp(PointerUpEvent e)
        {
            if (e.button != _dragButton || e.pointerId != _pointer)
            {
                return;
            }

            if (_image.HasPointerCapture(e.pointerId))
            {
                _image.ReleasePointer(e.pointerId);
            }

            EndDrag("button " + e.button + " released");
            e.StopPropagation();
        }

        private void EndDrag(string why)
        {
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            _pointer = -1;
            UiLog.Verbose("WeaponViewportView: " + (_panning ? "pan" : "rotate") + " drag ended (" + why + "), view " +
                          _orbit);
            _panning = false;
            _dragButton = -1;
        }

        // The frame's height in UI pixels: what a dragged pixel is measured against, so the weapon follows the mouse.
        private float FrameHeightPx()
        {
            return _frame.contentRect.height;
        }

        private void OnWheel(WheelEvent e)
        {
            Changed(_orbit.Wheel(e.delta.y), "wheel " + e.delta.y.ToString("0.##", CultureInfo.InvariantCulture));
            e.StopPropagation(); // the window's scroll view must not scroll while zooming
        }

        private void OnResized(VisualElement frame)
        {
            Rect r = frame.contentRect;
            float scale = PixelsPerPoint();
            int w = Mathf.RoundToInt(r.width * scale), h = Mathf.RoundToInt(r.height * scale);
            if (w < Number16 || h < Number16)
            {
                UiLog.Verbose("WeaponViewportView: frame " + r.width + "x" + r.height +
                              " UI px is too small (hidden tab?), no texture");
                return;
            }

            UiLog.Verbose("WeaponViewportView: frame " + r.width.ToString("0", CultureInfo.InvariantCulture) + "x" +
                          r.height.ToString("0", CultureInfo.InvariantCulture)
                          + " UI px x " + scale.ToString("0.###", CultureInfo.InvariantCulture) + " = " + w + "x" + h +
                          " screen px");
            if (_scene.Resize(w, h))
            {
                _image.image = _scene.Texture;
            }

            Draw("resized");
        }

        // UI points -> screen pixels of the shared panel (scaled from 1080 p by height, KydlCore.Ui UiKit).
        private static float PixelsPerPoint()
        {
            PanelSettings s = UiKit.Settings;
            if (s == null || s.scaleMode != PanelScaleMode.ScaleWithScreenSize || s.referenceResolution.y <= 0)
            {
                return 1f;
            }

            float height = s.targetTexture != null ? s.targetTexture.height : Screen.height;
            return Mathf.Clamp(height / s.referenceResolution.y, Number0p25, Number8);
        }

        private void Changed(bool changed, string why)
        {
            if (changed)
            {
                Draw(why);
            }
            else
            {
                UiLog.Verbose("WeaponViewportView: " + why + " - view unchanged (" + _orbit + ")");
            }
        }

        // `why` null = a drag step (the scene logs those throttled).
        private void Draw(string why)
        {
            bool done = _scene.Render(_orbit.Yaw, _orbit.Pitch, _orbit.Zoom, _orbit.PanX, _orbit.PanY, _orbit.PanZ);
            _image.MarkDirtyRepaint();
            if (why != null)
            {
                UiLog.Verbose("WeaponViewportView: drawn after " + why + " (" + _orbit + ")" +
                              (done ? "" : " - scene did not render"));
            }
        }

        private void Teardown()
        {
            _selection.Changed -= ShowSelected;
            _image.image = null;
            _scene.Dispose();
            UiLog.Verbose("WeaponViewportView: window closed, 3D scene disposed");
        }

        private static string P(Vector2 v)
        {
            return "(" + v.x.ToString("0", CultureInfo.InvariantCulture) + ", " +
                   v.y.ToString("0", CultureInfo.InvariantCulture) + ")";
        }
    }
}
