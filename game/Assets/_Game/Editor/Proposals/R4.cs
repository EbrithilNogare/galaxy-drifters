using System.Collections.Generic;
using System.IO;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Design proposals, round 4 (design/proposals.html): pictures only, drawn by the editor into out/unity/r4/&lt;topic&gt;/. Nothing here runs in the game: each variant changes the scene
    /// for one picture and puts it back. Run one topic with the editor (not -nographics), e.g. <c>Unity -batchmode -projectPath game -executeMethod GD.Proposals.R4.Light -quit</c>.</summary>
    public static class R4
    {
        public static void All() { Light(); Beam(); Stars(); Achievements(); }
        public static void Light() => Run(LightR4.Shots);
        public static void Beam() => Run(BeamR4.Shots);
        public static void Stars() => Run(StarsR4.Shots);
        public static void Achievements() => Run(AchR4.Shots);
        public static void Achievements3D() { AchR4.Only = "3d"; Run(AchR4.Shots); }

        static void Run(System.Action<GameRoot, Camera> shots)
        {
            ShaderUtil.allowAsyncCompilation = false;
            DataBake.Run();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            LookShot.Warm(cam);
            shots(root, cam);
        }

        /// <summary>out/unity/r4/&lt;topic&gt;/&lt;name&gt;.png (made if missing).</summary>
        public static string Out(string topic, string name)
        {
            var dir = Path.GetFullPath("../out/unity/r4/" + topic);
            Directory.CreateDirectory(dir);
            return dir + "/" + name;
        }

        /// <summary>The camera's picture at w × h into out/unity/r4/&lt;topic&gt;/&lt;name&gt;.png; rendered twice (the first frame after a material change can show stand-ins).</summary>
        public static void Render(Camera cam, int w, int h, string topic, string name)
        {
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var png = new Texture2D(w, h, TextureFormat.RGB24, false);
            png.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            File.WriteAllBytes(Out(topic, name + ".png"), png.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(png);
            rt.Release();
            Debug.Log("R4: " + topic + "/" + name);
        }

        /// <summary>Moves out/unity/&lt;name&gt;.png (a HudShot picture) into the topic's folder.</summary>
        public static void Keep(string from, string topic, string name)
        {
            var src = Path.GetFullPath("../out/unity/" + from + ".png");
            var dst = Out(topic, name + ".png");
            if (File.Exists(dst)) File.Delete(dst);
            if (File.Exists(src)) File.Move(src, dst);
            var corner = Path.GetFullPath("../out/unity/" + from + "-corner.png");
            if (File.Exists(corner)) File.Delete(corner);
            Debug.Log("R4: " + topic + "/" + name);
        }

        public static Shader Shader(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Editor/Proposals/Shaders/" + name + ".shader");
            if (!s) Debug.LogError("R4: no shader " + name);
            return s;
        }

        /// <summary>Every mesh renderer of the models in the world that is lit (not our own GD/ effect shaders, not the GUI).</summary>
        public static List<MeshRenderer> Lit()
        {
            var list = new List<MeshRenderer>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.gameObject.layer == 5) continue;
                var f = r.GetComponent<MeshFilter>();
                if (!f || !f.sharedMesh) continue;
                var m = r.sharedMaterial;
                if (!m || !m.shader || m.shader.name.StartsWith("GD/") || m.shader.name.StartsWith("Hidden/")) continue;
                list.Add(r);
            }
            return list;
        }

        /// <summary>Gives every renderer its own copy of its materials (so a picture may change them without touching the assets); returns how to put the originals back.</summary>
        public static System.Action Own(IEnumerable<Renderer> renderers, System.Action<Material> change)
        {
            var back = new List<(Renderer, Material[])>();
            var copies = new Dictionary<Material, Material>();
            foreach (var r in renderers)
            {
                var old = r.sharedMaterials;
                back.Add((r, old));
                var now = new Material[old.Length];
                for (var i = 0; i < old.Length; i++)
                {
                    if (!old[i]) continue;
                    if (!copies.TryGetValue(old[i], out var c)) { c = new Material(old[i]) { name = old[i].name }; change(c); copies[old[i]] = c; }
                    now[i] = c;
                }
                r.sharedMaterials = now;
            }
            return () => { foreach (var (r, m) in back) if (r) r.sharedMaterials = m; foreach (var c in copies.Values) Object.DestroyImmediate(c); };
        }

        /// <summary>A second drawing of every renderer with <paramref name="material"/> (an overlay pass: rim, shade, outline); <paramref name="perRenderer"/> may set it up per mesh. Returns how to remove them.</summary>
        public static System.Action Overlay(IEnumerable<MeshRenderer> renderers, Material material, System.Func<MeshRenderer, Mesh, Mesh> meshOf = null, System.Action<MeshRenderer, MaterialPropertyBlock> perRenderer = null)
        {
            var made = new List<Object>();
            foreach (var r in renderers)
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var go = new GameObject("R4 overlay");
                go.layer = r.gameObject.layer;
                go.transform.SetParent(r.transform, false);
                var m = meshOf != null ? meshOf(r, mesh) : mesh;
                if (m != mesh) made.Add(m);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var o = go.AddComponent<MeshRenderer>();
                var mats = new Material[m.subMeshCount];
                for (var i = 0; i < mats.Length; i++) mats[i] = material;
                o.sharedMaterials = mats;
                o.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (perRenderer != null) { var b = new MaterialPropertyBlock(); perRenderer(r, b); o.SetPropertyBlock(b); }
                made.Add(go);
            }
            return () => { foreach (var o in made) if (o) Object.DestroyImmediate(o); };
        }

        /// <summary>A copy of <paramref name="mesh"/> whose normals are averaged over every vertex at the same place (an outline pushed along them has no gaps at hard edges).</summary>
        public static Mesh Smooth(Mesh mesh)
        {
            var m = Object.Instantiate(mesh);
            var v = m.vertices;
            var n = m.normals;
            if (n == null || n.Length != v.Length) { m.RecalculateNormals(); n = m.normals; }
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
            for (var i = 0; i < v.Length; i++) { var k = Key(v[i]); sum[k] = (sum.TryGetValue(k, out var s) ? s : Vector3.zero) + n[i]; }
            var outN = new Vector3[v.Length];
            for (var i = 0; i < v.Length; i++) outN[i] = sum[Key(v[i])].normalized;
            m.normals = outN;
            return m;
        }
    }
}
