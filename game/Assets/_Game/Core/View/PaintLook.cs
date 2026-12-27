using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The painted light as the shaders read it (Art/Shaders/GDPaint.hlsl): <see cref="WorldLook"/> hands over data/light.json → paint once, this sets it as global shader numbers, so a frame costs nothing here.
    /// The star of the system the player is in tints it (<see cref="Star"/>), on every screen. The brush is one small picture made when the game starts; the material pictures (art/matpics.py) are unpacked then.</summary>
    public static class PaintLook
    {
        const int BrushSize = 256;   // over 8 cells (GDBrushAt)
        public const string PicturesFile = "MaterialPictures";   // Resources: a grey JPEG, one square above the other, the first of the data at the bottom
        static readonly int BrushId = Shader.PropertyToID("_GDBrush"), DimId = Shader.PropertyToID("_GDDim"), PicturesId = Shader.PropertyToID("_GDPictures"), PictureId = Shader.PropertyToID("_GDPicture"), CratersId = Shader.PropertyToID("_GDCraters");

        static PaintTuning paint;
        static Color star = Color.white;
        static Texture2D brush;
        static Texture2DArray pictures;

        public static void Apply(PaintTuning p)
        {
            paint = p;
            Set("_GDKeyDir", Way(p.From)); Set("_GDRimDir", Way(p.RimFrom));
            Set("_GDMid", Linear(p.Middle)); Set("_GDShadow", Linear(p.Shadow)); Set("_GDDeep", Linear(p.Deep));
            Set("_GDAir", Linear(p.Air) * p.AirGain);
            Set("_GDGrain", new Vector4(p.Brush, p.Drift, p.Chips, p.Height));
            Set("_GDLine", new Vector4(p.EdgeWidth, p.EdgeGain, p.Calm, p.Glow));
            Set("_GDGloss", new Vector4(p.ShinePaint, p.ShineMetal, p.ShineOwn));
            if (!brush) brush = Brush();
            Shader.SetGlobalTexture(BrushId, brush);
            var each = new Vector4[PaintTuning.MostPictures];
            for (var i = 0; i < p.Pictures.Length; i++) each[i] = new Vector4(1f / p.Pictures[i].Tile, p.Pictures[i].Gain, p.Pictures[i].Shine, p.Pictures[i].Cells > 0 ? 2f : p.Pictures[i].Lines > 0 ? 1f : 0f);
            Shader.SetGlobalVectorArray(PictureId, each);
            foreach (var picture in p.Pictures)
                if (picture.Cells > 0) { var frame = Linear(picture.FrameColour); frame.w = picture.Frame; Set("_GDFrame", frame); }
            Shader.SetGlobalVectorArray(CratersId, PlanetLook.Craters());
            if (!pictures) pictures = Unpack(p.Pictures.Length);
            Shader.SetGlobalTexture(PicturesId, pictures);
            Dim(1f, 1f);
            Star(star);
        }

        /// <summary>The look of that planet's model (<see cref="PlanetLook"/>), or null.</summary>
        internal static PlanetTuning Planet(string model) => paint == null ? null : PlanetTuning.Of(paint.Planets, model);

        /// <summary>The system's star has this colour: the key light, the shine and the edges take a little of it, the rim a little more, at the same brightness; the shadows none.</summary>
        public static void Star(Color colour)
        {
            star = colour;
            if (paint == null) return;
            var key = Tint(colour, paint.Star * paint.StarKey);
            Set("_GDKey", Vector4.Scale(Linear(paint.Key) * paint.KeyGain, key));
            Set("_GDSpec", Vector4.Scale(Linear(paint.Shine), key));
            Set("_GDEdge", Vector4.Scale(Linear(paint.Edge), key));
            Set("_GDRim", Vector4.Scale(Linear(paint.Rim) * paint.RimGain, Tint(colour, paint.Star * paint.StarRim)));
        }

        /// <summary>The light of a menu's room in place of the star's (<see cref="Showroom"/>), until <see cref="Unstage"/>.</summary>
        internal static void Stage(StageTuning s, StageRoom room, Vector3 toLamp, Vector3 toRim)
        {
            Set("_GDKeyDir", toLamp); Set("_GDRimDir", toRim);
            Set("_GDKey", Linear(s.Key) * room.KeyGain); Set("_GDRim", Linear(s.Rim) * s.RimGain);
        }

        internal static void Unstage()
        {
            if (paint == null) return;
            Set("_GDKeyDir", Way(paint.From)); Set("_GDRimDir", Way(paint.RimFrom));
            Star(star);
        }

        /// <summary>The colour of a black hole's light.</summary>
        public static Color Hole(PaintTuning p) => ColorUtility.TryParseHtmlString(p.Hole, out var c) ? c : Color.white;

        /// <summary>Shares of the ambient steps and of the key light: a room lit by its own lamps.</summary>
        internal static void Dim(float ambient, float key) => Shader.SetGlobalVector(DimId, new Vector4(ambient, key));

        /// <summary>White with <paramref name="share"/> of the star's colour in it, linear, about as bright as white.</summary>
        public static Vector4 Tint(Color star, float share)
        {
            var top = Mathf.Max(star.r, star.g, star.b);
            if (top <= 0f) return Vector4.one;
            float Part(float v) => Mathf.GammaToLinearSpace(Mathf.Lerp(1f, v / top, share));
            var c = new Vector4(Part(star.r), Part(star.g), Part(star.b));
            return c / Mathf.Pow(c.x * .2126f + c.y * .7152f + c.z * .0722f, .85f);
        }

        static void Set(string name, Vector4 value) => Shader.SetGlobalVector(name, value);

        internal static Vector4 Linear(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? (Vector4)c.linear : Vector4.one;

        static Vector4 Way(float[] w) => new Vector3(w[0], w[1], w[2]).normalized;

        /// <summary>Four noises that repeat at the picture's edges, one a channel: broad patches, long strokes, slow drift, fine grain.</summary>
        static Texture2D Brush()
        {
            var made = new Texture2D(BrushSize, BrushSize, TextureFormat.RGBA32, true, true) { name = "Brush", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[BrushSize * BrushSize];
            for (var y = 0; y < BrushSize; y++)
                for (var x = 0; x < BrushSize; x++)
                {
                    float u = (x + .5f) / BrushSize, v = (y + .5f) / BrushSize;
                    pixels[y * BrushSize + x] = new Color32(Byte(Noise(u, v, 9, 9, 1) * .65f + Noise(u, v, 25, 25, 2) * .35f), Byte(Noise(u, v, 13, 60, 3)),
                        Byte(Noise(u, v, 3, 3, 4)), Byte(Noise(u, v, 44, 44, 5) * .7f + Noise(u, v, 104, 104, 6) * .3f));
                }
            made.SetPixels32(pixels);
            made.Apply(true, true);
            return made;
        }

        /// <summary>The material pictures from their one file: a JPEG is a fifth of what the same pictures cost as a texture asset in the download.</summary>
        static Texture2DArray Unpack(int count)
        {
            var file = Resources.Load<TextAsset>(PicturesFile);
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!file || !sheet.LoadImage(file.bytes) || sheet.height != sheet.width * count)
                throw new System.InvalidOperationException($"PaintLook: Resources/{PicturesFile}.bytes is not {count} square pictures: run art/matpics.py");
            var size = sheet.width;
            var all = sheet.GetPixels32();
            var made = new Texture2DArray(size, size, count, TextureFormat.R8, true, true) { name = "Material pictures", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            var grey = new byte[size * size];
            for (var k = 0; k < count; k++)
            {
                for (var i = 0; i < grey.Length; i++) grey[i] = all[k * grey.Length + i].r;
                made.SetPixelData(grey, 0, k);
            }
            made.Apply(true, true);
            Object.DestroyImmediate(sheet);
            Resources.UnloadAsset(file);
            return made;
        }

        static byte Byte(float v) => (byte)Mathf.RoundToInt(v * 255f);

        static float Noise(float u, float v, int across, int up, int seed)
        {
            float x = u * across, y = v * up;
            int i = (int)x, j = (int)y;
            float fx = x - i, fy = y - j;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int right = (i + 1) % across, above = (j + 1) % up;
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j, seed), Hash(right, j, seed), fx), Mathf.Lerp(Hash(i, above, seed), Hash(right, above, seed), fx), fy);
        }

        internal static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483629);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
            }
        }
    }
}
