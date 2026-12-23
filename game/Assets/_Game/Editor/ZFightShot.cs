using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using GD.Core.Sim;
using GD.Core.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GD.EditorTools
{
    /// <summary>The picture test for surfaces that fight for the same depth (docs/design/06-art-style.md → Check a model): a model put together as the game does (library parts, thrusters, guns, detail layer, finish) is drawn
    /// by copies of the game's cameras (<see cref="ZFightRigs"/>), then again after tiny moves; a pixel that changes together with its neighbours flips. <c>node tools/unity.js zfight [ids]</c> → out/unity/zfight.json
    /// and, per model that flips, zfight-&lt;id&gt;-&lt;camera&gt;.png: left the model with the flips in magenta, right its worst spot four times bigger in three of the pictures and marked.
    /// A spot in the json is a part and a place in the model's own Blender cells, as art/check_model.py writes them.
    /// It first proves itself: a plate lying in another must flip, one well above it must not. It draws with OpenGL (-force-glcore), whose 24-bit depth with the near plane at 0 is the web build's; the editor's own
    /// d3d12 has float depth with the near plane at 1, which is far finer in flight and hides gaps the web shows fighting. It cannot show a phone's 16-bit depth, nor faces that fight in one colour. A long edge that lies exactly on a row of pixels can still count (up to about 160 pixels): look at the picture; the gate is art/zfight.py.</summary>
    public static class ZFightShot
    {
        const int W = 1280, H = 960, Moves = 6, Square = 48;

        static bool Stage(ZFightRigs.Rig rig) => rig.World.x > 1000f;
        /// <summary>Fewer flipping pixels than this are outlines (measured on plates with a wide gap: 15, on the stage 45).</summary>
        static int Least(ZFightRigs.Rig rig) => Stage(rig) ? 150 : 40;

        public static void Run()
        {
            Open();
            var log = new StringBuilder($"{{ \"device\": \"{SystemInfo.graphicsDeviceType}\", \"reversedDepth\": {(SystemInfo.usesReversedZBuffer ? "true" : "false")}, \"found\": [\n");
            if (!Proven()) { EditorApplication.Exit(1); return; }
            var asked = Environment.GetEnvironmentVariable("GD_MODELS");
            var ids = string.IsNullOrEmpty(asked) || asked == "all" ? All() : asked.Split(',').ToList();
            var lines = new List<string>();
            foreach (var id in ids)
            {
                var body = ZFightRigs.Body(id);
                if (!body) { Debug.LogError("ZFightShot: no model " + id); continue; }
                Draw(body, ZFightRigs.For(id, body).First(), 0);   // thrown away: a model's very first picture has no reflections yet, and would count as a flip
                foreach (var rig in ZFightRigs.For(id, body))
                {
                    var n = Flips(body, rig, $"zfight-{id.Replace(':', '-')}-{rig.Name}", out var spots);
                    if (n >= Least(rig)) lines.Add($"  {{ \"model\": \"{id}\", \"camera\": \"{rig.Name}\", \"pixels\": {n}, \"spots\": [{spots}] }}");
                }
                Object.DestroyImmediate(body);
            }
            File.WriteAllText(Path.GetFullPath("../out/unity/zfight.json"), log + string.Join(",\n", lines) + "\n] }\n");
            Debug.Log($"ZFIGHT {ids.Count} models, {lines.Count} pictures that flip");
        }

        /// <summary>The smallest gap each camera of the game keeps apart (out/unity/zfight-gaps.txt): a small plate over a big one, nearer and nearer, until the lower shows through. art/zfight.py's gaps are held against it.</summary>
        public static void Gaps()
        {
            Open();
            var text = new StringBuilder($"{SystemInfo.graphicsDeviceType}, reversed depth {SystemInfo.usesReversedZBuffer}\n");
            foreach (var radius in new[] { 3f, 8f, 60f })
                foreach (var rig in ZFightRigs.Every(radius))
                    foreach (var corner in new[] { false, true })
                    {
                        text.Append(string.Format(CultureInfo.InvariantCulture, "{0,-11} radius {1,2} distance {2,5:0.0} {3} fights up to:", rig.Name, radius, rig.Distance, corner ? "corner" : "middle"));
                        var back = new Vector3(-rig.Forward.x, 0f, -rig.Forward.z).normalized;
                        foreach (var (name, up) in new[] { ("roof", new Vector3(0f, -Mathf.Sign(rig.Forward.y), 0f)), ("slope", new Vector3(back.x, -Mathf.Sign(rig.Forward.y), back.z).normalized), ("wall", back) })
                        {
                            var worst = 0f;
                            for (var gap = .0002f; gap < .03f; gap *= 1.2f) if (Through(rig, corner ? Mathf.Min(radius, rig.Distance * .06f) : radius, gap, up, corner) > 3) worst = gap;
                            text.Append(string.Format(CultureInfo.InvariantCulture, " {0} {1:0.0000}", name, worst));
                        }
                        text.AppendLine();
                    }
            File.WriteAllText(Path.GetFullPath("../out/unity/zfight-gaps.txt"), text.ToString());
            Debug.Log(text);
        }

        static void Open()
        {
            ShaderUtil.allowAsyncCompilation = false;   // else the first picture shows the stand-in shader
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WorldLook.Apply(LightTuning.Of(ModelSetups.Data()));
            Debug.Log($"ZFightShot: {SystemInfo.graphicsDeviceType}, reversed depth {SystemInfo.usesReversedZBuffer}");
        }

        /// <summary>Every model of the game's folder, and each deck of a ship.</summary>
        static List<string> All()
        {
            var ids = new List<string>();
            foreach (var path in Directory.GetFiles(ModelSetups.ModelsFolder, "*.glb", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
            {
                var id = Path.GetFileNameWithoutExtension(path);
                if (id.EndsWith("parts", StringComparison.Ordinal)) continue;
                ids.Add(id);
                for (var d = 0; d < ModelParts.Decks(ModelSetups.Load(id)); d++) ids.Add(id + ":" + d);
            }
            return ids;
        }

        /// <summary>The planted faults: without them a run that finds nothing would prove nothing.</summary>
        static bool Proven()
        {
            foreach (var rig in ZFightRigs.Every(8f))
            {
                int Of(float gap)
                {
                    var body = Plates(8f, gap, Quaternion.AngleAxis(37f, Vector3.right) * -rig.Forward);   // tilted: two planes square to the camera round to the same depth everywhere and never flicker
                    var n = Flips(body, rig, null, out _);
                    Object.DestroyImmediate(body);
                    return n;
                }
                int inside = Of(0f), above = Of(.1f);
                Debug.Log($"ZFIGHT planted, {rig.Name}: {inside} pixels flip in one plane, {above} with a gap of 0.1");
                if (inside >= Least(rig) && above < Least(rig)) continue;
                Debug.LogError($"ZFIGHT is blind or sees ghosts with {rig.Name}");
                return false;
            }
            return true;
        }

        /// <summary>A dark plate and a smaller bright one a gap over it, facing <paramref name="up"/>, turned so that no corner is a round number.</summary>
        static GameObject Plates(float radius, float gap, Vector3 up)
        {
            var root = new GameObject("plates");
            var turn = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, 17f, 0f);
            Plate(root, "low", radius * .7f, Vector3.zero, turn, new Color(.02f, .02f, .02f));
            Plate(root, "high", radius * .43f, turn * new Vector3(radius * .07f, gap, radius * .05f), turn * Quaternion.Euler(0f, 29f, 0f), Color.white);
            return root;
        }

        static void Plate(GameObject root, string name, float half, Vector3 at, Quaternion turn, Color colour)
        {
            var mesh = new Mesh { vertices = new[] { new Vector3(-half, 0, -half), new Vector3(-half, 0, half), new Vector3(half, 0, half), new Vector3(half, 0, -half) }.Select(v => at + turn * v).ToArray(), triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            mesh.RecalculateNormals();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var m = new Material(Shader.Find("GD/Model"));
            m.SetColor("baseColorFactor", Color.black); m.SetColor("emissiveFactor", colour);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>How many pixels of the upper plate show the lower one, over the moves (its edge is left out).</summary>
        static int Through(ZFightRigs.Rig rig, float radius, float gap, Vector3 up, bool corner)
        {
            if (corner)   // the model toward the top right of the picture, on the plane it stands on
            {
                var half = Mathf.Tan(rig.Fov * .5f * Mathf.Deg2Rad);
                var ray = Quaternion.LookRotation(rig.Forward) * new Vector3(half * W / H * .8f, half * .8f, 1f);
                var on = ray.y * rig.Forward.y > 0f ? Mathf.Min(1.5f, rig.Forward.y / ray.y) : 1.5f;
                rig.Look = (rig.Forward - ray * on) * rig.Distance;
            }
            var body = Plates(radius, gap, up);
            var n = 0;
            var alone = body.transform.Find("low").gameObject;
            for (var k = 0; k < Moves; k++)
            {
                alone.SetActive(false); var want = Draw(body, rig, k);
                alone.SetActive(true); var got = Draw(body, rig, k);
                for (var y = 2; y < H - 2; y++)
                    for (var x = 2; x < W - 2; x++)
                    {
                        var i = y * W + x;
                        if (got[i].g < 128 && want[i].g > 128 && want[i - 2].g > 128 && want[i + 2].g > 128 && want[i - 2 * W].g > 128 && want[i + 2 * W].g > 128) n++;
                    }
            }
            Object.DestroyImmediate(body);
            return n;
        }

        /// <summary>The pixels that change between the moves together with most of their neighbours: an outline that shifts by a hair changes single pixels in a line, two fighting surfaces a patch.</summary>
        static int Flips(GameObject body, ZFightRigs.Rig rig, string name, out string spots)
        {
            var shots = new List<Color32[]>();
            var changed = new bool[W * H];
            for (var k = 0; k <= Moves; k++)
            {
                shots.Add(Draw(body, rig, k));
                for (var i = 0; i < changed.Length; i++)
                    if (Mathf.Abs(shots[k][i].r - shots[0][i].r) + Mathf.Abs(shots[k][i].g - shots[0][i].g) + Mathf.Abs(shots[k][i].b - shots[0][i].b) > 24) changed[i] = true;
            }
            int n = 0, solid = 0;
            var marked = new Color32[W * H];
            var cells = new Dictionary<int, (int n, int x, int y)>();   // the flips by square of the picture: the fullest are the spots
            for (var y = 0; y < H; y++)
                for (var x = 0; x < W; x++)
                {
                    var i = y * W + x;
                    var near = 0;
                    if (changed[i] && x > 0 && y > 0 && x < W - 1 && y < H - 1)
                        for (var dy = -1; dy <= 1; dy++) for (var dx = -1; dx <= 1; dx++) if (changed[i + dy * W + dx]) near++;
                    var flips = near >= (Stage(rig) ? 9 : 6);   // on the stage thicker outlines are left out
                    marked[i] = flips ? new Color32(255, 0, 255, 255) : new Color32((byte)(shots[0][i].r / 2), (byte)(shots[0][i].g / 2), (byte)(shots[0][i].b / 2), 255);
                    if (!flips) continue;
                    n++;
                    if (near == 9) solid++;
                    var cell = y / Square * W + x / Square;
                    cells.TryGetValue(cell, out var c);
                    cells[cell] = (c.n + 1, c.n == 0 ? x : c.x, c.n == 0 ? y : c.y);
                }
            spots = "";
            if (solid < 5) return 0;   // lines only: a long level edge that lies on a row of pixels moves all at once
            if (n < Least(rig) || name == null) return n;
            var worst = cells.Values.OrderByDescending(c => c.n).Take(8).ToList();
            spots = string.Join(", ", worst.Select(c => ZFightRigs.Spot(body, Eye(rig, 0), rig, (c.x + .5f) / W, (c.y + .5f) / H, (float)W / H)).Where(t => t != null).Distinct().Select(t => $"\"{t}\""));
            var png = new Texture2D(W * 2, H, TextureFormat.RGBA32, false);
            png.SetPixels32(0, 0, W, H, marked);
            int left = Mathf.Clamp(worst[0].x - W / 16, 0, W - W / 8), low = Mathf.Clamp(worst[0].y - H / 16, 0, H - H / 8);
            var panels = new[] { shots[0], shots[1], shots[2], marked };
            for (var q = 0; q < 4; q++)
                for (var y = 0; y < H / 2; y++)
                    for (var x = 0; x < W / 2; x++)
                        png.SetPixel(W + q % 2 * (W / 2) + x, (1 - q / 2) * (H / 2) + y, x < 2 || y < 2 ? Color.gray : panels[q][(low + y / 4) * W + left + x / 4]);
            File.WriteAllBytes(Path.GetFullPath($"../out/unity/{name}.png"), png.EncodeToPNG());
            Object.DestroyImmediate(png);
            return n;
        }

        /// <summary>Where the camera stands and how it is turned in move <paramref name="k"/> (0: none): a two-hundredth of a pixel aside, and with the model a little further on in the world, as a ship that flies or a picture on another stage.</summary>
        static (Vector3 at, Quaternion turn, Vector3 place) Eye(ZFightRigs.Rig rig, int k)
        {
            var turn = Quaternion.LookRotation(rig.Forward, Mathf.Abs(rig.Forward.y) > .999f ? Vector3.forward : Vector3.up);
            var place = rig.World + new Vector3(.37f, 0f, .23f) * k;
            var pixel = 2f * rig.Distance * Mathf.Tan(rig.Fov * .5f * Mathf.Deg2Rad) / H;
            return (place + rig.Look - rig.Forward * rig.Distance + turn * new Vector3(k % 2 == 0 ? 1f : -1f, k % 3 - 1f, 0f) * (k == 0 ? 0f : pixel * .005f), turn, place);
        }

        /// <summary>The picture of move <paramref name="k"/>.</summary>
        static Color32[] Draw(GameObject body, ZFightRigs.Rig rig, int k)
        {
            var go = new GameObject("zfight camera");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x07, 0x08, 0x0b, 0xff);
            cam.fieldOfView = rig.Fov; cam.nearClipPlane = rig.Near; cam.farClipPlane = rig.Far; cam.aspect = (float)W / H;
            var (at, turn, place) = Eye(rig, k);
            go.transform.SetPositionAndRotation(at, turn);
            body.transform.position = place;
            var rt = new RenderTexture(W, H, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.D24_UNorm_S8_UInt) { antiAliasing = 1 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var png = new Texture2D(W, H, TextureFormat.RGBA32, false);
            png.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            var pixels = png.GetPixels32();
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(png); Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt);
            return pixels;
        }
    }
}
