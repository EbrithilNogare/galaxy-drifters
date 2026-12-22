using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lairs.Sim;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>The dark storm round a boss: two flat sheets of one shader (GD/LairStorm), the dark far under everything, which takes the stars away, and a thin smoke just under the ships, so the two slide against each other as you fly and every ship stays
    /// clear on top. Its lit lip stands at the storm's true edge (<see cref="Lair.Storm"/>, seen at the player's ship). It creeps inward, and a slow beat runs down its veins to the middle. Shown only while there is a storm, and clearing for
    /// <see cref="LairLook.StormFade"/> seconds after its boss died. Two draw calls, one small cloud picture made once; nothing is allocated while it is drawn.</summary>
    public sealed class LairStorm
    {
        const int Side = 128;
        static readonly int NoiseId = Shader.PropertyToID("_Noise"), DarkId = Shader.PropertyToID("_Dark"), BodyId = Shader.PropertyToID("_Body"), EdgeId = Shader.PropertyToID("_Edge"), VeinId = Shader.PropertyToID("_Vein"),
            VeilId = Shader.PropertyToID("_Veil"), DriftId = Shader.PropertyToID("_Drift"), BeatId = Shader.PropertyToID("_Beat"), FadeId = Shader.PropertyToID("_Fade"), DepthId = Shader.PropertyToID("_Depth");

        readonly Transform root;
        readonly MeshRenderer[] sheets = new MeshRenderer[2];
        readonly Material[] materials = new Material[2];
        readonly LairLook look;
        readonly float ship;
        readonly Mesh square;
        readonly Texture2D noise;
        float radius, clearing = -1f;

        /// <summary>How much of the storm is there: 1 a storm, 0 none, between while it clears (the tests).</summary>
        public float Strength { get; private set; }
        public Material Under => materials[0];

        public LairStorm(Transform parent, Shader shader, LairLook look, float ship)
        {
            this.look = look; this.ship = ship;
            root = new GameObject("Storm").transform;
            root.SetParent(parent, false);
            square = LairPlace.Square("Storm", 1.12f);
            noise = Clouds();
            for (int i = 0; i < 2; i++)
            {
                var m = materials[i] = new Material(shader) { name = i == 0 ? "Storm dark" : "Storm veil" };
                m.SetTexture(NoiseId, noise); m.SetFloat(VeilId, i); m.SetFloat(DepthId, 1 - i); m.renderQueue = shader.renderQueue + i;   // the veil over the dark
                m.SetColor(DarkId, LairPlace.Hex(look.StormDark)); m.SetColor(BodyId, LairPlace.Hex(look.StormBody)); m.SetColor(EdgeId, LairPlace.Hex(look.StormEdge)); m.SetColor(VeinId, LairPlace.Hex(look.StormVein));
                sheets[i] = LairPlace.Sheet(m.name, root, square, m);
            }
            root.gameObject.SetActive(false);
        }

        public void Draw(in Lair l, float now)
        {
            if (l.Storm > 0f) { radius = l.Storm; clearing = -1f; Strength = 1f; }
            else if (Strength > 0f)
            {
                if (clearing < 0f) clearing = now;
                Strength = 1f - Mathf.Clamp01((now - clearing) / Simulation.TickRate / Mathf.Max(look.StormFade, 1e-3f));
            }
            if (Strength <= 0f) { Hide(); return; }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            var seconds = now / Simulation.TickRate;
            for (int i = 0; i < 2; i++)
            {
                var t = sheets[i].transform;
                t.position = LairPlace.Under(l.At, i == 0 ? -look.StormDeep : look.StormVeil, ship);
                t.localScale = new Vector3(radius, 1f, radius);
                materials[i].SetFloat(DriftId, Mathf.Repeat(seconds * look.StormDrift / radius * (i == 0 ? 1f : 1.7f), 100f));
                materials[i].SetFloat(BeatId, Mathf.Repeat(seconds / look.StormBeat, 1f));
                materials[i].SetFloat(FadeId, Strength * Strength);
            }
        }

        /// <summary>Not drawn (far away, or no storm).</summary>
        public void Hide()
        {
            if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        /// <summary>Two clouds that tile, soft in red and fine in green: sums of value noise on lattices that wrap.</summary>
        static Texture2D Clouds()
        {
            var tex = new Texture2D(Side, Side, TextureFormat.RGBA32, false, true) { name = "Storm clouds", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[Side * Side];
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < Side; x++)
                {
                    float u = x / (float)Side, v = y / (float)Side;
                    pixels[y * Side + x] = new Color32(Byte(Layers(u, v, 4, 4, 1)), Byte(Layers(u, v, 8, 3, 7)), 0, 255);
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        static byte Byte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt((v - 0.5f) * 1.9f * 255f + 127.5f), 0, 255);   // spread: a sum of noises crowds round the middle

        static float Layers(float u, float v, int cells, int count, uint seed)
        {
            float sum = 0f, weight = 0f, w = 1f;
            for (int k = 0; k < count; k++, cells *= 2, w *= 0.5f) { sum += w * Value(u * cells, v * cells, cells, seed + (uint)k); weight += w; }
            return sum / weight;
        }

        static float Value(float x, float y, int cells, uint seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float At(int i, int j)
            {
                uint h = (uint)(i % cells) * 374761393u + (uint)(j % cells) * 668265263u + seed * 2654435761u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
            return Mathf.Lerp(Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), fx), Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy);
        }

        public void Destroy()
        {
            if (root) ModelTint.Remove(root.gameObject);
            foreach (var m in materials) ModelTint.Remove(m);
            ModelTint.Remove(square); ModelTint.Remove(noise);
        }
    }
}
