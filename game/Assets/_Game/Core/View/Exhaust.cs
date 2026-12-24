using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>The fire behind a ship's thrusters, the one of the design document's ship pictures (the old pixel ship art, now deleted), not a
    /// trail: short, tapering to a point, in three bands (light near the nozzle, cyan at the tip, the tip see-through), and it grows with
    /// <see cref="Thrust"/> (0 to 1). A nozzle is 8 art pixels wide; the fire is (nozzle × 0.9 + 2) × thrust pixels long, at most 10, and
    /// flickers by one pixel. Only on engine anchors that have a thruster drawn: with no thruster there is no nozzle and no fire
    /// (docs/design/06-art-style.md, slots). Whoever flies the ship sets <see cref="Thrust"/> (the Flight feature's View); at 0 nothing is drawn.</summary>
    [DefaultExecutionOrder(120)] // after the Flight View (110) has set the thrust this frame
    public sealed class Exhaust : MonoBehaviour
    {
        /// <summary>One art pixel in cells (a cell is 10 art pixels).</summary>
        public const float Pixel = 0.1f;
        /// <summary>The nozzle's width in art pixels (the thruster is a hexagon 0.72 cells across, a little wider at its mouth) and how far behind its anchor the mouth is, in cells.</summary>
        public const int NozzleWidth = 8;
        public const float Behind = 0.95f;
        public const int MaxLength = 10;
        /// <summary>The share of <see cref="LengthPixels"/> a flame is drawn at (user, 2026-12-23: a third of the old length).</summary>
        public const float Shorten = 1f / 3f;
        /// <summary>How fast the fire grows and shrinks, in thrust per second: the player's ship (from nothing to flat out in a quarter of a second) and every other ship (a third of a second).</summary>
        public const float PlayerRate = 4f, NpcRate = 3f;

        static readonly Color32 Hot = new Color32(183, 238, 255, 255), Mid = new Color32(125, 227, 255, 255), Cool = new Color32(70, 216, 255, 170); // ramp(#46d8ff) 5, 4, 3
        static Mesh mesh;
        static Material material;

        sealed class Flame
        {
            public Transform Node;
            public MeshRenderer Fire;
            public Renderer[] Nozzle;
            public int Index;
        }

        readonly List<Flame> flames = new List<Flame>();

        /// <summary>How hard the engines work, 0 (off) to 1 (flat out).</summary>
        public float Thrust { get; set; }
        /// <summary>No fire at all, whatever the thrust: the ship hides (<see cref="Veil"/>).</summary>
        public bool Off { get; set; }

        /// <summary>How hard engines look to work at this speed, 0 to 1: the speed over the top speed, and no fire with no top speed.</summary>
        public static float ThrustFor(float speed, float top) => top > 0f ? Mathf.Clamp01(speed / top) : 0f;

        /// <summary>One frame of the fire growing or shrinking toward <paramref name="thrust"/> at <paramref name="rate"/> (<see cref="PlayerRate"/>, <see cref="NpcRate"/>).</summary>
        public void Toward(float thrust, float rate) => Thrust = Mathf.MoveTowards(Thrust, thrust, rate * Time.deltaTime);

        /// <summary>A fire for every engine anchor ("engine_" + a number) of the body; call it after the thrusters are mounted (<see cref="ModelParts.Mount"/>),
        /// because a flame burns only where one of the thruster's renderers is drawn. Returns the component.</summary>
        public static Exhaust Fit(GameObject body)
        {
            var self = body.GetComponent<Exhaust>();
            if (!self) self = body.AddComponent<Exhaust>();
            foreach (var node in body.GetComponentsInChildren<Transform>(true))
            {
                if (!ModelParts.IsAnchor(node.name, "engine_")) continue;
                var nozzle = node.GetComponentsInChildren<Renderer>(true);
                var go = new GameObject("flame");
                go.transform.SetParent(node, false);
                go.transform.localPosition = new Vector3(0f, 0f, Behind); // the models' tail is +Z (SimSpace.ModelYaw)
                go.AddComponent<MeshFilter>().sharedMesh = FlameMesh();
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = FlameMaterial();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.enabled = false;
                self.flames.Add(new Flame { Node = go.transform, Fire = r, Nozzle = nozzle, Index = self.flames.Count });
            }
            return self;
        }

        /// <summary>How long the fire is, in art pixels (0 when there is none): (nozzle × 0.9 + 2) × thrust rounded, plus the flicker (0 or 1), 1 to 10.</summary>
        public static int LengthPixels(float thrust, int flicker) =>
            thrust <= 0.01f ? 0 : Mathf.Clamp(Mathf.RoundToInt((NozzleWidth * 0.9f + 2f) * Mathf.Clamp01(thrust)) + (flicker & 1), 1, MaxLength);

        public int FlameCount => flames.Count;

        /// <summary>The far end of a flame, in the world (what the tests ask: it must lie behind the stern).</summary>
        public Vector3 TipOf(int index) => flames[index].Node.TransformPoint(Vector3.forward);

        void LateUpdate() => Refresh();

        /// <summary>Sizes and shows every flame now (<see cref="LateUpdate"/> does it each frame).</summary>
        public void Refresh()
        {
            var flicker = (int)(Time.time * 15f);
            foreach (var f in flames)
            {
                var length = Off ? 0 : LengthPixels(Thrust, flicker + f.Index);
                var on = length > 0 && Drawn(f.Nozzle);
                f.Fire.enabled = on;
                if (on) f.Node.localScale = new Vector3(1f, 1f, length * Pixel * Shorten);
            }
        }

        static bool Drawn(Renderer[] nozzle)
        {
            foreach (var r in nozzle) if (r && r.enabled && r.gameObject.activeInHierarchy) return true;
            return false;
        }

        static Material FlameMaterial()
        {
            if (material) return material;
            var shader = Resources.Load<Shader>("Flame");
            if (!shader) Debug.LogError("Exhaust: shader missing");
            return material = new Material(shader) { name = "Flame" };
        }

        /// <summary>One tapering flame one cell long and <see cref="NozzleWidth"/> pixels wide, pointing along +Z: three bands (0 to 35%, 35 to 70%, 70 to 100% of the length)
        /// that narrow in a straight line to a point; the game stretches it to the real length.</summary>
        static Mesh FlameMesh()
        {
            if (mesh) return mesh;
            var cuts = new[] { 0f, 0.35f, 0.7f, 1f };
            var bands = new[] { Hot, Mid, Cool };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();
            for (var b = 0; b < 3; b++)
            {
                var a = NozzleWidth * Pixel * 0.5f * (1f - cuts[b]);
                var c = NozzleWidth * Pixel * 0.5f * (1f - cuts[b + 1]);
                var i = verts.Count;
                verts.Add(new Vector3(-a, 0f, cuts[b])); verts.Add(new Vector3(a, 0f, cuts[b]));
                verts.Add(new Vector3(-c, 0f, cuts[b + 1])); verts.Add(new Vector3(c, 0f, cuts[b + 1]));
                for (var k = 0; k < 4; k++) colors.Add(bands[b]);
                tris.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            mesh = new Mesh { name = "Flame" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
