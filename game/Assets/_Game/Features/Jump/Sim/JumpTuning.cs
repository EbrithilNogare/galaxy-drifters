using GD.Data;

namespace GD.Features.Jump.Sim
{
    /// <summary>data/jump.json (one entry, "default"; docs/design/05-energy-flight.md → Jumps between systems, 03-universe-zones.md → Hierarchy and jumps): the charge-up in seconds, the jump ring (from <see cref="RingStart"/> of the
    /// radius to the rim), where a jump arrives (<see cref="Arrive"/> of the radius, in the arc that faces back), how wide an arc is, the events that count as a hit on the charging ship (<see cref="HitEvents"/>: the event's entity is the ship hit;
    /// <see cref="ShotEvents"/>: its other is), the events that give the ship's pilot the drive (<see cref="GiveEvents"/>: the event's entity is the ship; data names what other features say, as data/xp.json does), how long a black-hole crossing takes (<see cref="CrossSeconds"/>), the events that give the crossing (<see cref="CrossEvents"/>) and the ones that end it unfinished (<see cref="LossEvents"/>: the ship was lost), and the View's words and timings (the reasons a press did nothing, the Map card's notes (an arc leads there, no arc yet, no neighbour), how long a line shows, how long the flash before the next system lasts).</summary>
    public sealed class JumpTuning : IEntry
    {
        public const string Default = "default";
        /// <summary>The widest arc: six neighbours (a hexagon's most) must never overlap.</summary>
        public const float MostDegrees = 60f;

        public string Id { get; }
        public float ChargeSeconds { get; }
        public float RingStart { get; }
        public float Arrive { get; }
        public float ArcDegrees { get; }
        /// <summary>How hard a charging ship brakes, a rate per second (Core's <see cref="GD.Core.Sim.Helm.Brake"/>).</summary>
        public float Brake { get; }
        public string[] HitEvents { get; }
        public string[] ShotEvents { get; }
        public string[] GiveEvents { get; }
        public float CrossSeconds { get; }
        public string[] CrossEvents { get; }
        public string[] LossEvents { get; }
        public float NoticeSeconds { get; }
        public float FlashSeconds { get; }
        /// <summary>The flight of a jump (<see cref="FlySeconds"/>, of which speeding up and slowing down), after the charge; the clock stands meanwhile.</summary>
        public float FlySeconds { get; }
        public float FlyUp { get; }
        public float FlyDown { get; }
        public JumpPath Path => new JumpPath(FlySeconds, FlyUp, FlyDown);
        /// <summary>The look of a jump and of a crossing ("flash", or a name of Features/Jump/View/Looks).</summary>
        public string LookJump { get; }
        public string LookCross { get; }
        public string NoDrive { get; }
        public string NoCell { get; }
        public string NoCrossing { get; }
        /// <summary>How far round the hole the question "Hole ahead" starts, in holes' radii.</summary>
        public float WarnFactor { get; }
        public string NoConfirm { get; }
        /// <summary>The words of the question: its title, the question with the system's name for {0}, the line under it and the two keys.</summary>
        public string AskTitle { get; }
        public string AskQuestion { get; }
        public string AskNote { get; }
        /// <summary>The same line for a hole that costs no cell.</summary>
        public string AskNoteFree { get; }
        /// <summary>The question of a hole with two ways, the line under it, and that line for a pilot without a fuel cell.</summary>
        public string AskWay { get; }
        public string AskNoteWays { get; }
        public string AskNoteNoCell { get; }
        public string AskYes { get; }
        public string AskNo { get; }
        public string NoArc { get; }
        public string Hit { get; }
        public string Left { get; }
        public string Stopped { get; }
        /// <summary>The words of a toll: what a jump asks ({0} the Lode), the same for a pilot who has less ({1}: what is there), and after the jump what was paid, or that there was nothing to pay with.</summary>
        public string Toll { get; }
        public string TollShort { get; }
        public string TollPaid { get; }
        public string TollNone { get; }
        public string Uncharted { get; }

        /// <summary>The crossing of a black hole in ticks (at least one).</summary>
        public int CrossTicks => System.Math.Max(1, (int)System.Math.Round(CrossSeconds * GD.Core.Sim.Simulation.TickRate));

        /// <summary>The charge-up in ticks (at least one).</summary>
        public int ChargeTicks => System.Math.Max(1, (int)System.Math.Round(ChargeSeconds * GD.Core.Sim.Simulation.TickRate));

        public JumpTuning(Fields f)
        {
            Id = f.String("id");
            ChargeSeconds = Range(f, "chargeSeconds", 1f, 60f);
            RingStart = Range(f, "ringStart", 0.5f, 0.95f);
            Arrive = Range(f, "arrive", 0.5f, 0.99f);
            if (Arrive <= RingStart) throw f.Bad("arrive", $"is {Arrive}: a jump must arrive inside the jump ring, past ringStart {RingStart}");
            ArcDegrees = Range(f, "arcDegrees", 10f, MostDegrees);
            Brake = Range(f, "brake", .5f, 10f);
            HitEvents = Events(f, "hitEvents"); ShotEvents = Events(f, "shotEvents"); GiveEvents = Events(f, "giveEvents");
            CrossSeconds = Range(f, "crossSeconds", 1f, 60f); CrossEvents = Events(f, "crossEvents"); LossEvents = Events(f, "lossEvents");
            NoticeSeconds = Range(f, "noticeSeconds", 0.5f, 10f);
            FlashSeconds = Range(f, "flashSeconds", 0.1f, 3f);
            FlySeconds = Range(f, "flySeconds", 2f, 30f); FlyUp = Range(f, "flyUp", 0.5f, 10f); FlyDown = Range(f, "flyDown", 0.5f, 10f);
            if (FlyUp > FlySeconds / 2f || FlyDown > FlySeconds / 2f) throw f.Bad("flySeconds", $"is {FlySeconds}: speeding up ({FlyUp}) and slowing down ({FlyDown}) take at most half of it each");
            LookJump = Look(f, "lookJump"); LookCross = Look(f, "lookCross");
            NoDrive = Words(f, "noDrive"); NoCell = Words(f, "noCell"); NoCrossing = Words(f, "noCrossing"); NoArc = Words(f, "noArc");
            WarnFactor = Range(f, "warnFactor", 1.2f, 8f); NoConfirm = Words(f, "noConfirm");
            AskTitle = Words(f, "askTitle"); AskQuestion = Words(f, "askQuestion"); AskNote = Words(f, "askNote"); AskNoteFree = Words(f, "askNoteFree");
            AskWay = Words(f, "askWay"); AskNoteWays = Words(f, "askNoteWays"); AskNoteNoCell = Words(f, "askNoteNoCell");
            AskYes = Words(f, "askYes"); AskNo = Words(f, "askNo");
            if (!AskQuestion.Contains("{0}")) throw f.Bad("askQuestion", $"must hold a {{0}} for the name of the system the hole leads to");
            Hit = Words(f, "hit"); Left = Words(f, "left"); Stopped = Words(f, "stopped");
            Uncharted = Words(f, "uncharted");
            Toll = Words(f, "toll"); TollShort = Words(f, "tollShort"); TollPaid = Words(f, "tollPaid"); TollNone = Words(f, "tollNone");
            foreach (var (key, words) in new[] { ("toll", Toll), ("tollShort", TollShort), ("tollPaid", TollPaid) }) if (!words.Contains("{0}")) throw f.Bad(key, $"must hold a {{0}} for the Lode");
            if (!TollShort.Contains("{1}")) throw f.Bad("tollShort", $"must hold a {{1}} for the Lode the pilot has");
        }

        public static Topic<JumpTuning> Topic() => new Topic<JumpTuning>("jump", f => new JumpTuning(f));

        /// <summary>The question with the name of the system the hole leads to.</summary>
        public string Question(string system) => AskQuestion.Replace("{0}", system);

        public static JumpTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"jump.json: no entry \"{Default}\"" });
        }

        /// <summary>The words that say why a press did nothing or a charge stopped (<see cref="JumpFeature.NoDrive"/> ...), or "" for no reason.</summary>
        public string Reason(int notice) => notice switch
        {
            JumpFeature.NoDrive => NoDrive, JumpFeature.NoArc => NoArc, JumpFeature.NoCell => NoCell, JumpFeature.NoCrossing => NoCrossing, JumpFeature.NoConfirm => NoConfirm,
            JumpFeature.WasHit => Hit, JumpFeature.LeftArc => Left, JumpFeature.Stopped => Stopped, _ => "",
        };

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        static string Look(Fields f, string name)
        {
            var s = f.String(name);
            return s.Length >= 3 && s.Length <= 16 ? s : throw f.Bad(name, $"is \"{s}\", must be 3 to 16 characters");
        }

        static string Words(Fields f, string name)
        {
            var s = f.String(name);
            return s.Length >= 1 && s.Length <= 120 ? s : throw f.Bad(name, $"has {s.Length} characters, must be 1 to 120");
        }

        static string[] Events(Fields f, string name)
        {
            var list = f.Strings(name);
            if (list.Length > 8) throw f.Bad(name, $"has {list.Length} event types, at most 8");
            foreach (var e in list) if (e.Length < 3 || e.Length > 48 || e.IndexOf('.') < 1) throw f.Bad(name, $"has \"{e}\": an event type is \"feature.what\" (a detail may follow a colon), 3 to 48 characters");
            return list;
        }
    }
}
