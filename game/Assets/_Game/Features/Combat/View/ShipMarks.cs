using GD.Core.View;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Everything the fight writes over the ships, in the 3D scene (docs/design/07-ui-controls.md → Fighting): the label of every NPC ship the camera sees (name, tag, the alert mark; the shared <see cref="ShipLabels"/>), the bars of the focused one among them,
    /// and its four corner brackets (<see cref="WorldBrackets"/>). Each is a small world-space canvas that is put on its ship every frame, after the camera and the bodies have moved, turned the way the camera looks and scaled so that it keeps one size on the screen;
    /// it stands a little in front of the ship, on the line from the camera, so the hull never hides it and it never moves against the ship. Its own objects, so removing the feature takes them away.</summary>
    public sealed class ShipMarks
    {
        readonly Transform parent;
        readonly ShipLabels labels;
        /// <summary>The brackets are never smaller than this, in GUI units.</summary>
        const float MinUnits = 12f;
        WorldBrackets brackets;
        Camera cam;
        bool bracketed;

        ShipMarks(Transform parent) { this.parent = parent; labels = ShipLabels.Create(parent); }

        public static ShipMarks Create(Transform parent) => new ShipMarks(parent);

        public bool MarkerShown => brackets != null && brackets.Shown;
        public WorldBrackets Brackets => brackets;
        public MarkLook Look => labels.Look;
        /// <summary>The sizes of this frame's picture, for what else combat draws in the scene (the arrows toward hunters).</summary>
        public ShipLabels Labels => labels;
        public ShipLabel LabelOf(int id) => labels.Of(id);
        public int LabelsShown => labels.Shown;

        /// <summary>Sizes the GUI for a picture of this many pixels, phone or not (the editor's pictures and the tests); otherwise the screen the camera draws to decides.</summary>
        public void Use(int width, int height, bool phone) => labels.Use(width, height, phone);

        /// <summary>The screen decides again.</summary>
        public void Auto() => labels.Auto();

        /// <summary>A new frame: the size of the GUI for this camera; the marks are asked for after it, then <see cref="End"/>.</summary>
        public void Begin(Camera camera)
        {
            cam = camera; bracketed = false;
            if (!labels.Begin(camera) && brackets != null) return;
            brackets?.Destroy();   // a phone's sizes or a desktop's: made again
            brackets = new WorldBrackets(parent);
        }

        /// <summary>The label of ship <paramref name="id"/>, whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells: above it. <paramref name="hpShare"/> below 0: no bars. <paramref name="alert"/> above 0: the alert mark, that opaque.</summary>
        public void Label(int id, Vector3 at, float radius, string name, string tag, Color32 color, float hpShare, float shieldShare, float alert = 0f, Color32 alertColor = default, Color32 silk = default)
        {
            labels.Label(id, at, radius, new LabelInfo { Name = name, Tag = tag, Color = color, Bars = hpShare >= 0f, Hp = hpShare, Shield = shieldShare, Alert = alert, AlertColor = alertColor, Silk = silk });
        }

        /// <summary>The player's own ship: others' names give way to it.</summary>
        public void Own(Vector3 at, float radius) => labels.Own(at, radius);

        /// <summary>The corner brackets round the ship whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells.</summary>
        public void Marker(Vector3 at, float radius, Color32 color)
        {
            if (!cam || Vector3.Dot(at - cam.transform.position, cam.transform.forward) <= 0f) return;
            bracketed = true;
            var p = labels.Front(at, radius + ShipLabels.Push);
            var units = Mathf.Max(2f * radius / labels.Unit(at), MinUnits);
            brackets.Show(p, cam.transform.rotation, labels.Unit(p), units, color, Mathf.Min(labels.Look.Arm, units / 3f), labels.Look.Line);
        }

        /// <summary>The frame's end: labels of ships that were not asked for are gone, and the brackets with them when nothing is focused.</summary>
        public void End()
        {
            labels.End();
            if (!bracketed) brackets.Hide();
        }
    }
}
