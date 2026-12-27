using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A paint as the models take it: the colour of the big outside panels (material <c>paint_1</c>) and the accent of the small ones (<c>paint_2</c>). A player's paint (data/paints.json) also takes the roof
    /// (<see cref="Roof"/>); an NPC's livery leaves it as the model was built.</summary>
    public readonly struct PaintColours
    {
        public readonly Color32 Color, Accent;
        /// <summary>The roof (<c>paint_base</c>) takes a dark shade of the colour.</summary>
        public readonly bool Roof;

        public PaintColours(Color32 color, Color32 accent, bool roof = false) { Color = color; Accent = accent; Roof = roof; }

        /// <summary>The paint as one number (0 is never a paint: its alpha is 255, or 254 with the roof): what a picture's cache and a "painted already" check compare.</summary>
        public ulong Key => (((ulong)Pack(Color) << 32) | Pack(Accent)) ^ (Roof ? 1ul : 0ul);

        static uint Pack(Color32 c) => ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;
    }

    /// <summary>Says which paint a ship class of an entity wears now (the feature that owns paints sets <see cref="Reader"/>; null = no paints in the game, or the paint the model was built in).</summary>
    public delegate PaintColours? PaintReader(Simulation sim, int entity, string shipClass);

    /// <summary>The paint on a ship (docs/design/06-art-style.md → Paint channels). A model is built once with the channel materials <c>paint_1</c>, <c>paint_1_dark</c> (the sides and undersides), <c>paint_2</c>,
    /// <c>paint_2_dark</c> and the roof's <c>paint_base</c>, <c>paint_base_dark</c>; <see cref="Apply"/> swaps them for copies of the finished material in the paint's colours (the roof only with <see cref="PaintColours.Roof"/>). A copy is made once for each
    /// finished material and colour and shared by every ship of that paint (a handful for the whole game), so a repaint is a material swap on the ship's renderers: no material per ship, no property block, the draw calls and
    /// the batching stay as they were. The _dark shade is worked out here the way the Blender kit does (art/kit.py <c>darken</c>): 30% of the way toward #20242e;
    /// the roof's two shades are the colour darkened further toward #161c24, so the side panels stay brighter and the shape reads.</summary>
    public sealed class ShipPaint
    {
        public const string Main = "paint_1", MainDark = "paint_1_dark", Accent = "paint_2", AccentDark = "paint_2_dark", Base = "paint_base", BaseDark = "paint_base_dark";
        const float DarkShare = .3f, RoofShare = .4f, RoofDarkShare = .6f;
        static readonly Color32 DarkTo = new Color32(0x20, 0x24, 0x2e, 255), RoofTo = new Color32(0x16, 0x1c, 0x24, 255);

        static readonly Dictionary<(Material source, ulong key), Material> Made = new Dictionary<(Material, ulong), Material>();
        static readonly Dictionary<Material, Material> Origin = new Dictionary<Material, Material>();
        static readonly List<Material> Shared = new List<Material>();

        /// <summary>Set by the feature that owns paints; <see cref="Of"/> is null without it.</summary>
        public PaintReader Reader { get; set; }

        /// <summary>Set by the feature that owns paints: the colours of the paint of that id (data/paints.json; null when it has none), for the paints a screen shows.</summary>
        public System.Func<string, PaintColours?> Named { get; set; }

        /// <summary>The paint the ship class of the entity wears, or null (the model as it was built).</summary>
        public PaintColours? Of(Simulation sim, int entity, string shipClass) => Reader?.Invoke(sim, entity, shipClass);

        /// <summary>The channel's colour: the paint's colour or accent, or a darker shade of it.</summary>
        public static Color32 Channel(PaintColours paint, string material) => material switch
        {
            Main => paint.Color,
            Accent => paint.Accent,
            MainDark => Dark(paint.Color),
            AccentDark => Dark(paint.Accent),
            Base => Toward(paint.Color, RoofTo, RoofShare),
            BaseDark => Toward(paint.Color, RoofTo, RoofDarkShare),
            _ => default,
        };

        /// <summary>A colour 30% of the way toward the dark of the kit (#20242e), whole numbers as the kit rounds them.</summary>
        public static Color32 Dark(Color32 c) => Toward(c, DarkTo, DarkShare);

        static Color32 Toward(Color32 c, Color32 to, float share) => new Color32(Step(c.r, to.r, share), Step(c.g, to.g, share), Step(c.b, to.b, share), 255);

        static byte Step(byte from, byte to, float share) => (byte)Mathf.RoundToInt(from * (1f - share) + to * share);

        /// <summary>Puts the paint on the model's outside channels; null puts the model's own materials back. Call it after <see cref="WorldLook.Finish"/> (a model's finished materials). Asking twice for the same paint changes nothing.</summary>
        public static void Apply(GameObject model, PaintColours? paint)
        {
            if (!model) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(Shared);
                var changed = false;
                for (int i = 0; i < Shared.Count; i++)
                {
                    var now = Shared[i];
                    if (!now) continue;
                    var source = Origin.TryGetValue(now, out var o) && o ? o : now;   // the model's own material, also when a paint is on it already
                    var name = source.name;
                    var roof = name == Base || name == BaseDark;
                    if (!roof && name != Main && name != MainDark && name != Accent && name != AccentDark) continue;
                    var next = paint.HasValue && (!roof || paint.Value.Roof) ? Tinted(source, paint.Value) : source;
                    if (next != now) { Shared[i] = next; changed = true; }
                }
                if (changed) r.sharedMaterials = Shared.ToArray();
            }
        }

        static Material Tinted(Material source, PaintColours paint)
        {
            var key = (source, paint.Key);
            if (Made.TryGetValue(key, out var made) && made) return made;
            made = new Material(source) { name = source.name, hideFlags = HideFlags.HideAndDontSave };
            ModelTint.Surface(made, (Color)Channel(paint, source.name));
            Made[key] = made;
            Origin[made] = source;
            return made;
        }
    }
}
