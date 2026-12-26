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
        public string Rim { get; }
        public float RimGain { get; }
        /// <summary>What is left of what the see-through things mirror, and of the room's own small lamps.</summary>
        public float Reflect { get; }
        public float Lamps { get; }
        /// <summary>The shadow's soft rim, and how much of the lamp still reaches into a shadow.</summary>
        public float Blur { get; }
        public float Least { get; }
        /// <summary>The floor: how strongly it mirrors, how blurred (a share of the picture), and its own tone.</summary>
        public float Mirror { get; }
        public float MirrorBlur { get; }
        public float Floor { get; }
        /// <summary>What differs from room to room.</summary>
        public StageRoom[] Rooms { get; }

        public StageTuning(Fields f)
        {
            From = PaintTuning.Way(f, "from"); RimFrom = PaintTuning.Way(f, "rimFrom");
            Key = LightTuning.Colour(f, "key");
            Rim = LightTuning.Colour(f, "rim"); RimGain = LightTuning.Range(f, "rimGain", 0f, 4f);
            Reflect = LightTuning.Unit(f, "reflect"); Lamps = LightTuning.Unit(f, "lamps");
            Blur = LightTuning.Range(f, "blur", 0f, 0.1f); Least = LightTuning.Unit(f, "least");
            Mirror = LightTuning.Unit(f, "mirror"); MirrorBlur = LightTuning.Range(f, "mirrorBlur", 0f, 0.1f); Floor = LightTuning.Unit(f, "floor");
            Rooms = f.Records("rooms", r => new StageRoom(r));
            foreach (var id in new[] { "garage", "lab" }) if (Room(id) == null) throw f.Bad("rooms", $"has no \"{id}\"");
        }

        /// <summary>The room of that id, or null.</summary>
        public StageRoom Room(string id)
        {
            foreach (var r in Rooms) if (r.Id == id) return r;
            return null;
        }
    }

    /// <summary>One room under the Showroom's lamp: how bright the lamp is, what is left of the painted light's dark steps, and the pool of light (its radius, the share of it that fades, how bright it is outside).</summary>
    public sealed class StageRoom
    {
        public string Id { get; }
        public float KeyGain { get; }
        public float Ambient { get; }
        public float Pool { get; }
        public float PoolSoft { get; }
        public float Outside { get; }
        /// <summary>Null: the room has none.</summary>
        public StageTubes Tubes { get; }
        public StageSeams Seams { get; }

        public StageRoom(Fields f)
        {
            Id = f.String("id");
            KeyGain = LightTuning.Range(f, "keyGain", 0f, 8f); Ambient = LightTuning.Unit(f, "ambient");
            Pool = LightTuning.Range(f, "pool", 0.05f, 4f); PoolSoft = LightTuning.Range(f, "poolSoft", 0.01f, 1f); Outside = LightTuning.Unit(f, "outside");
            if (f.Has("tubes")) Tubes = f.Object("tubes", t => new StageTubes(t));
            if (f.Has("seams")) Seams = f.Object("seams", t => new StageSeams(t));
        }
    }

    /// <summary>Long light tubes under the ceiling, from the front to the back: soft light on everything, a streak in what shines and in the polished floor. Places are measured from the room's own origin.</summary>
    public sealed class StageTubes
    {
        /// <summary>The shader's list (GDStage.hlsl).</summary>
        public const int Most = 4;
        public string Colour { get; }
        public float Gain { get; }
        public float Streak { get; }
        public float[] Across { get; }
        public float Up { get; }
        public float From { get; }
        public float To { get; }
        /// <summary>How far away the soft light is half as strong.</summary>
        public float Reach { get; }

        public StageTubes(Fields f)
        {
            Colour = LightTuning.Colour(f, "colour"); Gain = LightTuning.Range(f, "gain", 0.01f, 8f); Streak = LightTuning.Range(f, "streak", 0f, 4f);
            Across = f.Floats("across");
            if (Across.Length == 0 || Across.Length > Most) throw f.Bad("across", $"has {Across.Length} tubes, must be 1 to {Most}");
            foreach (var x in Across) if (!(x >= -1f && x <= 1f)) throw f.Bad("across", $"has {x}, must be -1 to 1");
            Up = LightTuning.Range(f, "up", 0.01f, 1f); From = LightTuning.Range(f, "from", -1f, 1f); To = LightTuning.Range(f, "to", -1f, 1f);
            if (To <= From) throw f.Bad("to", $"is {To}, must be above from ({From})");
            Reach = LightTuning.Range(f, "reach", 0.005f, 2f);
        }
    }

    /// <summary>Thin lights up the seams of the walls, in the colour of each third of the room, and their glow on what stands there. <see cref="Step"/> is a share of the room's width; the others are counted in steps from the room's origin.</summary>
    public sealed class StageSeams
    {
        /// <summary>One for each third, from the left.</summary>
        public string[] Colours { get; }
        public float Gain { get; }
        public float Step { get; }
        /// <summary>Where the side walls, the back wall and their upper edge are.</summary>
        public float Across { get; }
        public float Deep { get; }
        public float Up { get; }
        /// <summary>How bright the walls and the floor themselves stay.</summary>
        public float Wall { get; }

        public StageSeams(Fields f)
        {
            Colours = f.Strings("colours");
            if (Colours.Length != 3) throw f.Bad("colours", $"has {Colours.Length} colours, must be 3");
            foreach (var c in Colours) if (!LightTuning.IsColour(c)) throw f.Bad("colours", $"has \"{c}\", must be #rrggbb");
            Gain = LightTuning.Range(f, "gain", 0f, 8f); Step = LightTuning.Range(f, "step", 0.01f, 1f);
            Across = LightTuning.Range(f, "across", 0.5f, 50f); Deep = LightTuning.Range(f, "deep", 0.5f, 50f); Up = LightTuning.Range(f, "up", 0.5f, 50f); Wall = LightTuning.Unit(f, "wall");
        }
    }
}
