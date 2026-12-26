using System;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>A black hole drawn by the GD/Hole shader: a square on the plane, and the table of the light's bent paths it looks up (<see cref="Paths"/>), worked out once for all holes.</summary>
    public static class HoleDisc
    {
        /// <summary>The backdrop model of data/systems.json that is drawn this way.</summary>
        public const string Model = "hole_black";

        const int Aims = 256, Turns = 256, Fine = 8;
        /// <summary>Lengths in Schwarzschild radii: the square's half side, the disc's rim, the aim at which light circles the hole.</summary>
        const float Reach = 10.5f, Outer = 9f;
        public const float Critical = 2.598076f;
        const float Widest = Reach * 1.42f;   // the square's corner

        static Texture2D paths;

        /// <summary>A hole whose glowing disc is <paramref name="size"/> wide, lying under <paramref name="parent"/>.</summary>
        public static GameObject Create(Transform parent, float size)
        {
            var shader = Resources.Load<Shader>("Hole");
            if (!shader) { Debug.LogError("Sol: Hole shader missing"); return null; }
            var go = new GameObject("HoleDisc");
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = SunDisc.Square(size / 2f * Reach / Outer);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(shader) { name = "Hole" };
            if (!paths) paths = Paint(Paths());
            r.sharedMaterial.SetTexture("_Paths", paths);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.AddComponent<HoleLens>().Radius = size / 2f * Ring;
            return go;
        }

        /// <summary>The ring where the sky behind the hole piles up, in disc radii.</summary>
        const float Ring = 0.55f;

        /// <summary>The aim (how far off the middle a ray would pass if it went straight) of a column of the table, finest round <see cref="Critical"/>: the shader turns this formula round.</summary>
        public static float Aim(float x)
        {
            var side = 2f * x - 1f;
            var part = Mathf.Pow(Mathf.Abs(side), 2.5f);
            return side < 0f ? Critical - part * Critical : Critical + part * (Widest - Critical);
        }

        /// <summary>For each aim (across) and each turn round the hole from 0 to 3 pi (up): 1 over the light's distance from the hole. Solves u'' = 1.5 u^2 - u, the path of light round a hole of radius 1;
        /// 1 once it has fallen in, 0 once it has left again.</summary>
        public static float[] Paths()
        {
            var table = new float[Aims * Turns];
            var step = 3.0 * Math.PI / (Turns - 1) / Fine;
            for (int a = 0; a < Aims; a++)
            {
                double u = 0.0, w = 1.0 / Math.Max(1e-3, Aim((a + .5f) / Aims));
                var state = 0;   // 1: fallen in, -1: gone
                for (int t = 0; t < Turns; t++)
                {
                    table[t * Aims + a] = state > 0 ? 1f : state < 0 ? 0f : (float)u;
                    for (int f = 0; f < Fine && state == 0; f++)
                    {
                        double k1 = w, l1 = 1.5 * u * u - u, u2 = u + step / 2 * k1, k2 = w + step / 2 * l1, l2 = 1.5 * u2 * u2 - u2;
                        double u3 = u + step / 2 * k2, k3 = w + step / 2 * l2, l3 = 1.5 * u3 * u3 - u3, u4 = u + step * k3, k4 = w + step * l3, l4 = 1.5 * u4 * u4 - u4;
                        u += step / 6 * (k1 + 2 * k2 + 2 * k3 + k4); w += step / 6 * (l1 + 2 * l2 + 2 * l3 + l4);
                        state = u >= 1.0 ? 1 : u <= 0.0 ? -1 : 0;
                    }
                }
            }
            return table;
        }

        static Texture2D Paint(float[] table)
        {
            var half = new ushort[table.Length];
            for (int i = 0; i < half.Length; i++) half[i] = Mathf.FloatToHalf(table[i]);
            var t = new Texture2D(Aims, Turns, TextureFormat.RHalf, false, true) { name = "Paths of light", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixelData(half, 0); t.Apply(false, true);
            return t;
        }
    }
}
