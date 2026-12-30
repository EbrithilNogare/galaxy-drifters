using System.Collections.Generic;
using GD.Core.View;
using GD.Data;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The 3D stage of the Fit screen (decisions 2026-12-14 "Fit is fully 3D and matches the ship's real shape"): Core.View's <see cref="ShipPicture"/> (a copy of the real model on a layer of its own) seen by a
    /// perspective camera from behind and above, nearly top-down (data/fit.json viewAngle, 80 degrees above the horizon) so the hull's shape still reads, the same framing on every layer so the ship never jumps. A deck shows the hull as it flies, cut open just above that deck (the camera's near
    /// plane is the cut: <see cref="Camera.CalculateObliqueMatrix"/>), with that deck and the ones below it inside; the decks above, the guns and the roof are cut away. The hull layer shows the whole outside.
    /// Every place of the fitting is a point of the real model: the grid is the kit's (one unit a cell round the model's middle on the deck floor, the front row at +y; glTFast turns Blender's (x, y, z) into Unity's
    /// (−x, z, −y)); a deck shown is lit by its own lamps (Core.View's <see cref="Lamps"/>, data/lights.json), the hull by none. The engine tiles lie behind the grid in the kit's engine row under the engine anchor of that slot (engine slot n = anchor engine_n, as in flight), the laser slots are the laser anchors.</summary>
    sealed class FitPicture : System.IDisposable
    {
        /// <summary>The camera's field of view and how much of the picture the whole ship fills.</summary>
        const float Fov = 26f, Fill = .95f;
        /// <summary>The kit's engine row: its middle lies this far behind the grid's back edge (the old pixel plans, now art/plans.json: 5 px of a 16 px cell, then one cell).</summary>
        internal const float EngineRow = 5f / 16f + .5f;
        /// <summary>The deck's floor plate is this much under the floor (art/shipkit.py deck_core).</summary>
        const float Plate = .04f;

        readonly ShipPicture ship;
        readonly List<Transform> decks = new List<Transform>();
        readonly float[] floorY;
        readonly Lamps[] lamps;
        readonly float storey, scale, angle;
        int shownLayer = -1;

        public RenderTexture Texture => ship.Texture;
        public float Aspect => ship.Aspect;
        public Camera Camera => ship.Camera;
        public int Layer => ship.Layer;
        public Transform Copy => ship.Copy.transform;
        public int Decks => decks.Count;
        /// <summary>One grid cell in world units.</summary>
        public float Scale => scale;

        /// <summary>Null when the ship has no model to copy.</summary>
        /// <param name="angle">How high the camera looks from, degrees above the horizon (data/fit.json viewAngle; 90 = straight down).</param>
        /// <param name="light">What is left of the ship's own light, and <paramref name="colour"/> of its colour (<see cref="FitRest"/>).</param>
        public static FitPicture Make(ViewContext view, int pixelsW, int pixelsH, float angle, float light, float colour)
        {
            var ship = ShipPicture.Make(view, "Fit picture", pixelsW, pixelsH);
            if (ship == null) return null;
            FitRest.Dim(ship.Copy, light, colour);
            return new FitPicture(ship, angle, view.Data);
        }

        FitPicture(ShipPicture ship, float angle, DataSet data)
        {
            this.ship = ship; this.angle = angle;
            ship.Copy.transform.rotation = SimSpace.Facing(Mathf.PI);   // nose to the left: a ship is longer than wide, so the wide picture holds it large (user, 2026-12-23)
            scale = ship.Copy.transform.lossyScale.y;
            foreach (var anchor in AnchorsOf("laser_")) for (var i = anchor.childCount - 1; i >= 0; i--) Scrap.Kill(anchor.GetChild(i).gameObject);   // the live ship's guns: the stage puts the fitted ones itself
            foreach (var r in ship.Copy.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // a roof cut away must not shade the deck
            foreach (Transform layer in ship.Copy.transform)
            {
                var d = ModelParts.DeckOf(layer.name);
                if (d < 0) continue;
                while (decks.Count <= d) decks.Add(null);
                decks[d] = layer;
            }
            floorY = new float[decks.Count];
            lamps = new Lamps[decks.Count];   // only the deck shown is lit: the decks under it are hidden by its floor, and URP's Forward+ draws at most 32 lights a camera on web and phones
            for (var d = 0; d < decks.Count; d++) if (decks[d]) { lamps[d] = Lamps.Of(data, decks[d], scale, ship.Layer, Lamps.MostPerCamera); lamps[d].On(false); }
            for (var d = 0; d < decks.Count; d++) floorY[d] = decks[d] ? DeckBounds(d).min.y + Plate * scale : ship.Copy.transform.position.y;
            storey = decks.Count > 1 ? floorY[1] - floorY[0] : decks.Count == 1 ? DeckBounds(0).max.y - floorY[0] : 1f;
            ship.Camera.orthographic = false;
            ship.Camera.fieldOfView = Fov;
            ship.Show(Side.Outside);
            var bounds = ModelParts.BoundsOf(ship.Copy);
            ship.Show(Side.Inside);
            bounds.Encapsulate(ModelParts.BoundsOf(ship.Copy));
            Frame(bounds);
        }

        List<Transform> AnchorsOf(string kind)
        {
            var found = new List<Transform>();
            foreach (var t in ship.Copy.GetComponentsInChildren<Transform>(true))
                if (ModelParts.IsAnchor(t.name, kind)) found.Add(t);
            return found;
        }

        Bounds DeckBounds(int d)
        {
            var b = new Bounds(decks[d].position, Vector3.zero);
            var first = true;
            foreach (var r in decks[d].GetComponentsInChildren<Renderer>(true))
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>The camera behind and above the ship, looking down at <see cref="angle"/> degrees above the horizon, as close as lets the whole model fill <see cref="Fill"/> of the picture (its width, unless the height runs out first), centred.</summary>
        void Frame(Bounds b)
        {
            var cam = ship.Camera;
            var rotation = Quaternion.Euler(angle, 0f, 0f);   // 90 = straight down with the nose up; less looks from the stern
            var centre = b.center;
            var corners = new Vector3[8];
            for (var i = 0; i < 8; i++) corners[i] = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            var distance = b.extents.magnitude * 4f;
            for (var pass = 0; pass < 4; pass++)
            {
                float lo = b.extents.magnitude * .5f, hi = b.extents.magnitude * 40f;
                for (var step = 0; step < 30; step++)
                {
                    distance = (lo + hi) / 2f;
                    cam.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * distance, rotation);
                    if (Span(corners, out _) > Fill) lo = distance; else hi = distance;
                }
                distance = hi;
                cam.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * distance, rotation);
                Span(corners, out var middle);   // centre the picture of the box: move the aim by what is off
                var off = middle - new Vector2(.5f, .5f);
                var depth = cam.transform.InverseTransformPoint(b.center).z;
                var h = 2f * depth * Mathf.Tan(Fov * .5f * Mathf.Deg2Rad);
                centre += cam.transform.right * (off.x * h * Aspect) + cam.transform.up * (off.y * h);
            }
            cam.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * distance, rotation);
            cam.nearClipPlane = Mathf.Max(.05f, distance * .2f);
            cam.farClipPlane = distance * 3f;
        }

        /// <summary>The larger share of the picture's width or height the points take, and the middle of their box (0..1 from the bottom left).</summary>
        float Span(Vector3[] points, out Vector2 middle)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            foreach (var p in points)
            {
                var v = ship.Camera.WorldToViewportPoint(p);
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            middle = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
            return Mathf.Max(x1 - x0, y1 - y0);
        }

        /// <summary>Shows a layer: a deck (0 = floor 1) cut open above it with the decks under it, or the hull (<paramref name="layer"/> = the number of decks, or any ship without decks) whole. Draws again.</summary>
        public void Show(int layer)
        {
            if (layer != shownLayer)
            {
                shownLayer = layer;
                for (var d = 0; d < lamps.Length; d++) lamps[d]?.On(d == layer);
                var cam = ship.Camera;
                ship.Show(Side.Outside);
                cam.ResetProjectionMatrix();
                if (layer < decks.Count)
                {
                    for (var d = 0; d <= layer; d++)
                        if (decks[d]) foreach (var r in decks[d].GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                    var cut = new Plane(Vector3.down, new Vector3(0f, Ceiling, 0f));   // what is above the deck's walls is cut away; the normal points to what stays
                    var m = cam.worldToCameraMatrix;
                    var n = m.MultiplyVector(cut.normal).normalized;
                    var p = m.MultiplyPoint(cut.ClosestPointOnPlane(cam.transform.position));
                    cam.projectionMatrix = cam.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n)));
                }
            }
            Render();
        }

        public void Render() { if (ShipPicture.CanDraw) ship.Camera.Render(); }

        /// <summary>The world height of a deck's floor (the top of its floor plate).</summary>
        public float Floor(int deck) => deck >= 0 && deck < floorY.Length ? floorY[deck] : ship.Copy.transform.position.y;

        /// <summary>The height above which the deck shown is cut away; no limit on the hull.</summary>
        public float Ceiling => shownLayer >= 0 && shownLayer < decks.Count ? floorY[shownLayer] + storey * 1.02f : float.MaxValue;

        /// <summary>The deck an anchor's height is on.</summary>
        public int DeckAt(float y)
        {
            var d = 0;
            while (d + 1 < floorY.Length && y >= floorY[d + 1] - .01f) d++;
            return d;
        }

        /// <summary>A point on the grid of a <paramref name="w"/> × <paramref name="h"/> grid (<paramref name="x"/> columns from the left edge, <paramref name="y"/> rows from the front edge) on the floor of <paramref name="deck"/>, in the world.</summary>
        public Vector3 Grid(float x, float y, int w, int h, int deck)
        {
            float bx = x - w / 2f, by = h / 2f - y;   // Blender: x to the right, y to the front
            var p = ship.Copy.transform.TransformPoint(new Vector3(-bx, 0f, -by));
            p.y = Floor(deck);
            return p;
        }

        /// <summary>Where the engine slot's tile is (the middle of the tile, on the floor of the deck the slot's anchor is on), or false when the model has no anchor for the slot.</summary>
        public bool EngineTile(int slot, int h, out Vector3 at, out int deck)
        {
            at = default; deck = 0;
            if (!ship.FindAnchor("engine_", slot, out var node)) return false;
            deck = DeckAt(node.position.y);
            var local = ship.Copy.transform.InverseTransformPoint(node.position);
            at = ship.Copy.transform.TransformPoint(new Vector3(local.x, 0f, h / 2f + EngineRow));
            at.y = Floor(deck);
            return true;
        }

        /// <summary>The anchor of a slot (engine_2, laser_0), or false when the model has none.</summary>
        public bool Anchor(string kind, int index, out Transform node) => ship.FindAnchor(kind, index, out node);

        /// <summary>Where a world point is in the picture: 0..1 from the left, 0..1 from the top, and its distance in front of the camera.</summary>
        public Vector3 Where(Vector3 world) => ship.Where(world);

        /// <summary>The ray from the camera through a point of the picture (0..1 from the left, 0..1 from the top).</summary>
        public Ray Ray(Vector2 picture)
        {
            var t = Mathf.Tan(Fov * .5f * Mathf.Deg2Rad);   // worked out from the field of view: the cut-away projection moves the near plane, not the rays
            var cam = ship.Camera.transform;
            return new Ray(cam.position, cam.TransformDirection(new Vector3((picture.x * 2f - 1f) * t * Aspect, (1f - picture.y * 2f) * t, 1f)).normalized);
        }


        /// <summary>The lamps of a deck (the tests read them); null for a deck the model lacks.</summary>
        public Lamps LampsOf(int deck) => deck >= 0 && deck < lamps.Length ? lamps[deck] : null;

        public void Dispose() { foreach (var l in lamps) l?.Dispose(); ship.Dispose(); }
    }
}
