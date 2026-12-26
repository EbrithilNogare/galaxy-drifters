using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The Showroom of the menus' 3D pictures (data/light.json → paint.stage; docs/design/06-art-style.md → Camera and light): a dark room, one big lamp with soft shadows and a round pool of light, a cool rim from behind and a floor that mirrors.
    /// Lengths are shares of the room's width.</summary>
    public sealed class StageTuning
    {
        /// <summary>The way toward the lamp and toward the rim light: right, up, toward the viewer.</summary>
        public float[] From { get; }
        public float[] RimFrom { get; }
        public string Key { get; }
        public float KeyGain { get; }
        public string Rim { get; }
        public float RimGain { get; }
        /// <summary>What is left of the painted light's dark steps, of what the see-through things mirror, and of the room's own small lamps.</summary>
        public float Ambient { get; }
        public float Reflect { get; }
        public float Lamps { get; }
        /// <summary>The shadow's soft rim, and how much of the lamp still reaches into a shadow.</summary>
        public float Blur { get; }
        public float Least { get; }
        /// <summary>The pool of light: its radius, the share of it that fades, and how bright it is outside.</summary>
        public float Pool { get; }
        public float PoolSoft { get; }
        public float Outside { get; }
        /// <summary>The floor: how strongly it mirrors, how blurred (a share of the picture), and its own tone.</summary>
        public float Mirror { get; }
        public float MirrorBlur { get; }
        public float Floor { get; }

        public StageTuning(Fields f)
        {
            From = PaintTuning.Way(f, "from"); RimFrom = PaintTuning.Way(f, "rimFrom");
            Key = LightTuning.Colour(f, "key"); KeyGain = LightTuning.Range(f, "keyGain", 0f, 8f);
            Rim = LightTuning.Colour(f, "rim"); RimGain = LightTuning.Range(f, "rimGain", 0f, 4f);
            Ambient = LightTuning.Unit(f, "ambient"); Reflect = LightTuning.Unit(f, "reflect"); Lamps = LightTuning.Unit(f, "lamps");
            Blur = LightTuning.Range(f, "blur", 0f, 0.1f); Least = LightTuning.Unit(f, "least");
            Pool = LightTuning.Range(f, "pool", 0.05f, 4f); PoolSoft = LightTuning.Range(f, "poolSoft", 0.01f, 1f); Outside = LightTuning.Unit(f, "outside");
            Mirror = LightTuning.Unit(f, "mirror"); MirrorBlur = LightTuning.Range(f, "mirrorBlur", 0f, 0.1f); Floor = LightTuning.Unit(f, "floor");
        }
    }
}
