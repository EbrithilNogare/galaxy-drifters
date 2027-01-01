using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Sol.View
{
    /// <summary>The field of hexagon tiles over the opening in a station's deck: one mesh, one material (Resources/Hatch.shader), made from the model's anchors "dock" (the middle) and "hatch" (the first corner of the opening:
    /// how large it is and how it is turned). Closed it is the deck's own surface (its material <see cref="Deck"/>), its lit edges shine like the model's blue lamps (<see cref="Lamp"/>).</summary>
    public sealed class HatchField
    {
        const string Deck = "runway", Lamp = "light_blue";
        static readonly int BaseId = Shader.PropertyToID("baseColorFactor"), MetalId = Shader.PropertyToID("metallicFactor"), GlowId = Shader.PropertyToID("emissiveFactor"), LitId = Shader.PropertyToID("_Lit"), HoleId = Shader.PropertyToID("_Hole");

        readonly List<HatchTile> tiles;
        readonly List<Vector2> open = new List<Vector2>();   // by corner of the mesh
        readonly float[] state;
        readonly Mesh mesh;
        readonly Transform middle;

        public IReadOnlyList<HatchTile> Tiles => tiles;
        public MeshRenderer Renderer { get; }
        /// <summary>The middle of the opening, on the deck (world).</summary>
        public Vector3 Middle => middle.position;
        /// <summary>From its middle to a corner (world).</summary>
        public float Radius { get; }
        /// <summary>How far that tile is open, 0 to 1.</summary>
        public float Open(int tile) => state[tile];
        public bool Alive => middle;

        /// <summary>The field of a station that is drawn in its finished materials, or null when its model has no opening.</summary>
        public static HatchField Of(GameObject station)
        {
            Transform dock = null, corner = null;
            foreach (var node in station.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == "dock" || ModelParts.IsAnchor(node.name, "dock_")) dock = dock ? dock : node;
                else if (node.name == "hatch" || ModelParts.IsAnchor(node.name, "hatch_")) corner = corner ? corner : node;
            }
            return dock && corner ? new HatchField(station, dock, corner) : null;
        }

        HatchField(GameObject station, Transform dock, Transform corner)
        {
            middle = dock;
            Material deck = null, lamp = null;
            Transform hull = null;
            foreach (var r in station.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) continue;
                    if (m.name == Deck && !deck) { deck = m; hull = r.transform; }
                    if (m.name == Lamp) lamp = m;
                }
            if (!hull) hull = dock.parent;
            // In the space of the mesh the deck is part of: the brush of the painted light runs on from the deck into the tiles.
            Vector3 at = hull.InverseTransformPoint(dock.position), x = hull.InverseTransformPoint(corner.position) - at, up = hull.InverseTransformDirection(Vector3.up);
            var radius = x.magnitude;
            x /= radius;
            var y = Vector3.Cross(x, up);
            Radius = (corner.position - dock.position).magnitude;
            tiles = HatchTiles.Fill(radius);
            state = new float[tiles.Count];

            var places = new List<Vector3>(); var normals = new List<Vector3>(); var flat = new List<Vector2>(); var own = new List<Vector4>(); var corners = new List<int>();
            foreach (var t in tiles)
            {
                var first = places.Count;
                foreach (var c in t.Corners)
                {
                    places.Add(at + x * c.x + y * c.y); normals.Add(up); flat.Add(c); own.Add(new Vector4(t.Hexagon.x, t.Hexagon.y, t.Middle.x, t.Middle.y)); open.Add(Vector2.zero);
                }
                for (var k = 2; k < t.Corners.Length; k++) { corners.Add(first); corners.Add(first + k); corners.Add(first + k - 1); }
            }
            mesh = new Mesh { name = "Hatch" };
            mesh.MarkDynamic();
            mesh.SetVertices(places); mesh.SetNormals(normals); mesh.SetUVs(0, flat); mesh.SetUVs(1, own); mesh.SetUVs(2, open);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateBounds();

            var material = new Material(Resources.Load<Shader>("Hatch")) { name = "Hatch" };
            if (deck) { material.SetColor(BaseId, deck.GetColor(BaseId)); material.SetFloat(MetalId, deck.GetFloat(MetalId)); }
            if (lamp) material.SetColor(LitId, lamp.GetColor(GlowId));
            var side = Mathf.Sqrt(3f) / 2f * radius;
            material.SetVector(HoleId, new Vector4(side / HatchTiles.Across, side));

            var go = new GameObject("Hatch field");
            go.transform.SetParent(hull, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Renderer = go.AddComponent<MeshRenderer>();
            Renderer.sharedMaterial = material;
            Renderer.shadowCastingMode = ShadowCastingMode.Off;
            Renderer.receiveShadows = false;
            go.AddComponent<Owned>().Hold(mesh, material);
        }

        bool resting = true;
        float opening, closing, opening2, closing2;

        /// <summary>This frame's field: how far it is through an opening and a closing (0 to 1 each). Two that use it at once (the player's new ship beside the traffic) each keep their part of it open.</summary>
        public void Use(float opens, float closes)
        {
            if (opens <= 0f || closes >= 1f) return;
            if (opening <= 0f) { opening = opens; closing = closes; } else { opening2 = opens; closing2 = closes; }
        }

        /// <summary>Puts this frame's <see cref="Use"/> into the mesh and starts the next frame closed. Nothing is sent to the graphics card while it rests closed.</summary>
        public void Show()
        {
            var closed = opening <= 0f;
            if (!closed || !resting)
            {
                var n = 0;
                for (var i = 0; i < tiles.Count; i++)
                {
                    var o = closed ? 0f : Mathf.Max(HatchRipple.At(tiles[i].Rank, opening, closing), HatchRipple.At(tiles[i].Rank, opening2, closing2));
                    state[i] = o;
                    for (var k = 0; k < tiles[i].Corners.Length; k++) open[n++] = new Vector2(o, 0f);
                }
                mesh.SetUVs(2, open);
            }
            resting = closed;
            opening = closing = opening2 = closing2 = 0f;
        }

        /// <summary>The mesh and the material go with the object.</summary>
        sealed class Owned : MonoBehaviour
        {
            Object[] things;
            public void Hold(params Object[] all) => things = all;
            void OnDestroy() { if (things != null) foreach (var t in things) if (t) Scrap.Kill(t); }
        }
    }
}
