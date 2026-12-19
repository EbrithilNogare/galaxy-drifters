using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A paint as the models take it: the colour of the big outside panels (material <c>paint_1</c>) and the accent of the small ones (<c>paint_2</c>), both as in data/paints.json.</summary>
    public readonly struct PaintColours
    {
        public readonly Color32 Color, Accent;

        public PaintColours(Color32 color, Color32 accent) { Color = color; Accent = accent; }

        /// <summary>The two colours as one number (0 is never a paint: its alpha is 255): what a picture's cache and a "painted already" check compare.</summary>
        public ulong Key => ((ulong)Pack(Color) << 32) | Pack(Accent);

        static uint Pack(Color32 c) => ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;
    }

    /// <summary>Says which paint a ship class of an entity wears now (the feature that owns paints sets <see cref="Reader"/>; null = no paints in the game, or the paint the model was built in).</summary>
    public delegate PaintColours? PaintReader(Simulation sim, int entity, string shipClass);

    /// <summary>The paint on a ship (docs/design/06-art-style.md → Paint channels, decisions 2026-12-10: a paint recolours channels 1 and 2 only, the dark base never changes). A model is built once with the channel materials
    /// <c>paint_1</c>, <c>paint_1_dark</c> (the sides and undersides), <c>paint_2</c> and <c>paint_2_dark</c>; <see cref="Apply"/> swaps them for copies of the finished material in the paint's colours. A copy is made once for each
    /// finished material and colour and shared by every ship of that paint (a handful for the whole game), so a repaint is a material swap on the ship's renderers: no material per ship, no property block, the draw calls and
    /// the batching stay as they were. The _dark shade is worked out here the way the Blender kit does (art/kit.py <c>darken</c>): 30% of the way toward #20242e.</summary>
    public sealed class ShipPaint
    {
        public const string Main = "paint_1", MainDark = "paint_1_dark", Accent = "paint_2", AccentDark = "paint_2_dark";
        const float DarkShare = .3f;
        static readonly Color32 DarkTo = new Color32(0x20, 0x24, 0x2e, 255);

        static readonly Dictionary<(Material source, ulong key), Material> Made = new Dictionary<(Material, ulong), Material>();
        static readonly Dictionary<Material, Material> Origin = new Dictionary<Material, Material>();
        static readonly List<Material> Shared = new List<Material>();

        /// <summary>Set by the feature that owns paints; <see cref="Of"/> is null without it.</summary>
        public PaintReader Reader { get; set; }

        /// <summary>Set by the feature that owns paints: the colours of the paint of that id (data/paints.json; null when it has none or is the one the models are built in). A ship that wears a paint of its own (the Wakeful's red, data/crews.json) asks here.</summary>
        public System.Func<string, PaintColours?> Named { get; set; }

        /// <summary>The colours of the paint of that id, or null (no paints in the game, no such paint, or no id).</summary>
        public PaintColours? Colours(string paint) => paint == null ? null : Named?.Invoke(paint);

        /// <summary>The paint the ship class of the entity wears, or null (the model as it was built).</summary>
        public PaintColours? Of(Simulation sim, int entity, string shipClass) => Reader?.Invoke(sim, entity, shipClass);

        /// <summary>The channel's colour: the paint's colour or accent, or the darker shade of it.</summary>
        public static Color32 Channel(PaintColours paint, string material) => material switch
        {
            Main => paint.Color,
            Accent => paint.Accent,
            MainDark => Dark(paint.Color),
            AccentDark => Dark(paint.Accent),
            _ => default,
        };

        /// <summary>A colour 30% of the way toward the dark of the kit (#20242e), whole numbers as the kit rounds them.</summary>
        public static Color32 Dark(Color32 c) => new Color32(Toward(c.r, DarkTo.r), Toward(c.g, DarkTo.g), Toward(c.b, DarkTo.b), 255);

        static byte Toward(byte from, byte to) => (byte)Mathf.RoundToInt(from * (1f - DarkShare) + to * DarkShare);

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
                    if (name != Main && name != MainDark && name != Accent && name != AccentDark) continue;
                    var next = paint.HasValue ? Tinted(source, paint.Value) : source;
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
