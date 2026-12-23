using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sound.Sim
{
    /// <summary>Sound (docs/design/14-sound.md): which event of the game plays which sound, how loud and how often (data/sounds.json, soundtuning.json). Its one system keeps the volumes the player chose (<see cref="SoundSystem"/>), which go into the save and so into the account; the player of it all is
    /// the View. The sounds are made by code: art/sound/sounds.js.</summary>
    public static class SoundFeature
    {
        /// <summary>The settings in the order of the save's digits. The master is only on (1) or off (0), the others are steps of <see cref="SoundTuning.Levels"/>.</summary>
        public static string[] Groups() => new[] { "master", "effects", "engines", "background" };

        /// <summary>The player's order "sound.set:group:level".</summary>
        public const string Set = "sound.set";
        public static string SetTo(int group, int level) => Set + ":" + Groups()[group] + ":" + level;

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new SoundSystem(SoundTuning.Of(data)) };

        /// <summary>The step chosen for a group (its place in <see cref="Groups"/>); what a new player starts with when nothing was chosen.</summary>
        public static int Level(SoundTuning tuning, World world, int player, int group)
        {
            var chosen = world?.Find<SoundChoice>();
            return chosen != null && chosen.Has(player) ? chosen.Get(player).Of(group) : group == 0 ? 1 : tuning.Start;
        }

        /// <summary>How loud a group is, 0 to 1, the master included.</summary>
        public static float Volume(SoundTuning tuning, World world, int player, string group) =>
            Level(tuning, world, player, 0) == 0 ? 0f : tuning.Levels[Level(tuning, world, player, Array.IndexOf(Groups(), group))];

        public static Topic[] Topics() => new Topic[] { Cue.Topic(), SoundTuning.Topic() };
    }

    /// <summary>One sound of data/sounds.json: played once at each of its events, or a loop that swells and fades: always (the music), as hard as the engines work, or from its event to the one that ends it (the lasers).</summary>
    public sealed class Cue : IEntry
    {
        public const string Always = "always", Thrust = "thrust", Event = "event";

        public string Id { get; }
        /// <summary>Which volume of the settings it obeys (<see cref="SoundFeature.Groups"/>, without the master).</summary>
        public string Group { get; }
        /// <summary>The recordings (Resources/Sounds), one of them each time; with <see cref="Taps"/> all of them, in this order.</summary>
        public string[] Files { get; }
        /// <summary>The files are taps spread evenly over the time the thing of the event (a <see cref="Pickup"/>) takes to be collected: the first begins with it, the last ends with it.</summary>
        public bool Taps { get; }
        /// <summary>Empty: played once per event.</summary>
        public string Loop { get; } = "";
        public string[] On { get; } = Array.Empty<string>();
        /// <summary>What ends it early: a loop of events before <see cref="Hold"/> is over, a sound played once when the other ship of its event says so (a beam that stops); it then fades for <see cref="Fall"/> seconds.</summary>
        public string[] Off { get; } = Array.Empty<string>();
        /// <summary>Only the player's own events count; else everybody's, quieter with distance.</summary>
        public bool Mine { get; }
        public float Volume { get; }
        /// <summary>Played once: the least seconds between two, and how far the pitch wanders (0.05: 5% up or down).</summary>
        public float Gap { get; }
        public float Pitch { get; }
        /// <summary>A loop: the seconds it takes to swell and to fade.</summary>
        public float Rise { get; }
        public float Fall { get; }
        /// <summary>A loop of events goes on at most this long after the last one.</summary>
        public float Hold { get; }
        /// <summary>A loop of events that waits for the flight between two systems (Core's ViewContext.Rushing): how loud it is until then; 1 = it does not wait.</summary>
        public float Ready { get; } = 1f;
        /// <summary>A loop's pitch when it begins to swell and at its loudest (the engines: idle and flat out).</summary>
        public float Low { get; } = 1f;
        public float High { get; } = 1f;

        public Cue(Fields f)
        {
            Id = f.String("id"); Group = f.String("group"); Files = f.Strings("files"); Volume = Within(f, "volume", 0f, 1f);
            if (Array.IndexOf(SoundFeature.Groups(), Group) < 1) throw f.Bad("group", $"\"{Group}\" is not effects, engines or background");
            if (Files.Length == 0) throw f.Bad("files", $"is empty");
            if (f.Has("loop"))
            {
                Loop = f.String("loop");
                if (Loop != Always && Loop != Thrust && Loop != Event) throw f.Bad("loop", $"\"{Loop}\" is not always, thrust or event");
                Rise = Within(f, "rise", 0.01f, 30f); Fall = Within(f, "fall", 0.01f, 30f);
                if (Loop == Thrust || f.Has("low")) { Low = Within(f, "low", 0.5f, 2f); High = Within(f, "high", 0.5f, 2f); }
                if (Loop == Event) Hold = Within(f, "hold", 0f, 30f);
                if (Loop == Event && f.Has("ready")) Ready = Within(f, "ready", 0f, 1f);
            }
            else { Gap = Within(f, "gap", 0f, 60f); Pitch = Within(f, "pitch", 0f, 0.5f); }
            if (Loop == "" || Loop == Event)
            {
                On = f.Strings("on");
                if (On.Length == 0) throw f.Bad("on", $"is empty");
            }
            if (Loop != "" && f.Has("taps")) throw f.Bad("taps", $"is for a sound without a loop");
            if (f.Has("taps")) Taps = f.Bool("taps");
            if ((Loop == "" || Loop == Event) && f.Has("off")) { Off = f.Strings("off"); if (Loop == "") Fall = Within(f, "fall", 0.01f, 30f); }
            if (f.Has("mine")) Mine = f.Bool("mine");
        }

        internal static float Within(Fields f, string name, float from, float to)
        {
            var v = f.Float(name);
            if (!(v >= from && v <= to)) throw f.Bad(name, $"is {v}, must be {from} to {to}");
            return v;
        }

        public static Topic<Cue> Topic() => new Topic<Cue>("sounds", f => new Cue(f));
    }

    /// <summary>When each tap of a <see cref="Cue.Taps"/> sound comes, so that the whole run lasts as long as what it stands for.</summary>
    public static class TapTimes
    {
        /// <summary>Two taps closer than this (seconds) are one blur: a quick collecting gets fewer of them.</summary>
        const float Closest = 0.08f;

        /// <summary>How many of the <paramref name="files"/> taps fit into that many seconds when one rings for <paramref name="ring"/> seconds: always at least one.</summary>
        public static int Count(int files, float seconds, float ring) => Math.Max(1, Math.Min(files, 1 + (int)(Math.Max(0f, seconds - ring) / Closest)));

        /// <summary>The seconds after the start at which tap <paramref name="i"/> of <paramref name="count"/> begins.</summary>
        public static float At(int i, int count, float seconds, float ring) => count < 2 ? 0f : i * Math.Max(0f, seconds - ring) / (count - 1);

        /// <summary>Which file tap i is: the first and the last are always the first and the last file.</summary>
        public static int File(int i, int count, int files) => count < 2 ? files - 1 : (int)Math.Round(i * (files - 1) / (double)(count - 1));
    }

    /// <summary>data/soundtuning.json: how far away things are heard, how a sound that comes again and again gets quieter, and the volumes of the settings.</summary>
    public sealed class SoundTuning : IEntry
    {
        /// <summary>The names of <see cref="Levels"/>, as the settings show them.</summary>
        public static string[] LevelNames() => new[] { "Off", "Quiet", "Normal", "Loud" };

        public string Id { get; }
        /// <summary>From this far on nothing is heard, in Full HD pixels like every distance of the data.</summary>
        public float Hear { get; }
        /// <summary>How loud another ship's sound is right beside the player.</summary>
        public float Others { get; }
        /// <summary>How far to one ear a sound at the edge of hearing goes (1: all the way).</summary>
        public float Side { get; }
        /// <summary>Seconds a loop's end is blended into its start.</summary>
        public float Seam { get; }
        /// <summary>Each play tires a sound by this share; tired out it has lost <see cref="TireMost"/> of its volume; it recovers in about <see cref="TireSeconds"/>.</summary>
        public float TireStep { get; }
        public float TireMost { get; }
        public float TireSeconds { get; }
        public float[] Levels { get; }
        /// <summary>The level a device starts with.</summary>
        public int Start { get; }

        public SoundTuning(Fields f)
        {
            Id = f.String("id"); Hear = Cue.Within(f, "hear", 1f, 100000f); Others = Cue.Within(f, "others", 0f, 1f); Side = Cue.Within(f, "side", 0f, 1f); Seam = Cue.Within(f, "seam", 0.05f, 5f);
            TireStep = Cue.Within(f, "tireStep", 0f, 1f); TireMost = Cue.Within(f, "tireMost", 0f, 1f); TireSeconds = Cue.Within(f, "tireSeconds", 0.1f, 600f);
            Levels = f.Floats("levels"); Start = f.Int("start");
            if (Levels.Length != LevelNames().Length || Levels[0] != 0f) throw f.Bad("levels", $"must be {LevelNames().Length} volumes, the first one 0 (off)");
            for (var i = 0; i < Levels.Length; i++) if (!(Levels[i] >= 0f && Levels[i] <= 1f) || (i > 0 && Levels[i] <= Levels[i - 1])) throw f.Bad("levels", $"must rise from 0 to at most 1");
            if (Start < 0 || Start >= Levels.Length) throw f.Bad("start", $"is {Start}, must be 0 to {Levels.Length - 1}");
        }

        public static Topic<SoundTuning> Topic() => new Topic<SoundTuning>("soundtuning", f => new SoundTuning(f));

        public static SoundTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == "default") return e;
            throw new DataException(new[] { "soundtuning.json: no entry \"default\"" });
        }

        /// <summary>How loud something that far away (Full HD pixels) is: 1 right here, falling softly to 0 at <see cref="Hear"/>.</summary>
        public float Nearness(float distance)
        {
            var x = 1f - Math.Min(1f, Math.Max(0f, distance) / Hear);
            return x * x;
        }
    }

    /// <summary>Keeps one sound from getting on the player's nerves: never twice within its gap, and quieter the more often it comes, until it had a rest.</summary>
    public sealed class SoundRest
    {
        readonly Cue sound;
        readonly SoundTuning tuning;
        float last = float.NegativeInfinity, tired;

        public SoundRest(Cue sound, SoundTuning tuning) { this.sound = sound; this.tuning = tuning; }

        /// <summary>Asks to play it at that time (seconds of any clock that only goes forward): 0 = not now, else its volume.</summary>
        public float Ask(float now)
        {
            if (now - last < sound.Gap) return 0f;
            tired *= (float)Math.Exp(-Math.Min(now - last, 1e6f) / tuning.TireSeconds);
            var volume = sound.Volume * (1f - tuning.TireMost * tired);
            tired = Math.Min(1f, tired + tuning.TireStep);
            last = now;
            return volume;
        }
    }
}
