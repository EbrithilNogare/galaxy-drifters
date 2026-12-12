using GD.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Core.View
{
    /// <summary>A layer of grit between the play plane and the stars (data/layers.json, a layer with perScreen and no kind): it drifts at the
    /// layer's parallax as the camera follows the ship, so flying shows (docs/design/05-energy-flight.md). View only: the Sim never sees it,
    /// nothing hits it. One mesh, one draw call: the specks sit in a square tile around the point the camera looks at, and Motes.shader wraps
    /// them round it, so the field never ends. Whole art pixels like the stars (the layer's size is the width), faint, in the starfield's colours.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class Motes : MonoBehaviour
    {
        /// <summary>The tile's side in cells: wider than what the camera shows (about 96 × 54 cells, more toward the top), so no edge is seen.</summary>
        public const float Tile = 160f;
        /// <summary>How far below the play plane the specks are drawn when nothing says (cells); the game takes it from data/heights.json (dust), below the station's underside.</summary>
        public const float Depth = 14f;
        const float ScreenCells = 96f * 54f;   // a Full HD screen at the game camera (docs/design/11-models.md)

        static readonly int FocusId = Shader.PropertyToID("_Focus"), ParallaxId = Shader.PropertyToID("_Parallax"), TileId = Shader.PropertyToID("_Tile");

        GameCamera view;
        Material material;

        public float Parallax { get; private set; }
        public int Count { get; private set; }

        /// <summary>A number made of a layer's id, the same on every run, so two layers never share their random places.</summary>
        public static int SeedOf(string id)
        {
            var h = 17;
            foreach (var c in id) h = h * 31 + c;
            return h;
        }

        /// <param name="depth">Cells below the play plane (data/heights.json: dust).</param>
        public static Motes Create(GameCamera view, SpaceLayer layer, float depth = Depth)
        {
            var shader = Resources.Load<Shader>("Motes");
            if (!shader) Debug.LogError("Motes: shader missing");
            var go = new GameObject("Motes " + layer.Id);
            var self = go.AddComponent<Motes>();
            self.view = view;
            self.Parallax = layer.Parallax;
            self.Count = Mathf.Max(1, Mathf.RoundToInt(layer.PerScreen * Tile * Tile / ScreenCells));
            ColorUtility.TryParseHtmlString(layer.Color, out var tint);
            go.AddComponent<MeshFilter>().sharedMesh = Build(SeedOf(layer.Id), self.Count, layer.Size, tint * layer.Light, depth);
            var r = go.AddComponent<MeshRenderer>();
            self.material = new Material(shader) { name = "Motes" };
            self.material.SetFloat(ParallaxId, layer.Parallax);
            self.material.SetFloat(TileId, Tile);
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

        /// <summary>Each speck: its place in the tile (x, z; y = below the plane), its corner and width, a colour from 60 to 100% of the tint.</summary>
        static Mesh Build(int seed, int count, float size, Color tint, float depth)
        {
            var rnd = new System.Random(seed);
            var places = new Vector3[count * 4];
            var corners = new Vector3[count * 4];
            var colors = new Color32[count * 4];
            var tris = new int[count * 6];
            for (var s = 0; s < count; s++)
            {
                var at = new Vector3((float)rnd.NextDouble() * Tile, -depth, (float)rnd.NextDouble() * Tile);
                var c = (Color32)(tint * (0.6f + 0.4f * (float)rnd.NextDouble()));
                for (var k = 0; k < 4; k++)
                {
                    var v = s * 4 + k;
                    places[v] = at;
                    corners[v] = new Vector3(k % 2, k < 2 ? 0 : 1, size);
                    colors[v] = c;
                }
                var t = s * 6;
                tris[t] = s * 4; tris[t + 1] = s * 4 + 2; tris[t + 2] = s * 4 + 1;
                tris[t + 3] = s * 4 + 1; tris[t + 4] = s * 4 + 2; tris[t + 5] = s * 4 + 3;
            }
            var mesh = new Mesh { name = "Motes" };
            mesh.SetVertices(places);
            mesh.SetUVs(0, corners);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f); // the shader moves the specks round the camera: never culled
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
