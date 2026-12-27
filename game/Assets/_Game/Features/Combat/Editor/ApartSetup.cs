using System.Collections.Generic;
using System.IO;
using System.Linq;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.Editor
{
    /// <summary>Cuts the ships that cannot be killed into their pieces and writes them down (Resources/ApartModels.asset with one mesh each, read by <see cref="Apart"/>): an imported mesh cannot be read in a build, so it is done here, once. A model is split at the planes between the middles of its pieces, which are
    /// spread over its hull so that each piece gets about as much of it; threads of growth are laid from piece to piece across every break. All its materials become numbers in one mesh. Run again when such a model or its materials change:
    /// <c>node tools/unity.js run GD.Features.Combat.Editor.ApartSetup.Run</c> (an editmode test fails when a ship is missing).</summary>
    public static class ApartSetup
    {
        public const string Asset = "Assets/_Game/Features/Combat/View/Resources/ApartModels.asset";
        /// <summary>The models and into how many pieces each is cut.</summary>
        public static readonly (string Id, int Pieces)[] Wanted = { ("hush_scout", 5), ("hush_worker", 6) };
        const int Threads = 7, Links = 5;   // threads between two pieces that touch, and the links of each

        struct Corner { public Vector3 At; public Vector4 Baked; }

        sealed class Cut
        {
            public readonly List<Vector3> At = new List<Vector3>(), Face = new List<Vector3>();
            public readonly List<Color32> Baked = new List<Color32>();
            public readonly List<Vector4> Place = new List<Vector4>(), Other = new List<Vector4>();
            public readonly List<int> Index = new List<int>();
            /// <summary>Where the breaks between two pieces run: a corner of a cut edge, for the threads.</summary>
            public readonly Dictionary<(int, int), List<Vector3>> Breaks = new Dictionary<(int, int), List<Vector3>>();
        }

        public static void Run()
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartModels>(Asset);
            if (!set) { set = ScriptableObject.CreateInstance<ApartModels>(); AssetDatabase.CreateAsset(set, Asset); }
            var old = AssetDatabase.LoadAllAssetsAtPath(Asset).OfType<Mesh>().ToDictionary(m => m.name);
            var entries = new List<ApartModels.Entry>();
            foreach (var (id, pieces) in Wanted)
            {
                var model = ModelSetups.Load(id);
                if (!model) { Debug.LogError($"ApartSetup: no model {id}"); continue; }
                if (!old.TryGetValue(id, out var mesh)) { mesh = new Mesh { name = id }; AssetDatabase.AddObjectToAsset(mesh, set); }
                entries.Add(Make(id, model, pieces, mesh));
                EditorUtility.SetDirty(mesh);
            }
            set.models = entries.ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"ApartSetup: {entries.Count} model(s), {new FileInfo(Asset).Length / 1024} KB → {Asset}");
        }

        static ApartModels.Entry Make(string id, GameObject model, int pieces, Mesh into)
        {
            var body = Object.Instantiate(model);
            try
            {
                var box = ModelParts.BoundsOf(body);
                var size = Mathf.Max(box.size.x, box.size.z);
                var paints = new List<Material>();
                var faces = new List<(Corner[] c, int paint)>();
                foreach (var r in body.GetComponentsInChildren<MeshRenderer>())
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var points = mesh.vertices; var baked = mesh.colors;
                    var to = Matrix4x4.Scale(Vector3.one / size) * Matrix4x4.Translate(-box.center) * r.localToWorldMatrix;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        var own = r.sharedMaterials[s];
                        var paint = paints.IndexOf(own);
                        if (paint < 0) { paint = paints.Count; paints.Add(own); }
                        var index = mesh.GetTriangles(s);
                        for (int i = 0; i < index.Length; i += 3)
                            faces.Add((Enumerable.Range(0, 3).Select(k => new Corner { At = to.MultiplyPoint3x4(points[index[i + k]]), Baked = baked.Length > 0 ? (Vector4)baked[index[i + k]] : Vector4.one }).ToArray(), paint));
                    }
                }
                if (paints.Count > ApartModels.MostPaints) throw new System.InvalidOperationException($"{id} has {paints.Count} materials, the shader holds {ApartModels.MostPaints}");
                var hearts = Hearts(faces.Select(f => f.c).ToList(), pieces);
                var cut = new Cut();
                foreach (var (c, paint) in faces) for (int k = 0; k < pieces; k++) Piece(cut, c, paint, k, hearts);
                Bind(cut);
                Write(cut, into);
                return new ApartModels.Entry
                {
                    id = id, mesh = into, middle = box.center, size = size, hearts = hearts.Select(h => (Vector4)h).ToArray(),
                    paints = paints.Select(m => { var f = WorldLook.Finished(m) ?? m; var b = f.GetColor("baseColorFactor").linear; return new Vector4(b.r, b.g, b.b, f.GetFloat("metallicFactor")); }).ToArray(),
                    glows = paints.Select(m => { var f = WorldLook.Finished(m) ?? m; var g = f.HasProperty("emissiveFactor") ? f.GetColor("emissiveFactor").linear : Color.black; return new Vector4(g.r, g.g, g.b, 0f); }).ToArray(),
                };
            }
            finally { Object.DestroyImmediate(body); }
        }

        /// <summary>The middles of the pieces: far from each other at first, then moved a few times to the middle of the hull that is nearest to each. The same every time.</summary>
        static Vector3[] Hearts(List<Corner[]> faces, int pieces)
        {
            var spots = faces.Select(c => ((c[0].At + c[1].At + c[2].At) / 3f, Vector3.Cross(c[1].At - c[0].At, c[2].At - c[0].At).magnitude + 1e-6f)).ToList();
            static Vector3 Flat(Vector3 p) => new Vector3(p.x, p.y * .4f, p.z);   // cut from above, not into slices
            var hearts = new List<Vector3> { spots.OrderByDescending(s => s.Item1.sqrMagnitude).First().Item1 };
            while (hearts.Count < pieces) hearts.Add(spots.OrderByDescending(s => hearts.Min(h => (Flat(h) - Flat(s.Item1)).sqrMagnitude)).First().Item1);
            for (int round = 0; round < 6; round++)
            {
                var sum = new Vector3[pieces]; var weight = new float[pieces];
                foreach (var (at, area) in spots)
                {
                    var best = 0;
                    for (int k = 1; k < pieces; k++) if ((hearts[k] - at).sqrMagnitude < (hearts[best] - at).sqrMagnitude) best = k;
                    sum[best] += at * area; weight[best] += area;
                }
                for (int k = 0; k < pieces; k++) if (weight[k] > 0f) hearts[k] = sum[k] / weight[k];
            }
            return hearts.ToArray();
        }

        /// <summary>The part of a face that belongs to piece k: cut at the plane halfway to each other middle.</summary>
        static void Piece(Cut cut, Corner[] face, int paint, int k, Vector3[] hearts)
        {
            var left = new List<Corner>(face);
            for (int j = 0; j < hearts.Length && left.Count >= 3; j++)
            {
                if (j == k) continue;
                var way = hearts[j] - hearts[k];
                var middle = (hearts[j] + hearts[k]) * .5f;
                float Off(Corner c) => Vector3.Dot(c.At - middle, way);
                var kept = new List<Corner>();
                for (int i = 0; i < left.Count; i++)
                {
                    Corner a = left[i], b = left[(i + 1) % left.Count];
                    float da = Off(a), db = Off(b);
                    if (da <= 0f) kept.Add(a);
                    if (da <= 0f == db <= 0f) continue;
                    var t = da / (da - db);
                    var on = new Corner { At = Vector3.Lerp(a.At, b.At, t), Baked = Vector4.Lerp(a.Baked, b.Baked, t) };
                    kept.Add(on);
                    if (k < j) { if (!cut.Breaks.TryGetValue((k, j), out var list)) cut.Breaks[(k, j)] = list = new List<Vector3>(); list.Add(on.At); }
                }
                left = kept;
            }
            if (left.Count < 3) return;
            var first = cut.At.Count;
            var normal = Vector3.Cross(face[1].At - face[0].At, face[2].At - face[0].At).normalized;
            foreach (var c in left)
            {
                cut.At.Add(c.At); cut.Face.Add(normal); cut.Baked.Add((Color)c.Baked); cut.Place.Add(new Vector4(k, k, 0f, 0f)); cut.Other.Add(new Vector4(0f, 0f, 0f, paint));
            }
            for (int i = 2; i < left.Count; i++) { cut.Index.Add(first); cut.Index.Add(first + i - 1); cut.Index.Add(first + i); }
        }

        /// <summary>Threads across each break: both ends begin near one place of it, each a little inside its own piece.</summary>
        static void Bind(Cut cut)
        {
            var random = new System.Random(416);
            float Some(float to) => ((float)random.NextDouble() - .5f) * to;
            foreach (var pair in cut.Breaks.OrderBy(p => p.Key.Item1 * 100 + p.Key.Item2))
            {
                var places = pair.Value;
                if (places.Count < 6) continue;   // they touch in a corner only
                for (int n = 0; n < Threads; n++)
                {
                    Vector3 a = places[random.Next(places.Count)], b = places[random.Next(places.Count)];
                    if ((a - b).magnitude > .22f) b = a + new Vector3(Some(.1f), Some(.04f), Some(.1f));
                    var first = cut.At.Count;
                    var way = Some(20f);
                    for (int i = 0; i <= Links; i++)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            cut.At.Add(a); cut.Face.Add(Vector3.up); cut.Baked.Add(new Color32(255, 255, 255, 255));
                            cut.Place.Add(new Vector4(pair.Key.Item1, pair.Key.Item2, i / (float)Links, side * (.6f + .8f * (n % 3) / 2f)));
                            cut.Other.Add(new Vector4(b.x, b.y, b.z, way));
                        }
                    for (int i = 0; i < Links; i++) { var v = first + i * 2; cut.Index.AddRange(new[] { v, v + 1, v + 2, v + 1, v + 3, v + 2 }); }
                }
            }
        }

        static void Write(Cut cut, Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = cut.At.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(cut.At); mesh.SetNormals(cut.Face); mesh.SetColors(cut.Baked); mesh.SetUVs(0, cut.Place); mesh.SetUVs(1, cut.Other);
            mesh.SetTriangles(cut.Index, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2.4f);   // the pieces drift out of the hull's own box
            mesh.UploadMeshData(false);
        }
    }
}
