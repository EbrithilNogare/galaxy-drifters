using GD.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>A layer of grit or scrap below the play plane (data/layers.json, a layer with perScreen): real things standing still in the world at the layer's depth, so they
    /// move on screen only because the camera flies over them and their parallax is the true one at every zoom (user, 2026-12-13: "moved by code, it stutters").
    /// The depth comes from the layer's parallax at the start zoom (a layer that drifts at 0.8 of the plane's speed there lies 68 × (1/0.8 − 1) = 17 cells down).
    /// The world is cut into square chunks; what a chunk holds follows from its place and the layer's seed alone, so a chunk that comes back holds the same pieces.
    /// Every frame the camera's view of the layer's plane is measured; when the chunks it touches (plus one chunk round them, so nothing pops in at an edge) change,
    /// the layer's one mesh is written again from reused buffers (pieces come and go with their chunks; a steady density, any zoom). One mesh and one draw call per layer.
    /// Scrap is low-poly rocks lit from the upper left (Resources/DustRock.shader), static (user, 2026-12-12: darker, 30 % smaller, not turning); grit is specks that face
    /// the camera, never thinner than one real pixel (Resources/DustSpeck.shader). View only: the Sim never sees it.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class Dust : MonoBehaviour
    {
        /// <summary>A chunk's side in cells.</summary>
        public const float Chunk = 24f;
        /// <summary>The design's art pixel on the play plane at the start zoom, in cells: 1920 real pixels show 96 cells, an art pixel is 2 real pixels.</summary>
        public const float ArtPixel = 0.1f;
        const float FullHd = 16f / 9f;

        GameCamera view;
        SpaceLayer layer;
        DustShapes shapes;
        Mesh mesh;
        Material material;
        Color tint;
        int seed;
        float size;
        bool rocks;
        RectInt drawn = new RectInt(0, 0, -1, -1);
        readonly Vector3[] corners = new Vector3[4];

        public float Parallax => layer.Parallax;
        /// <summary>Cells below the play plane.</summary>
        public float Depth { get; private set; }
        /// <summary>Pieces per square cell, and the pieces in the mesh now.</summary>
        public float Density { get; private set; }
        public int Count { get; private set; }
        public bool Rocks => rocks;
        public int Rebuilds { get; private set; }

        /// <summary>How deep a layer of this parallax at the start zoom lies (cells below the play plane): seen from the camera's height, it moves at that share of the plane's speed.</summary>
        public static float DepthOf(float parallax) => GameCamera.Height * (1f / Mathf.Max(0.01f, parallax) - 1f);

        /// <param name="minDepth">Never higher than this (data/heights.json: dust, below the station).</param>
        public static Dust Create(GameCamera view, SpaceLayer layer, float minDepth = 14f)
        {
            var go = new GameObject("Dust " + layer.Id);
            var self = go.AddComponent<Dust>();
            self.view = view;
            self.layer = layer;
            self.rocks = layer.Kind == SpaceLayer.Debris;
            self.seed = SeedOf(layer.Id);
            self.shapes = new DustShapes(self.seed);
            self.Depth = Mathf.Max(minDepth, DepthOf(layer.Parallax));
            var shrink = GameCamera.Height / (GameCamera.Height + self.Depth);   // how much smaller a thing at that depth looks than on the plane, at the start zoom
            self.size = layer.Size * ArtPixel / shrink;
            self.Density = layer.PerScreen / Footprint(self.Depth, 1f, FullHd);
            ColorUtility.TryParseHtmlString(layer.Color, out var tint);
            self.tint = tint * layer.Light;
            self.mesh = new Mesh { name = "Dust " + layer.Id };
            self.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = self.mesh;
            var r = go.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>(self.rocks ? "DustRock" : "DustSpeck");
            if (!shader) Debug.LogError("Dust: shader missing");
            r.sharedMaterial = self.material = new Material(shader) { name = go.name, renderQueue = 2001 + Mathf.RoundToInt(layer.Parallax * 100) };   // far layers first
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            self.Draw();
            return self;
        }

        /// <summary>A number made of a layer's id, the same on every run, so two layers never share their random places.</summary>
        public static int SeedOf(string id)
        {
            var h = 17;
            foreach (var c in id) h = h * 31 + c;
            return h;
        }

        /// <summary>The area (square cells) of the plane <paramref name="depth"/> cells below the play plane that the game camera sees at <paramref name="zoom"/> on a screen of that aspect.</summary>
        public static float Footprint(float depth, float zoom, float aspect)
        {
            var eye = new Vector3(0f, GameCamera.Height, -GameCamera.Back) * zoom;
            var forward = (-eye).normalized;
            var right = Vector3.right;
            var up = Vector3.Cross(forward, right);
            var ty = Mathf.Tan(GameCamera.Fov * 0.5f * Mathf.Deg2Rad);
            var area = 0f;
            var prev = Vector2.zero;
            for (int k = 0; k <= 4; k++)
            {
                var sx = (k % 4 == 1 || k % 4 == 2) ? 1f : -1f;
                var sy = (k % 4 >= 2) ? 1f : -1f;
                var dir = forward + right * (ty * aspect * sx) + up * (ty * sy);
                var hit = eye + dir * ((-depth - eye.y) / dir.y);
                var p = new Vector2(hit.x, hit.z);
                if (k > 0) area += prev.x * p.y - p.x * prev.y;
                prev = p;
            }
            return Mathf.Abs(area) * 0.5f;
        }

        void LateUpdate() => Draw();

        /// <summary>Measures what the camera sees of the layer and writes the mesh again if other chunks are in view (the editor's pictures call it: they run no LateUpdate).</summary>
        public void Draw()
        {
            var cam = view ? view.Camera : null;
            if (!cam) return;
            if (!Seen(cam, out var min, out var max)) return;
            var margin = Chunk + size;
            var want = new RectInt(Mathf.FloorToInt((min.x - margin) / Chunk), Mathf.FloorToInt((min.y - margin) / Chunk), 0, 0);
            want.xMax = Mathf.FloorToInt((max.x + margin) / Chunk) + 1;
            want.yMax = Mathf.FloorToInt((max.y + margin) / Chunk) + 1;
            if (want.Equals(drawn)) return;
            drawn = want;
            Build(want);
        }

        /// <summary>The box (x, z) round where the camera's four corner rays meet the layer's plane; false when one misses it.</summary>
        bool Seen(Camera cam, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue); max = -min;
            for (int k = 0; k < 4; k++)
            {
                var ray = cam.ViewportPointToRay(new Vector3(k % 2, k / 2, 0f));
                if (ray.direction.y > -1e-3f) return false;
                var hit = ray.origin + ray.direction * ((-Depth - ray.origin.y) / ray.direction.y);
                min = Vector2.Min(min, new Vector2(hit.x, hit.z)); max = Vector2.Max(max, new Vector2(hit.x, hit.z));
            }
            return true;
        }

        void Build(RectInt chunks)
        {
            shapes.Clear();
            Count = 0;
            var perChunk = Density * Chunk * Chunk;
            for (int cz = chunks.yMin; cz < chunks.yMax; cz++)
                for (int cx = chunks.xMin; cx < chunks.xMax; cx++)
                {
                    var h = DustShapes.Seed(seed, cx, cz);
                    var n = Mathf.FloorToInt(perChunk + DustShapes.Next(ref h));
                    for (int i = 0; i < n; i++)
                    {
                        var at = new Vector3((cx + DustShapes.Next(ref h)) * Chunk, -Depth, (cz + DustShapes.Next(ref h)) * Chunk);
                        var shade = 0.75f + 0.35f * DustShapes.Next(ref h);
                        var c = (Color32)new Color(tint.r * shade, tint.g * shade, tint.b * shade, 1f);
                        if (rocks)
                        {
                            var turn = Quaternion.Euler(360f * DustShapes.Next(ref h), 360f * DustShapes.Next(ref h), 360f * DustShapes.Next(ref h));
                            shapes.Rock((int)(DustShapes.Next(ref h) * DustShapes.RockShapes) % DustShapes.RockShapes, at, size * (0.7f + 0.6f * DustShapes.Next(ref h)), turn, c);
                        }
                        else shapes.Speck(at, size, 1f, c);
                        Count++;
                    }
                }
            var lo = new Vector3(chunks.xMin * Chunk, -Depth - size, chunks.yMin * Chunk);
            var hi = new Vector3(chunks.xMax * Chunk, -Depth + size, chunks.yMax * Chunk);
            var bounds = new Bounds((lo + hi) * 0.5f, hi - lo);
            shapes.Into(mesh, bounds);
            Rebuilds++;
        }

        void OnDestroy() { ModelTint.Remove(mesh); ModelTint.Remove(material); }
    }
}
