using GD.Data;

namespace GD.Features.Map.Sim
{
    /// <summary>How the Map screen behaves, data/maptuning.json (one entry, "default"): how long a zoom between the three levels takes and how deep it goes, how many specks of light the dust of a galaxy has and how they are
    /// drawn as the dot-matrix hologram (decisions 2026-12-15, round 4 pick "09 Dot matrix"), and the two sentences that are honest about what is not built: the jump (no travel before M6) and a galaxy without charts.</summary>
    public sealed class MapTuning : IEntry
    {
        public const string Default = "default";
        public string Id { get; }
        /// <summary>A change of level zooms (decisions 2026-12-15): this long, eased; a second tap ends it at once.</summary>
        public float ZoomSeconds { get; }
        /// <summary>How much bigger the level being left grows (zooming in) at most; the level coming in starts this much smaller, out of the star or galaxy it opens.</summary>
        public float ZoomDepth { get; }
        public int Dust { get; }
        /// <summary>The dot matrix: the specks fall into the cells of a staggered grid <see cref="DotPitch"/> real screen pixels apart; a cell is drawn as one dot from 1 to <see cref="DotMax"/> pixels across, full size and
        /// brightness when its specks add up to <see cref="DotFull"/> (a speck counts 0.35 plus its brightness). The dots breathe: each one's brightness swings by <see cref="Twinkle"/> (0: still) over <see cref="TwinkleSeconds"/>, each at its own fixed phase.</summary>
        public float DotPitch { get; }
        public float DotMax { get; }
        public float DotFull { get; }
        public float Twinkle { get; }
        public float TwinkleSeconds { get; }
        /// <summary>How the arms of a spiral or barred galaxy curl on the map: the first star of an arm is <see cref="ArmStart"/> hexagon units from the black hole, each jump further adds <see cref="ArmStep"/> and turns the arm on by <see cref="Twist"/> radians;
        /// a barred galaxy's arms run straight for <see cref="BarDepth"/> jumps (the bar) before they turn.</summary>
        public float ArmStart { get; }
        public float ArmStep { get; }
        public float Twist { get; }
        public int BarDepth { get; }
        /// <summary>The Universe level's canvas in GUI units (the galaxies stay at their places of data/galaxies.json on it at every screen size; the player drags it) and the box one galaxy's picture fills on it.</summary>
        public float UniverseW { get; }
        public float UniverseH { get; }
        public float GalaxyW { get; }
        public float GalaxyH { get; }
        public string UnchartedNote { get; }
        /// <summary>How far the systems of an irregular galaxy are shaken off their hexagon grid (in hexagon units, at most).</summary>
        public float Shake { get; }
        /// <summary>The words of the map in the game's voice (docs/design/09-world.md → Voice): short, plain, never a spoiler. What the data calls a thing, said to the player: the kind of a system, who holds it, what its rule does to you, the shape of a galaxy.</summary>
        public Word[] KindNames { get; }
        public Word[] OwnerNames { get; }
        public Word[] RuleTexts { get; }
        public Word[] ShapeNames { get; }
        /// <summary>A rule in a few words (the plate of a system's dangers) and the foes of data/foes.json by the name the plate says, strongest first (<see cref="SystemFacts.Danger"/>).</summary>
        public Word[] RuleNames { get; }
        public Word[] FoeNames { get; }
        /// <summary>How the enemies of a zone behave, in a few words (by zone id), and the zones where they attack the moment they see you.</summary>
        public Word[] FoeWords { get; }
        /// <summary>The same in one word, for a phone.</summary>
        public Word[] FoeWordsShort { get; }
        /// <summary>What to say of a zone with no enemies (by zone id).</summary>
        public Word[] QuietWords { get; }
        public string[] OnSight { get; }
        /// <summary>The foes (data/foes.json ids) whose ships stand for other players, as in an MMO: the plate's DANGER does not count them (the Mining crew). One entry here for each such kind of crew.</summary>
        public string[] OtherPlayers { get; }
        /// <summary>How hard the enemies of a galaxy are (data/galaxies.json enemies, a multiplier of their health and damage): up to each of <see cref="DangerSteps"/> (inclusive) the word of the same place in <see cref="DangerNames"/>, past the last the extra last word.</summary>
        public float[] DangerSteps { get; }
        public string[] DangerNames { get; }

        /// <summary>One word of a table: the data's id and what is said.</summary>
        public sealed class Word
        {
            public string Id { get; }
            public string Text { get; }
            public Word(Fields f) { Id = f.String("id"); Text = f.String("text"); }
        }

        public bool IsOtherPlayer(string foe) => System.Array.IndexOf(OtherPlayers, foe) >= 0;

        public string Kind(string id) => Say(KindNames, id, id);
        public string Owner(string id) => Say(OwnerNames, id, id.Length == 0 ? id : char.ToUpperInvariant(id[0]) + id.Substring(1));
        public string Rule(string id) => Say(RuleTexts, id, "");
        public string Shape(string id) => Say(ShapeNames, id, id);
        public string RuleName(string id) => Say(RuleNames, id, "");
        public string FoeWord(string zone, bool brief = false) => Say(brief ? FoeWordsShort : FoeWords, zone, "");
        public string QuietWord(string zone) => Say(QuietWords, zone, "");
        public bool AttackOnSight(string zone) => System.Array.IndexOf(OnSight, zone) >= 0;

        public string Danger(float enemies)
        {
            for (var i = 0; i < DangerSteps.Length; i++) if (enemies <= DangerSteps[i]) return DangerNames[i];
            return DangerNames[DangerSteps.Length];
        }

        static string Say(Word[] words, string id, string otherwise)
        {
            foreach (var w in words) if (w.Id == id) return w.Text;
            return otherwise;
        }

        public MapTuning(Fields f)
        {
            Id = f.String("id"); ZoomSeconds = f.Float("zoomSeconds"); ZoomDepth = f.Float("zoomDepth"); Dust = f.Int("dust");
            DotPitch = f.Float("dotPitch"); DotMax = f.Float("dotMax"); DotFull = f.Float("dotFull"); Twinkle = f.Float("twinkle"); TwinkleSeconds = f.Float("twinkleSeconds");
            if (!(ZoomDepth >= 1.5f && ZoomDepth <= 40f)) throw f.Bad("zoomDepth", $"is {ZoomDepth}, must be 1.5 to 40");
            if (!(DotPitch >= 3f && DotPitch <= 24f)) throw f.Bad("dotPitch", $"is {DotPitch}, must be 3 to 24 pixels");
            if (!(DotMax >= 1f && DotMax <= DotPitch)) throw f.Bad("dotMax", $"is {DotMax}, must be 1 pixel to dotPitch");
            if (!(DotFull >= 0.5f && DotFull <= 20f)) throw f.Bad("dotFull", $"is {DotFull}, must be 0.5 to 20");
            if (!(Twinkle >= 0f && Twinkle <= 1f)) throw f.Bad("twinkle", $"is {Twinkle}, must be 0 to 1");
            if (!(TwinkleSeconds >= 0.5f && TwinkleSeconds <= 60f)) throw f.Bad("twinkleSeconds", $"is {TwinkleSeconds}, must be 0.5 to 60 seconds");
            ArmStart = f.Float("armStart"); ArmStep = f.Float("armStep"); Twist = f.Float("twist"); BarDepth = f.Int("barDepth");
            var u = f.Floats("universe"); var g = f.Floats("galaxyBox");
            if (u.Length != 2 || !(u[0] >= 400f && u[0] <= 4000f && u[1] >= 300f && u[1] <= 4000f)) throw f.Bad("universe", $"must be [width, height], 400 to 4000 by 300 to 4000 units");
            if (g.Length != 2 || !(g[0] >= 100f && g[0] <= u[0] && g[1] >= 80f && g[1] <= u[1])) throw f.Bad("galaxyBox", $"must be [width, height], at least 100 by 80 units and inside the universe");
            UniverseW = u[0]; UniverseH = u[1]; GalaxyW = g[0]; GalaxyH = g[1];
            UnchartedNote = f.String("unchartedNote");
            Shake = f.Float("shake");
            KindNames = Words(f, "kindNames"); OwnerNames = Words(f, "ownerNames"); RuleTexts = Words(f, "ruleTexts"); ShapeNames = Words(f, "shapeNames");
            RuleNames = Words(f, "ruleNames"); FoeNames = Words(f, "foeNames");
            FoeWords = Words(f, "foeWords"); FoeWordsShort = Words(f, "foeWordsShort"); QuietWords = Words(f, "quietWords"); OnSight = f.Strings("onSight");
            OtherPlayers = f.Strings("otherPlayers");
            for (var i = 0; i < OtherPlayers.Length; i++)
                if (OtherPlayers[i].Length == 0 || System.Array.IndexOf(OtherPlayers, OtherPlayers[i]) != i) throw f.Bad("otherPlayers", $"has an empty or a doubled id \"{OtherPlayers[i]}\"");
            DangerSteps = f.Floats("dangerSteps"); DangerNames = f.Strings("dangerNames");
            if (!(Shake >= 0f && Shake <= 0.5f)) throw f.Bad("shake", $"is {Shake}, must be 0 to 0.5");
            if (DangerNames.Length != DangerSteps.Length + 1) throw f.Bad("dangerNames", $"has {DangerNames.Length} words, must be one more than dangerSteps ({DangerSteps.Length})");
            for (var i = 0; i < DangerSteps.Length; i++) if (!(DangerSteps[i] >= 0 && DangerSteps[i] <= 50)) throw f.Bad("dangerSteps", $"has {DangerSteps[i]}, must be 0 to 50");
            for (var i = 1; i < DangerSteps.Length; i++) if (!(DangerSteps[i] > DangerSteps[i - 1])) throw f.Bad("dangerSteps", $"must rise");
            if (!(ZoomSeconds >= 0f && ZoomSeconds <= 3f)) throw f.Bad("zoomSeconds", $"is {ZoomSeconds}, must be 0 to 3");
            if (!(ArmStart >= 0.5f && ArmStart <= 3f)) throw f.Bad("armStart", $"is {ArmStart}, must be 0.5 to 3");
            if (!(ArmStep >= 0.5f && ArmStep <= 3f)) throw f.Bad("armStep", $"is {ArmStep}, must be 0.5 to 3");
            if (!(Twist >= 0f && Twist <= 1.6f)) throw f.Bad("twist", $"is {Twist}, must be 0 to 1.6 radians");
            if (BarDepth < 0 || BarDepth > 4) throw f.Bad("barDepth", $"is {BarDepth}, must be 0 to 4");
            if (Dust < 200 || Dust > 8000) throw f.Bad("dust", $"is {Dust}, must be 200 to 8000");
        }

        static Word[] Words(Fields f, string name)
        {
            var words = f.Records(name, p => new Word(p));
            for (var i = 0; i < words.Length; i++)
                for (var j = 0; j < i; j++) if (words[i].Id == words[j].Id) throw f.Bad(name, $"has \"{words[i].Id}\" twice");
            return words;
        }

        public static Topic<MapTuning> Topic() => new Topic<MapTuning>("maptuning", f => new MapTuning(f));

        public static MapTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "maptuning.json: no entry \"default\"" });
        }
    }
}
