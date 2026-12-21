using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Mining.Sim;
using UnityEngine;

namespace GD.Features.Mining.View
{
    /// <summary>The marks of Mining in the 3D scene (docs/design/07-ui-controls.md → Mining): four orange L-shaped corners round a rock the ship is flying to, and "HOLD FULL" under the ship. Each is a world-space canvas
    /// (<see cref="WorldBrackets"/>, a <see cref="ShipLabel"/>) put on its thing every frame after the camera and the bodies have moved, in front of it on the line from the camera and scaled to one size on the screen,
    /// so the engine moves it with the camera and it never snaps to pixels or flickers against the rock. The corners close in with a short snap when the rock becomes the target, stay while it is, and are gone when it is
    /// picked up (<see cref="MiningView"/> asks for exactly the rocks that are in the ship's queue); a rock waiting in the queue gets dimmer corners. Colours, sizes and timings: data/mining.json.
    /// A frame is <see cref="Begin"/>, <see cref="Show"/> for each rock, <see cref="Tag"/>, <see cref="End"/>.</summary>
    public sealed class Brackets
    {
        const int TagId = -1;

        sealed class Mark
        {
            public WorldBrackets Corners;
            public int Id = -1;
            public float Since;
            public bool Used;
        }

        readonly Transform parent;
        readonly MiningTuning tuning;
        readonly ShipLabels labels;
        readonly Color bright;
        readonly List<Mark> marks = new List<Mark>();
        int shown;

        Brackets(Transform parent, MiningTuning tuning)
        {
            this.parent = parent; this.tuning = tuning;
            labels = ShipLabels.Create(parent);
            ColorUtility.TryParseHtmlString(tuning.Bracket, out bright);
        }

        public static Brackets Create(Transform parent, MiningTuning tuning) => new Brackets(parent, tuning);

        /// <summary>How many rocks have corners now.</summary>
        public int Shown => shown;

        /// <summary>The "HOLD FULL" label under the ship, or null when it is not shown.</summary>
        public ShipLabel TagLabel => labels.Of(TagId);

        /// <summary>The corners now drawn for rock <paramref name="id"/>, or null.</summary>
        public WorldBrackets Of(int id)
        {
            foreach (var m in marks) if (m.Used && m.Id == id) return m.Corners;
            return null;
        }

        /// <summary>Sizes the GUI for a picture of this many pixels, phone or not (the tests and the editor's pictures); otherwise the screen the camera draws to decides.</summary>
        public void Use(int width, int height, bool phone) => labels.Use(width, height, phone);

        /// <summary>A new frame for this camera: the marks asked for are kept, the others go when <see cref="End"/> comes.</summary>
        public void Begin(Camera camera) { labels.Begin(camera); foreach (var m in marks) m.Used = false; shown = 0; }

        /// <param name="id">The rock's id.</param>
        /// <param name="at">The rock's middle in the world; <paramref name="radius"/> half its size in cells.</param>
        /// <param name="queued">True for a rock that waits in the queue (dim corners); false for the one the ship flies to now.</param>
        /// <param name="now">Seconds on the clock of the animation.</param>
        /// <param name="tint">A colour instead of the orange (a refused rock's red).</param>
        public void Show(int id, Vector3 at, float radius, bool queued, float now, Color32? tint = null)
        {
            var cam = labels.Camera;
            if (Vector3.Dot(at - cam.transform.position, cam.transform.forward) <= 0f) return;
            var mark = Find(id, now);
            mark.Used = true;
            shown++;
            var snap = tuning.BracketSnapSeconds <= 0f ? 1f : Mathf.Clamp01((now - mark.Since) / tuning.BracketSnapSeconds);
            var ease = 1f - (1f - snap) * (1f - snap) * (1f - snap);
            var grown = Mathf.Lerp(tuning.BracketSnapFrom, 1f, ease);
            var units = Mathf.Max(8f, 2f * (radius / labels.Unit(at) + tuning.BracketPad) * grown);   // GUI units across, the rock's size on the screen and a gap
            var k = queued ? tuning.BracketQueued : 1f;   // a dimmer corner is a darker orange, not a see-through one
            var colour = tint ?? new Color32((byte)(bright.r * 255 * k), (byte)(bright.g * 255 * k), (byte)(bright.b * 255 * k), 255);
            var p = labels.Front(at, radius + ShipLabels.Push);
            mark.Corners.Show(p, cam.transform.rotation, labels.Unit(p), units, colour, Mathf.Clamp(units * tuning.BracketArm, tuning.BracketThick + 1, units / 2f), tuning.BracketThick);
        }

        /// <summary>"HOLD FULL" under the ship (<paramref name="ship"/> is its drawn body) while the hold is full; call it only for the frames it shows.</summary>
        public void Tag(Transform ship, string text, Color32 colour)
        {
            labels.Label(TagId, ship, new LabelInfo { Name = text, Color = colour, Below = true });
        }

        /// <summary>The frame's end: corners and the tag that were not asked for are gone.</summary>
        public void End()
        {
            labels.End();
            foreach (var m in marks) if (!m.Used) { m.Corners.Hide(); m.Id = -1; }
        }

        Mark Find(int id, float now)
        {
            foreach (var m in marks) if (m.Id == id) return m;
            foreach (var m in marks) if (m.Id < 0) { Claim(m, id, now); return m; }
            var made = new Mark { Corners = new WorldBrackets(parent, "Rock corners") };
            marks.Add(made);
            Claim(made, id, now);
            return made;
        }

        static void Claim(Mark m, int id, float now) { m.Id = id; m.Since = now; }
    }
}
