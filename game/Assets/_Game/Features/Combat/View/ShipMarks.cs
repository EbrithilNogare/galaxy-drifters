using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Everything the fight writes over the ships, in the 3D scene (docs/design/07-ui-controls.md → Fighting): the name and tag of every NPC ship the camera sees (<see cref="ShipLabel"/>), the bars of the focused one among them,
    /// and its four corner brackets (<see cref="ShipBrackets"/>). Each is a small world-space canvas that is put on its ship every frame, after the camera and the bodies have moved, turned the way the camera looks and scaled so that it keeps one size on the screen
    /// (the GUI's unit: a desktop or a phone, <see cref="UiScale"/>); it stands a little in front of the ship, on the line from the camera, so the hull never hides it and it never moves against the ship. Its own objects, so removing the feature takes them away.</summary>
    public sealed class ShipMarks
    {
        const float Push = 2f;   // cells toward the camera, besides the ship's own radius: clear of its hull and of the ships behind it
        readonly Transform parent;
        readonly Dictionary<int, ShipLabel> labels = new Dictionary<int, ShipLabel>();
        readonly List<int> gone = new List<int>();
        ShipBrackets brackets;
        MarkLook look;
        Camera cam;
        int frame, forceW, forceH;
        bool forceBig, forced, big, builtBig, built, bracketed;
        float perUnit;   // cells of the screen's height per GUI unit, over the depth: the size of a GUI unit at a distance is this times the distance (perspective)

        ShipMarks(Transform parent) { this.parent = parent; }

        public static ShipMarks Create(Transform parent) => new ShipMarks(parent);

        public bool MarkerShown => brackets != null && brackets.Shown;
        public ShipBrackets Brackets => brackets;
        public MarkLook Look => look;
        public ShipLabel LabelOf(int id) => labels.TryGetValue(id, out var l) ? l : null;
        public int LabelsShown { get { var n = 0; foreach (var l in labels.Values) if (l.Active) n++; return n; } }

        /// <summary>Sizes the GUI for a picture of this many pixels, phone or not (the editor's pictures and the tests); otherwise the screen the camera draws to decides.</summary>
        public void Use(int width, int height, bool phone) { forced = true; forceW = width; forceH = height; forceBig = phone; }

        /// <summary>The screen decides again.</summary>
        public void Auto() => forced = false;

        /// <summary>A new frame: the size of the GUI for this camera; the marks are asked for after it, then <see cref="End"/>.</summary>
        public void Begin(Camera camera)
        {
            cam = camera; frame++; bracketed = false;
            int w = forced ? forceW : camera.pixelWidth, h = forced ? forceH : camera.pixelHeight;
            big = forced ? forceBig : Pixel.IsBig(w, h, Screen.dpi, Application.isMobilePlatform);
            var scale = UiScale.Scale(Pixel.Scale(w, h), UiScale.Factor(big));
            var heightUnits = Mathf.Max(1f, h / scale);
            perUnit = camera.orthographic ? 2f * camera.orthographicSize / heightUnits : 2f * Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad) / heightUnits;
            if (built && big == builtBig) return;
            Clear();   // a phone's sizes or a desktop's: made again
            built = true; builtBig = big; look = new MarkLook(big);
            brackets = new ShipBrackets(parent, look);
        }

        /// <summary>World cells in one GUI unit where <paramref name="at"/> stands.</summary>
        float Unit(Vector3 at) => cam.orthographic ? perUnit : perUnit * Mathf.Max(.01f, Vector3.Dot(at - cam.transform.position, cam.transform.forward));

        /// <summary>The point <paramref name="at"/> moved toward the camera along the line between them, so it stays on the same pixel.</summary>
        Vector3 Front(Vector3 at, float by)
        {
            var toCam = cam.transform.position - at;
            var d = toCam.magnitude;
            return d < 1e-3f ? at : at + toCam * (Mathf.Min(by, d * .5f) / d);
        }

        /// <summary>The label of ship <paramref name="id"/>, whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells: above it. <paramref name="hpShare"/> below 0: no bars.</summary>
        public void Label(int id, Vector3 at, float radius, string name, string tag, Color32 color, float hpShare, float shieldShare)
        {
            labels.TryGetValue(id, out var label);
            if (label != null) label.Stamp = frame;
            var up = cam.transform.up;
            var foot = at + up * (radius + look.Pad * Unit(at));
            var vp = cam.WorldToViewportPoint(foot);
            var on = vp.z > 0f && vp.x > -.15f && vp.x < 1.15f && vp.y > -.2f && vp.y < 1.25f;
            if (!on) { label?.Show(false); return; }
            if (label == null) { label = labels[id] = new ShipLabel(parent, id, look); label.Stamp = frame; }
            label.Show(true);
            label.Set(name, tag, color, hpShare, shieldShare);
            var p = Front(foot, radius + Push);
            label.Place(p, cam.transform.rotation, Unit(p));
        }

        /// <summary>The corner brackets round the ship whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells.</summary>
        public void Marker(Vector3 at, float radius, Color32 color)
        {
            if (!cam || Vector3.Dot(at - cam.transform.position, cam.transform.forward) <= 0f) return;
            bracketed = true;
            var p = Front(at, radius + Push);
            brackets.Show(p, cam.transform.rotation, Unit(p), 2f * radius / Unit(at), color);
        }

        /// <summary>The frame's end: labels of ships that were not asked for are gone, and the brackets with them when nothing is focused.</summary>
        public void End()
        {
            foreach (var pair in labels) if (pair.Value.Stamp != frame) gone.Add(pair.Key);
            foreach (var id in gone) { labels[id].Destroy(); labels.Remove(id); }
            gone.Clear();
            if (!bracketed) brackets.Hide();
        }

        void Clear()
        {
            foreach (var l in labels.Values) l.Destroy();
            labels.Clear();
            brackets?.Destroy();
        }
    }
}
