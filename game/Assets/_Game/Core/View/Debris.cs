using GD.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>A layer of scrap between the play plane and the stars (data/layers.json, a layer with kind "debris"): small dark low-poly
    /// chunks that tumble slowly and drift at the layer's parallax as the camera follows the ship, like <see cref="Motes"/> (same tile, same
    /// wrapping, same depth rules). Kept dark and low in contrast on purpose, so rocks, loot and ships stay what the eye goes to (user, 2026-12-12).
    /// View only. One mesh, one draw call: a piece is <see cref="Facets"/> flat triangles with a colour each (lit toward the upper left, shaded away
    /// from it, by the facet's angle as the piece turns, so the light stays at the upper left), turned by Debris.shader.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class Debris : MonoBehaviour
    {
        public const int Facets = 7;
        const float ScreenCells = 96f * 54f;   // a Full HD screen at the game camera (docs/design/11-models.md)
        const float Spin = 0.45f;              // the fastest turn, radians a second

        static readonly int FocusId = Shader.PropertyToID("_Focus"), ParallaxId = Shader.PropertyToID("_Parallax"), TileId = Shader.PropertyToID("_Tile");

        GameCamera view;
        Material material;

        public float Parallax { get; private set; }
        public int Count { get; private set; }

        public static Debris Create(GameCamera view, SpaceLayer layer, float depth = Motes.Depth)
        {
            var shader = Resources.Load<Shader>("Debris");
            if (!shader) Debug.LogError("Debris: shader missing");
            var go = new GameObject("Debris " + layer.Id);
            var self = go.AddComponent<Debris>();
            self.view = view;
            self.Parallax = layer.Parallax;
            self.Count = Mathf.Max(1, Mathf.RoundToInt(layer.PerScreen * Motes.Tile * Motes.Tile / ScreenCells));
            ColorUtility.TryParseHtmlString(layer.Color, out var tint);
            go.AddComponent<MeshFilter>().sharedMesh = Build(Motes.SeedOf(layer.Id), self.Count, layer.Size, tint * layer.Light, depth);
            var r = go.AddComponent<MeshRenderer>();
            self.material = new Material(shader) { name = "Debris" };
            self.material.SetFloat(ParallaxId, layer.Parallax);
            self.material.SetFloat(TileId, Motes.Tile);
            self.material.renderQueue = 2001 + Mathf.RoundToInt(layer.Parallax * 100); // the far layers first, then the near ones over them
            r.sharedMaterial = self.material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            self.LateUpdate();
            return self;
        }

        /// <summary>After the camera has moved this frame (flight's View, order 110).</summary>
        void LateUpdate() => material.SetVector(FocusId, view.Focus);

        /// <summary>Each piece: an irregular ring of <see cref="Facets"/> corners round a middle point, 0.65 to 1.15 of its half width, one flat triangle per side.
        /// A vertex holds the piece's place in the tile (x, z; y = below the plane), its offset from the middle in art pixels, where the piece's turn starts and how fast, and the angle its facet faces.</summary>
        static Mesh Build(int seed, int count, float size, Color tint, float depth)
        {
            var rnd = new System.Random(seed);
            var places = new Vector3[count * Facets * 3];
            var shape = new Vector4[count * Facets * 3];
            var colors = new Color32[count * Facets * 3];
            var mids = new Vector2[count * Facets * 3];
            var tris = new int[count * Facets * 3];
            for (var s = 0; s < count; s++)
            {
                var at = new Vector3((float)rnd.NextDouble() * Motes.Tile, -depth, (float)rnd.NextDouble() * Motes.Tile);
                var half = size * 0.5f * (0.7f + 0.6f * (float)rnd.NextDouble());
                var turn0 = (float)rnd.NextDouble() * Mathf.PI * 2;
                var spin = ((float)rnd.NextDouble() * 2 - 1) * Spin;
                var ring = new Vector2[Facets];
                for (var k = 0; k < Facets; k++)
                {
                    var a = (k + 0.3f * ((float)rnd.NextDouble() - 0.5f)) / Facets * Mathf.PI * 2;
                    ring[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * half * (0.65f + 0.5f * (float)rnd.NextDouble());
                }
                for (var k = 0; k < Facets; k++)
                {
                    var a = ring[k]; var b = ring[(k + 1) % Facets];
                    var mid = Mathf.Atan2(a.y + b.y, a.x + b.x);
                    var c = (Color32)(tint * (0.92f + 0.16f * (float)rnd.NextDouble()));
                    var v = (s * Facets + k) * 3;
                    shape[v] = new Vector4(0, 0, turn0, spin); shape[v + 1] = new Vector4(a.x, a.y, turn0, spin); shape[v + 2] = new Vector4(b.x, b.y, turn0, spin);
                    for (var j = 0; j < 3; j++) { places[v + j] = at; colors[v + j] = c; mids[v + j] = new Vector2(mid, 0f); tris[v + j] = v + j; }
                }
            }
            var mesh = new Mesh { name = "Debris" };
            mesh.SetVertices(places);
            mesh.SetUVs(0, shape);
            mesh.SetUVs(1, mids);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f); // the shader moves the pieces round the camera: never culled
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
