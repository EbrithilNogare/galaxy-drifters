using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The labels over the ships a feature writes on, in the 3D scene (docs/design/07-ui-controls.md → Fighting): one <see cref="ShipLabel"/> for every ship the camera sees, put on its ship every frame after the camera and the bodies have moved,
    /// turned the way the camera looks and scaled so that it keeps one size on the screen (the GUI's unit: a desktop or a phone, <see cref="UiScale"/>). It stands a little in front of the ship, on the line from the camera, so the hull never hides it
    /// and it never moves against the ship, and never snapped to whole pixels. Each feature that labels ships (Combat the ones that fight, Sol the friendly pilots) owns one of these, so removing the feature takes its labels away.
    /// A frame is <see cref="Begin"/>, one <see cref="Label"/> for each ship, <see cref="End"/>.</summary>
    public sealed partial class ShipLabels
    {
        /// <summary>Cells toward the camera, besides the ship's own radius, that a label or a bracket stands in front of its ship: clear of its hull and of the ships behind it.</summary>
        public const float Push = 2f;
        readonly Transform parent;
        readonly Dictionary<int, ShipLabel> labels = new Dictionary<int, ShipLabel>();
        readonly List<int> gone = new List<int>();
        readonly Dictionary<int, Reach> reaches = new Dictionary<int, Reach>();

        sealed class Reach { public Transform Model; public float Radius; public int Stamp; }
        MarkLook look, quiet;
        Camera cam;
        int frame, forceW, forceH;
        bool forceBig, forced, big, builtBig, built;
        float perUnit;   // cells of the screen's height per GUI unit, over the depth: the size of a GUI unit at a distance is this times the distance (perspective)

        static bool pictured, pictureBig;
        static int pictureW, pictureH;

        ShipLabels(Transform parent) { this.parent = parent; }

        /// <summary>For the editor's pictures: every label set sizes the GUI for a picture of this many pixels, phone or not, whichever feature owns it (<see cref="Use"/> of one set wins over it).</summary>
        public static void Picture(int width, int height, bool phone) { pictured = true; pictureW = width; pictureH = height; pictureBig = phone; }

        /// <summary>The screen decides again.</summary>
        public static void NoPicture() { pictured = false; panels.Clear(); }

        public static ShipLabels Create(Transform parent) => new ShipLabels(parent);

        /// <summary>The sizes of a ship's label and of its brackets (the friendly pilots' quiet look is <see cref="Quiet"/>).</summary>
        public MarkLook Look => look;
        public MarkLook Quiet => quiet;
        public Camera Camera => cam;
        public ShipLabel Of(int id) => labels.TryGetValue(id, out var l) ? l : null;
        public int Shown { get { var n = 0; foreach (var l in labels.Values) if (l.Active) n++; return n; } }

        /// <summary>Sizes the GUI for a picture of this many pixels, phone or not (the editor's pictures and the tests); otherwise the screen the camera draws to decides.</summary>
        public void Use(int width, int height, bool phone) { forced = true; forceW = width; forceH = height; forceBig = phone; }

        /// <summary>The screen decides again.</summary>
        public void Auto() => forced = false;

        /// <summary>A new frame: the size of the GUI for this camera. True when the sizes changed (a phone's or a desktop's): the labels are made again, and whatever else is drawn in these sizes is made again by the caller.</summary>
        public bool Begin(Camera camera)
        {
            cam = camera; frame++;
            int w = forced ? forceW : pictured ? pictureW : camera.pixelWidth, h = forced ? forceH : pictured ? pictureH : camera.pixelHeight;
            big = forced ? forceBig : pictured ? pictureBig : Pixel.IsBig(w, h, Screen.dpi, Application.isMobilePlatform);
            var scale = UiScale.Of(w, h, big);
            var heightUnits = Mathf.Max(1f, h / scale);
            perUnit = camera.orthographic ? 2f * camera.orthographicSize / heightUnits : 2f * Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad) / heightUnits;
            if (built && big == builtBig) return false;
            Clear();
            built = true; builtBig = big; look = new MarkLook(big); quiet = new MarkLook(big, true);
            return true;
        }

        /// <summary>Whether the middle of a ship that stands there is in the picture.</summary>
        public bool Shows(Vector3 at)
        {
            var vp = cam.WorldToViewportPoint(at);
            return vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
        }

        /// <summary>World cells in one GUI unit where <paramref name="at"/> stands.</summary>
        public float Unit(Vector3 at) => cam.orthographic ? perUnit : perUnit * Mathf.Max(.01f, Vector3.Dot(at - cam.transform.position, cam.transform.forward));

        /// <summary>The point <paramref name="at"/> moved toward the camera along the line between them, so it stays on the same pixel.</summary>
        public Vector3 Front(Vector3 at, float by)
        {
            var toCam = cam.transform.position - at;
            var d = toCam.magnitude;
            return d < 1e-3f ? at : at + toCam * (Mathf.Min(by, d * .5f) / d);
        }

        /// <summary>Where the foot of a label stands over a ship whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells: up the screen from its edge (before it is pushed toward the camera).</summary>
        public Vector3 Foot(Vector3 at, float radius, bool quietLook = false, bool below = false) => at + cam.transform.up * ((radius + (quietLook ? quiet : look).Pad * Unit(at)) * (below ? -1f : 1f));

        /// <summary>How near the screen's edges (shares of it) the foot of the focused ship's label may come: its name and bars stand above it.</summary>
        const float EdgeX = .12f, EdgeLow = .05f, EdgeHigh = .82f;

        /// <summary>The label of ship <paramref name="id"/>, whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells: above it. A ship off the screen has none, but the focused one's stays at the edge.</summary>
        public void Label(int id, Vector3 at, float radius, in LabelInfo info)
        {
            labels.TryGetValue(id, out var label);
            if (label != null) label.Stamp = frame;
            var foot = Foot(at, radius, info.Quiet, info.Below);
            var vp = cam.WorldToViewportPoint(foot);
            if (info.Bars && !info.Below && vp.z > 0f && vp.x > -1f && vp.x < 2f && vp.y > -1f && vp.y < 2f)   // the ship you fight: a little off the screen its name and bars wait at the edge
            {
                var held = new Vector3(Mathf.Clamp(vp.x, EdgeX, 1f - EdgeX), Mathf.Clamp(vp.y, EdgeLow, EdgeHigh), vp.z);
                if (held != vp) { vp = held; foot = cam.ViewportToWorldPoint(held); }
            }
            var floor = vp.z > 0f && vp.y > 0f ? FloorAt(vp.x, EdgeX / 2f) : 0f;
            if (floor > vp.y) { vp.y = floor + Under / 2f; foot = cam.ViewportToWorldPoint(vp); }
            var on = vp.z > 0f && vp.x > -.15f && vp.x < 1.15f && vp.y > -.2f && vp.y < 1.25f;
            if (!on) { label?.Show(false); return; }
            if (label == null) { label = labels[id] = new ShipLabel(parent, id, info.Quiet ? quiet : look); label.Stamp = frame; }
            label.Show(true);
            label.Set(info);
            Stand(label, foot, at, radius, info);
            label.Note(cam, at, radius);
        }

        /// <summary>Whether the label has room under its ship; then <paramref name="foot"/> is that place. The one of the ship you fight may go lower, past every panel in its way.</summary>
        bool RoomUnder(ShipLabel label, ref Vector3 foot, Vector3 at, float radius, in LabelInfo info)
        {
            var low = Foot(at, radius, info.Quiet, true);
            var slack = label.Under ? -Back / 2f : 0f;   // one that hangs already stays through a graze: no flicker
            if (!info.Bars)
            {
                if (Behind(Seen(label, low, radius, true), slack, out _)) return false;
                foot = low;
                return true;
            }
            var vp = cam.WorldToViewportPoint(low);
            vp = new Vector3(Mathf.Clamp(vp.x, EdgeX, 1f - EdgeX), Mathf.Min(vp.y, 1f), vp.z);   // its ship may have left the screen
            for (var step = 0; step <= panels.Count; step++)
            {
                low = cam.ViewportToWorldPoint(vp);
                if (!Behind(Seen(label, low, radius, true), 0f, out var panel)) { foot = low; return true; }
                vp.y = (panel.yMin - Under + 1f) / 2f;
            }
            return false;
        }

        /// <summary>How far a ship reaches from its middle, in cells, at any heading: the farthest corner of the boxes of its drawn parts (height too), at least 2. A label's foot stands this far up the screen from the ship, so it clears the hull whichever way it turns.
        /// The one place that says it: Combat's labels and brackets use it too (clicks go by <see cref="TapShape"/>).</summary>
        public static float RadiusOf(Transform model)
        {
            var origin = model.position;
            var far = 0f;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh || !filter.TryGetComponent<Renderer>(out var r) || !r.enabled) continue;
                var box = filter.sharedMesh.bounds;
                var to = filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    far = Mathf.Max(far, (to.MultiplyPoint3x4(corner) - origin).sqrMagnitude);
                }
            }
            return Mathf.Max(2f, Mathf.Sqrt(far));
        }

        /// <summary>The label of ship <paramref name="id"/> whose drawn body is <paramref name="model"/>: its radius is <see cref="RadiusOf"/>, made once for a body and forgotten with the ship.</summary>
        public void Label(int id, Transform model, in LabelInfo info)
        {
            if (!reaches.TryGetValue(id, out var reach) || reach.Model != model) reaches[id] = reach = new Reach { Model = model, Radius = RadiusOf(model) };
            reach.Stamp = frame;
            Label(id, model.position, reach.Radius, info);
        }

        /// <summary>Where the player's own ship is this frame and how far it reaches (0: it is gone): the names of others turn faint on it.</summary>
        public void Own(Vector3 at, float radius) { if (cam) ShipLabel.Own(cam, at, radius); }

        /// <summary>The frame's end: labels of ships that were not asked for are gone, and the others give way where ships fly close (<see cref="ShipLabel.GiveWay"/>).</summary>
        public void End()
        {
            foreach (var pair in reaches) if (pair.Value.Stamp != frame) gone.Add(pair.Key);
            foreach (var id in gone) reaches.Remove(id);
            gone.Clear();
            foreach (var pair in labels) if (pair.Value.Stamp != frame) gone.Add(pair.Key);
            foreach (var id in gone) { labels[id].Destroy(); labels.Remove(id); }
            gone.Clear();
            foreach (var l in labels.Values) if (l.Active) l.GiveWay();
        }

        void Clear()
        {
            foreach (var l in labels.Values) l.Destroy();
            labels.Clear();
            ShipLabel.NoOwn();
        }
    }
}
