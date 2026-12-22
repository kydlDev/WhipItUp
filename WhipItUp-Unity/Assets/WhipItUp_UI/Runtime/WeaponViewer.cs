// WeaponViewer.cs - The Viewer tab: the chosen weapon in the shared 3D view of KydlCore, the whip straight or coiled
// ...

using System;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhipItUp.Ui;

/// <summary>
///     The Viewer tab: the chosen weapon in the shared 3D view of KydlCore (KyViewer: turn, move, zoom, reset). This
///     mod only says which weapon is shown and adds the Straight / Coiled button of the whip (D-057); a new weapon
///     starts at the default view, a new pose keeps the view the player chose.
/// </summary>
internal sealed class WeaponViewer
{
    private readonly ViewerPose _pose = new(UiLog.Verbose); // coiled by default, only the whip has the switch
    private readonly Button _poseButton;
    private readonly WeaponSelection _selection;
    private readonly Func<string, string> _text;
    private readonly KyViewer _viewer;

    private WeaponViewer(Func<string, string> text, WeaponSelection selection,
        Func<WeaponInfo, bool, GameObject> makeModel, KyViewerSettings settings)
    {
        _text = text;
        _selection = selection;
        Func<string, GameObject> make = null;
        if (makeModel != null)
        {
            make = _ => makeModel(_selection.Current, _pose.ShowsCoiled(Family()));
        }

        _viewer = new KyViewer(make, new KyViewerOptions
        {
            Hint = text("whipitup_viewer_hint"),
            ResetText = text("whipitup_viewer_reset"),
            Unavailable = text("whipitup_viewer_unavailable"),
            Settings = settings
        });
        _poseButton = _viewer.AddButton(text(_pose.ButtonKey), TogglePose);
        _selection.Changed += Selected;
        _viewer.Root.RegisterCallback<DetachFromPanelEvent>(_ => _selection.Changed -= Selected);
        Show(false);
    }

    /// Expected outcome: the element of the tab. `makeModel` makes the model of a weapon, coiled or not (null = the tab
    /// only shows the weapon's name and a note).
    internal static VisualElement Build(Func<string, string> text, WeaponSelection selection,
        Func<WeaponInfo, bool, GameObject> makeModel, KyViewerSettings settings)
    {
        UiLog.Verbose("WeaponViewer.Build: 3D view " + (makeModel != null));
        return new WeaponViewer(text, selection, makeModel, settings)._viewer.Root;
    }

    private void Selected(object sender, EventArgs e)
    {
        UiLog.Verbose("WeaponViewer.Selected: another weapon was chosen");
        Show(false);
    }

    /// The Straight / Coiled button: only the model is made again, the view stays as it is (D-057).
    private void TogglePose()
    {
        bool flipped = ViewerPose.HasSwitch(Family()) && _pose.Toggle();
        UiLog.Verbose("WeaponViewer.TogglePose: " + Family() + " flipped " + flipped + ", now " + _pose);
        if (flipped)
        {
            _poseButton.text = _text(_pose.ButtonKey);
            Show(true);
        }
    }

    private void Show(bool keepView)
    {
        WeaponInfo weapon = _selection.Current;
        bool hasSwitch = ViewerPose.HasSwitch(Family());
        if (_poseButton != null)
        {
            _poseButton.style.display = hasSwitch ? DisplayStyle.Flex : DisplayStyle.None;
        }

        string pose = _pose.ShowsCoiled(Family()) ? "coiled" : "rest pose";
        bool shown = _viewer.Show(weapon != null ? weapon + ", " + pose : null, weapon != null ? weapon.Name : "",
            keepView);
        UiLog.Verbose("WeaponViewer.Show: " + weapon + ", " + pose + ", switch " + hasSwitch + ", model " +
                      "shown " + shown);
    }

    private string Family()
    {
        string family = _selection.Current != null ? _selection.Current.Family : null;
        UiLog.Verbose("WeaponViewer.Family: returns " + family);
        return family;
    }
}
