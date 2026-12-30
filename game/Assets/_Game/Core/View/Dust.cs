using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>One kind of dust below the play plane (data/layers.json, kind grit or debris): real things standing still in the world, each at its own depth, so they move on
    /// screen only because the camera flies over them and their parallax is the true one at every zoom (user, 2026-12-13: "moved by code, it stutters"). Where the pieces are
    /// is <see cref="DustField"/>'s; here they become meshes, four draw calls in all: one for the specks, three for the scrap (by depth, so a rebuild stays small). Every frame
    /// the chunks the camera sees are measured; when a mesh's chunks change, it is written again from reused buffers (pieces come and go with their chunks; a steady density, any zoom).
    /// Scrap is low-poly rocks lit from the upper left (Resources/DustRock.shader), static (user, 2026-12-12: darker, not turning); grit is specks that face the camera,
    /// never thinner than one real pixel (Resources/DustSpeck.shader). View only: the Sim never sees it.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class Dust : MonoBehaviour
    {
        /// <summary>The widest screen the editor's pictures and tests may render after the last <see cref="Draw"/>.</summary>
        const float WidestPicture = 2.4f;

        /// <summary>The slabs of one mesh: <see cref="First"/> up to <see cref="End"/> (not included).</summary>
        sealed class Part
        {
            public int First, End, Count;
            public Mesh Mesh;
        }

        /// <summary>How many of the data's pieces are shown (Settings, Space dust): 0 none, 1 the data's, more adds pieces between them. The meshes follow in the next frame.</summary>
        public static float Share { get; set; } = 1f;

        GameCamera view;
        DustField field;
        DustShapes shapes;
        Material material;
        bool rocks;
        Part[] parts;
        readonly DustField.Span[] drawn = new DustField.Span[DustField.Slabs];
        readonly List<DustPiece> pieces = new List<DustPiece>(1024);
        bool made;

        public DustField Field => field;
        /// <summary>Pieces in the meshes now.</summary>
        public int Count { get { var n = 0; foreach (var p in parts) n += p.Count; return n; } }
        public bool Rocks => rocks;
        public int Rebuilds { get; private set; }

        /// <param name="zoom">The start zoom (camera.zoomMax): where the data's density is counted.</param>
        /// <param name="ceiling">No piece nearer the play plane than this (data/heights.json: dust, below the station).</param>
        public static Dust Create(GameCamera view, SpaceLayer kind, float zoom, float ceiling)
        {
            var go = new GameObject("Dust " + kind.Id);
            var self = go.AddComponent<Dust>();
            self.view = view;
            self.rocks = kind.Kind == SpaceLayer.Debris;
            var seed = DustField.SeedOf(kind.Id);
            self.field = new DustField(kind, zoom, ceiling, seed);
            self.shapes = new DustShapes(seed);
            var shader = Resources.Load<Shader>(self.rocks ? "DustRock" : "DustSpeck");
            if (!shader) Debug.LogError("Dust: shader missing");
            self.material = new Material(shader) { name = go.name };
            var cuts = DustField.Meshes(self.rocks);
            self.parts = new Part[cuts.Length - 1];
            for (int i = 0; i < self.parts.Length; i++) self.parts[i] = self.Add(cuts[i], cuts[i + 1]);
            self.Draw();
            return self;
        }

        Part Add(int first, int end)
        {
            var go = new GameObject(name + " " + first);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = go.name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return new Part { First = first, End = end, Mesh = mesh };
        }

        void LateUpdate() => Draw();

        /// <summary>Measures what the camera sees and writes a mesh again if other chunks are in its view (the editor's pictures call it: they run no LateUpdate).</summary>
        public void Draw()
        {
            var cam = view ? view.Camera : null;
            if (!cam) return;
            var eye = cam.transform.position;
            if (field.Share != Share) { field.Share = Share; made = false; }
            var aspect = Application.isPlaying ? cam.aspect : Mathf.Max(cam.aspect, WidestPicture);
            foreach (var part in parts)
            {
                var changed = !made;
                for (int i = part.First; i < part.End; i++)
                {
                    var seen = field.Seen(i, (eye.x, eye.y, eye.z), aspect);
                    changed |= !seen.Equals(drawn[i]);
                    drawn[i] = seen;
                }
                if (changed) Build(part);
            }
            made = true;
        }

        void Build(Part part)
        {
            shapes.Clear();
            pieces.Clear();
            var lo = new Vector3(float.MaxValue, -field.SlabTo(part.End - 1) - field.Widest, float.MaxValue);
            var hi = new Vector3(float.MinValue, -field.SlabFrom(part.First) + field.Widest, float.MinValue);
            for (int i = part.First; i < part.End; i++)
            {
                var span = drawn[i];
                var chunk = field.Chunk(i);
                for (int cz = span.Z0; cz < span.Z1; cz++)
                    for (int cx = span.X0; cx < span.X1; cx++) field.Fill(i, cx, cz, pieces);
                lo.x = Mathf.Min(lo.x, span.X0 * chunk); lo.z = Mathf.Min(lo.z, span.Z0 * chunk);
                hi.x = Mathf.Max(hi.x, span.X1 * chunk); hi.z = Mathf.Max(hi.z, span.Z1 * chunk);
            }
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                var at = new Vector3(p.X, -p.Depth, p.Z);
                var c = (Color32)new Color(p.R, p.G, p.B, 1f);
                if (rocks)
                {
                    var turn = Quaternion.Euler(360f * p.TurnX, 360f * p.TurnY, 360f * p.TurnZ);
                    shapes.Rock((int)(p.Shape * DustShapes.RockShapes) % DustShapes.RockShapes, p.Depth > DustField.SimpleFrom, at, p.Size, turn, c);
                }
                else shapes.Speck(at, p.Size, 1f, c);
            }
            shapes.Into(part.Mesh, new Bounds((lo + hi) * 0.5f, hi - lo));
            part.Count = pieces.Count;
            Rebuilds++;
        }

        void OnDestroy()
        {
            foreach (var p in parts) ModelTint.Remove(p.Mesh);
            ModelTint.Remove(material);
        }
    }
}
