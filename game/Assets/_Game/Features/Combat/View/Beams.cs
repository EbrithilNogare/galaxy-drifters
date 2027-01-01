using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The laser beams on screen (docs/design/04-combat-death.md → Weapons): one flat ribbon from each gun to the point it burns, a bright core in a soft glow (shader GD/BeamLine), flickering a little
    /// and swelling in from the gun when a burst starts. Pooled: a frame is <see cref="Begin"/>, a <see cref="Draw"/> for each beam that burns, <see cref="End"/> (what was not drawn is switched off), so nothing is
    /// made or thrown away once enough ribbons exist. Colours, widths and the flicker are data/beam.json (<see cref="BeamLook"/>).</summary>
    public sealed class Beams
    {
        static readonly int GlowId = Shader.PropertyToID("_Color"), CoreId = Shader.PropertyToID("_Core"), CoreWId = Shader.PropertyToID("_CoreW"), FlickerId = Shader.PropertyToID("_Flicker"), GrowId = Shader.PropertyToID("_Grow"), ZTestId = Shader.PropertyToID("_ZTest"), HornId = Shader.PropertyToID("_Horn"), ClockId = Shader.PropertyToID("_Clock");
        static readonly int ShapeId = Shader.PropertyToID("_Shape"), SizeId = Shader.PropertyToID("_Size");
        /// <summary>How much wider than a beam the sound of a horn is.</summary>
        const float HornWide = 3.4f;

        sealed class Piece { public Transform Body; public Material Material; public GameObject Go; }

        readonly Transform parent;
        readonly Shader shader;
        readonly BeamLook look;
        readonly Mesh quad;
        readonly List<Piece> pieces = new List<Piece>();
        readonly Color core;
        int used;

        /// <summary>Beams drawn in the last frame.</summary>
        public int Lit { get; private set; }

        public Beams(Transform parent, Shader shader, BeamLook look)
        {
            this.parent = parent; this.shader = shader; this.look = look;
            ColorUtility.TryParseHtmlString(look.Core, out core);
            quad = Quad();
        }

        /// <summary>A unit ribbon lying on the plane: x across (-0.5 to 0.5, uv -1 to 1), z along (-0.5 to 0.5, uv 0 to 1).</summary>
        static Mesh Quad()
        {
            var mesh = new Mesh { name = "Beam ribbon" };
            mesh.SetVertices(new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f) });
            mesh.SetUVs(0, new[] { new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-1f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Begin() => used = 0;

        /// <summary>One beam this frame, from <paramref name="from"/> to <paramref name="to"/>. <paramref name="now"/> is the Sim's time in seconds (the flicker), <paramref name="age"/> the seconds since
        /// the burst began (the swell), <paramref name="salt"/> keeps two beams from flickering in step. <paramref name="onTop"/>: drawn over every ship (the player's own beam), else hidden behind the hulls nearer the camera.
        /// <paramref name="horn"/>: no light but sound (the Umbra): arcs that run from the horn to the target and grow on the way. <paramref name="wide"/>: how many times as wide as a plain beam (a stronger shot). <paramref name="shape"/>: what it is drawn as.</summary>
        public void Draw(Vector3 from, Vector3 to, Color glow, float now, float age, int salt, bool onTop = false, bool horn = false, float wide = 1f, BeamShape shape = BeamShape.Line)
        {
            var d = to - from;
            var length = d.magnitude;
            if (length < 0.05f) return;
            var piece = used < pieces.Count ? pieces[used] : Make();
            used++;
            piece.Go.SetActive(true);
            piece.Body.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(d / length, Vector3.up));
            var swell = look.StartSeconds <= 0f ? 1f : Mathf.Clamp01(age / look.StartSeconds);
            piece.Body.localScale = new Vector3(look.GlowWidth * (0.55f + 0.45f * swell) * (horn ? HornWide : wide), 1f, length);
            var m = piece.Material;
            m.SetColor(GlowId, glow);
            m.SetColor(CoreId, Color.Lerp(glow, core, look.CoreShare));
            m.SetFloat(CoreWId, look.CoreWidth / look.GlowWidth);
            m.SetFloat(FlickerId, Flicker(now, salt));
            m.SetFloat(GrowId, Mathf.Max(0.02f, swell));
            m.SetFloat(HornId, horn ? length : 0f);
            m.SetFloat(ShapeId, (float)shape);
            m.SetVector(SizeId, new Vector4(piece.Body.localScale.x * .5f, length));
            m.SetFloat(ClockId, now);
            m.SetFloat(ZTestId, (float)(onTop ? CompareFunction.Always : CompareFunction.LessEqual));
        }

        /// <summary>A line of its own width this frame (an enemy's lance), over every ship: <paramref name="width"/> cells of glow, <paramref name="core"/> the share of it that is the hot middle (0: glow alone); <paramref name="light"/> how bright, 0 to 1.</summary>
        public void Line(Vector3 from, Vector3 to, Color glow, float width, float core, float light)
        {
            var d = to - from;
            var length = d.magnitude;
            if (length < 0.05f || light <= 0f) return;
            var piece = used < pieces.Count ? pieces[used] : Make();
            used++;
            piece.Go.SetActive(true);
            piece.Body.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(d / length, Vector3.up));
            piece.Body.localScale = new Vector3(width, 1f, length);
            var m = piece.Material;
            m.SetColor(GlowId, glow);
            m.SetColor(CoreId, core > 0f ? Color.Lerp(glow, this.core, look.CoreShare) : Color.black);
            m.SetFloat(CoreWId, Mathf.Max(core, 0.01f));
            m.SetFloat(FlickerId, light);
            m.SetFloat(GrowId, 2f);
            m.SetFloat(HornId, 0f);
            m.SetFloat(ShapeId, 0f);
            m.SetFloat(ZTestId, (float)CompareFunction.Always);
        }

        /// <summary>Brightness 1 minus up to the flicker depth, from two slow sines of the Sim's time at the data's frequency (never a random number: a picture at a tick is always the same).</summary>
        public float Flicker(float now, int salt)
        {
            var t = now * look.FlickerHz;
            var wave = 0.5f + 0.5f * Mathf.Sin(t * 6.2832f + salt * 1.7f) * (0.65f + 0.35f * Mathf.Sin(t * 8.6f + salt));
            return 1f - look.FlickerDepth * Mathf.Clamp01(wave);
        }

        public void End()
        {
            for (int i = used; i < pieces.Count; i++) pieces[i].Go.SetActive(false);
            Lit = used;
        }

        Piece Make()
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = go.AddComponent<MeshRenderer>();
            var material = new Material(shader) { name = "Beam" };
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var piece = new Piece { Body = go.transform, Material = material, Go = go };
            pieces.Add(piece);
            return piece;
        }

        public void Clear()
        {
            foreach (var p in pieces) { ModelTint.Remove(p.Go); ModelTint.Remove(p.Material); }
            pieces.Clear();
            ModelTint.Remove(quad);
            used = Lit = 0;
        }
    }
}
