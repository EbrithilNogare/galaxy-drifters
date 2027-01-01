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
        /// <summary>The settings in the order of the save's numbers, each 0 (off) to <see cref="Loudest"/>.</summary>
        public static string[] Groups() => new[] { "master", "effects", "engines", "background" };

        public const int Loudest = 100;

        /// <summary>The player's order "sound.set:group:volume".</summary>
        public const string Set = "sound.set";
        public static string SetTo(int group, int level) => Set + ":" + Groups()[group] + ":" + level;

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new SoundSystem(SoundTuning.Of(data)) };

        /// <summary>The volume chosen for a group, 0 to 100 (its place in <see cref="Groups"/>); what a new player starts with when nothing was chosen.</summary>
        public static int Level(SoundTuning tuning, World world, int player, int group)
        {
            var chosen = world?.Find<SoundChoice>();
            return chosen != null && chosen.Has(player) ? chosen.Get(player).Of(group) : group == 0 ? Loudest : tuning.Start;
        }

        /// <summary>How loud a group is, 0 to 1, the master included.</summary>
        public static float Volume(SoundTuning tuning, World world, int player, string group) =>
            Level(tuning, world, player, 0) * Level(tuning, world, player, Array.IndexOf(Groups(), group)) / (float)(Loudest * Loudest);

        public static Topic[] Topics() => new Topic[] { Cue.Topic(), SoundTuning.Topic() };
    }

    /// <summary>One sound of data/sounds.json: played once at each of its events, or a loop that swells and fades: always (the layers of the music), single tones now and then (the music too), as hard as the engines work, or from its event to the one that ends it (the lasers).</summary>
    public sealed class Cue : IEntry
    {
        public const string Always = "always", Tones = "tones", Thrust = "thrust", Event = "event";

        public string Id { get; }
        /// <summary>Which volume of the settings it obeys (<see cref="SoundFeature.Groups"/>, without the master).</summary>
        public string Group { get; }
        /// <summary>The recordings (Resources/Sounds), one of them each time.</summary>
        public string[] Files { get; }
        /// <summary>Set for a sound that says a collecting is over: it comes this many seconds before the thing of the event (a <see cref="Pickup"/>) is in, not when it begins; 0: with the event.</summary>
        public float Lead { get; }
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
        /// <summary>Always or tones: how loud it is in each <see cref="Mood"/> (key "moods", "dark 0.3"; a mood that is left out: silent). It goes there by <see cref="Rise"/> and <see cref="Fall"/>.</summary>
        public float[] Moods { get; }
        /// <summary>Always, with a beat or chords in it: after exactly this many seconds it is at its start again; its file goes on a little longer, so a late frame does no harm. 0: noise, whose end is blended into its start.</summary>
        public float Round { get; }
        /// <summary>A loop with a round keeps step with this one: it joins in where that one is.</summary>
        public string With { get; } = "";
        /// <summary>Tones: the least and the most seconds from one to the next, the note of its recording and the notes it may have (piano keys as numbers, 60 is the middle C).</summary>
        public float[] Every { get; } = Array.Empty<float>();
        public int Key { get; }
        public int[] Notes { get; } = Array.Empty<int>();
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
                if (Loop != Always && Loop != Tones && Loop != Thrust && Loop != Event) throw f.Bad("loop", $"\"{Loop}\" is not always, tones, thrust or event");
                Rise = Within(f, "rise", 0.01f, 30f); Fall = Within(f, "fall", 0.01f, 30f);
                if (Loop == Thrust || f.Has("low")) { Low = Within(f, "low", 0.5f, 2f); High = Within(f, "high", 0.5f, 2f); }
                if (Loop == Always || Loop == Tones) Moods = ReadMoods(f);
                if (Loop == Always && f.Has("round")) Round = Within(f, "round", 5f, 600f);
                if (Round > 0f && f.Has("with")) With = f.String("with");
                if (Loop == Tones)
                {
                    Every = f.Floats("every"); Notes = f.Ints("notes"); Key = f.Int("key");
                    if (Every.Length != 2 || !(Every[0] >= 1f && Every[1] >= Every[0] && Every[1] <= 600f)) throw f.Bad("every", $"must be two numbers of seconds, the smaller first, from 1 to 600");
                    if (Key < 24 || Key > 84) throw f.Bad("key", $"is {Key}, must be 24 to 84");
                    if (Notes.Length < 2 || Array.Exists(Notes, n => Math.Abs(n - Key) > 12)) throw f.Bad("notes", $"must be at least two notes, none farther than 12 from the key");
                }
                if (Loop == Event) Hold = Within(f, "hold", 0f, 30f);
                if (Loop == Event && f.Has("ready")) Ready = Within(f, "ready", 0f, 1f);
            }
            else { Gap = Within(f, "gap", 0f, 60f); Pitch = Within(f, "pitch", 0f, 0.5f); }
            if (Loop == "" || Loop == Event)
            {
                On = f.Strings("on");
                if (On.Length == 0) throw f.Bad("on", $"is empty");
            }
            if (Loop != "" && f.Has("lead")) throw f.Bad("lead", $"is for a sound without a loop");
            if (f.Has("lead")) Lead = Within(f, "lead", 0.01f, 5f);
            if ((Loop == "" || Loop == Event) && f.Has("off")) { Off = f.Strings("off"); if (Loop == "") Fall = Within(f, "fall", 0.01f, 30f); }
            if (f.Has("mine")) Mine = f.Bool("mine");
        }

        static float[] ReadMoods(Fields f)
        {
            var names = new[] { "calm", "seen", "fight", "hard", "station", "dark" };   // in the order of Mood
            var loud = new float[names.Length];
            foreach (var text in f.Strings("moods"))
            {
                var at = text.IndexOf(' ');
                var mood = at < 0 ? -1 : Array.IndexOf(names, text.Substring(0, at));
                if (mood < 0 || !float.TryParse(text.Substring(at + 1), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var v) || v > 1f) throw f.Bad("moods", $"\"{text}\" is not a mood and how loud it is, like \"dark 0.3\"");
                loud[mood] = v;
            }
            return loud;
        }

        /// <summary>The tone after <paramref name="last"/>, by a chance from 0 to 1: another one, and never a wide leap (more than a fifth) where a nearer one is there.</summary>
        public int NextNote(int last, float chance)
        {
            var near = Array.FindAll(Notes, n => n != last && Math.Abs(n - last) <= 7);
            if (near.Length == 0) near = Array.FindAll(Notes, n => n != last);
            return near.Length == 0 ? last : near[Math.Min(near.Length - 1, (int)(chance * near.Length))];
        }

        internal static float Within(Fields f, string name, float from, float to)
        {
            var v = f.Float(name);
            if (!(v >= from && v <= to)) throw f.Bad(name, $"is {v}, must be {from} to {to}");
            return v;
        }

        public static Topic<Cue> Topic() => new Topic<Cue>("sounds", f => new Cue(f));
    }

    /// <summary>data/soundtuning.json: how far away things are heard, how a sound that comes again and again gets quieter, and the volumes of the settings.</summary>
    public sealed class SoundTuning : IEntry
    {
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
        /// <summary>For the music (<see cref="MoodReader"/>): the seconds a fight goes on after its last shot, and from how many hunters on it is a hard one.</summary>
        public float FightHolds { get; }
        public int HardFrom { get; }
        /// <summary>The volume of effects, engines and background for a player who chose none, 0 to 100.</summary>
        public int Start { get; }

        public SoundTuning(Fields f)
        {
            Id = f.String("id"); Hear = Cue.Within(f, "hear", 1f, 100000f); Others = Cue.Within(f, "others", 0f, 1f); Side = Cue.Within(f, "side", 0f, 1f); Seam = Cue.Within(f, "seam", 0.05f, 5f);
            TireStep = Cue.Within(f, "tireStep", 0f, 1f); TireMost = Cue.Within(f, "tireMost", 0f, 1f); TireSeconds = Cue.Within(f, "tireSeconds", 0.1f, 600f);
            FightHolds = Cue.Within(f, "fightHolds", 0f, 60f); HardFrom = f.Int("hardFrom");
            if (HardFrom < 1 || HardFrom > 100) throw f.Bad("hardFrom", $"is {HardFrom}, must be 1 to 100");
            Start = f.Int("start");
            if (Start < 0 || Start > SoundFeature.Loudest) throw f.Bad("start", $"is {Start}, must be 0 to {SoundFeature.Loudest}");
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
