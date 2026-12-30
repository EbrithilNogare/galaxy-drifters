using System;
using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>What a map mark is: a ship in a colour, the station, or a <see cref="Goal"/> (a place an order sends the player to, with a name: the Map's System level draws it as a small named mark).</summary>
    public enum MapKind { Ship, Angry, Station, Ally, Goal, DeadStar }

    /// <summary>Something the map shows: where it is, how big (cells, from its middle), what it is and, for a <see cref="MapKind.Goal"/>, its name.</summary>
    public struct MapMark
    {
        public Vec2 Pos;
        public float Radius;
        public MapKind Kind;
        public string Name;
    }

    /// <summary>A zone as the GUI shows it: its name, its colour and the rule in a sentence (the Map screen's cards).</summary>
    public readonly struct ZoneInfo
    {
        public readonly string Name, Rule;
        public readonly Color32 Color;

        public ZoneInfo(string name, Color32 color, string rule) { Name = name; Color = color; Rule = rule; }
    }

    /// <summary>A body of the system the player is in, as the Map screen charts it: its name, its kind (rocky, terran, gas, belt), whether a station is at it,
    /// and where the chart draws it round the star on the play plane: <see cref="Orbit"/> cells from <see cref="SystemSketch.Middle"/> at <see cref="Angle"/> (radians from east toward north; NaN: a ring, the belt).</summary>
    public readonly struct SketchBody
    {
        public readonly string Name, Kind;
        public readonly float Orbit, Angle;
        public readonly bool Station;

        public SketchBody(string name, string kind, bool station, float orbit, float angle) { Name = name; Kind = kind; Station = station; Orbit = orbit; Angle = angle; }
    }

    /// <summary>A system's ore field (the Map colours the rocks by its ore): its system (an id of data/starmap.json) and the ores (ids of data/resources.json).</summary>
    public readonly struct FieldSketch
    {
        public readonly string System;
        public readonly string[] Ores;

        public FieldSketch(string system, string[] ores) { System = system; Ores = ores; }
    }

    /// <summary>The system the player is in (its id is the id of data/starmap.json), its name and its bodies, and its circle on the play plane (<see cref="Middle"/>, the star, and <see cref="Radius"/> in cells).</summary>
    public sealed class SystemSketch
    {
        public string Id, Name;
        public Vec2 Middle;
        public float Radius;
        /// <summary>The middle is a black hole, not a star: the Map draws a dark disc with a lit rim there.</summary>
        public bool Hole;
        /// <summary>There is no sun and no black hole in the middle: the Map draws nothing there.</summary>
        public bool Sunless;
        /// <summary>The light of the system's sun: its middle and its glow (alpha 0: not said, a warm yellow star).</summary>
        public Color32 StarCore, StarGlow;
        public SketchBody[] Bodies = System.Array.Empty<SketchBody>();
    }

    /// <summary>The pilot's rank at a level, as the level badge draws it (data/ranks.json, the Levels feature): the star class (its letter, name, colour, how big its star is, 0 to 1, and its shape, "" = the plain star)
    /// and the step inside the class (1 to <see cref="Steps"/>), counted by small stars on the orbit round it. <see cref="Draw"/> puts it on a badge's star.</summary>
    public readonly struct RankMark
    {
        public readonly string Letter, Name;
        public readonly Color32 Color;
        public readonly float Size;
        public readonly int Step, Steps;
        public readonly string Shape;

        public RankMark(string letter, string name, Color32 color, float size, int step, int steps, string shape = "") { Letter = letter; Name = name; Color = color; Size = size; Step = step; Steps = steps; Shape = shape; }
        public void Draw(GD.UI.RankStar star) => star.Set(Color, Size, Step, Steps, Shape);
    }

    /// <summary>The HP and the shield of a ship now and at most (the feature that fights puts them on <see cref="HudSlots.Vitals"/>): the bars of a pilot's tag. A <see cref="ShieldMax"/> of 0: no shield.</summary>
    public readonly struct VitalsMark
    {
        public readonly float Hp, HpMax, Shield, ShieldMax;

        public VitalsMark(float hp, float hpMax, float shield, float shieldMax) { Hp = hp; HpMax = hpMax; Shield = shield; ShieldMax = shieldMax; }
    }

    /// <summary>The HP and shield of a ship, or null when no feature gives that ship any.</summary>
    public delegate VitalsMark? VitalsReader(Simulation sim, int id);

    /// <summary>A number of the status block: its value and its most, or null when the player has none of it.</summary>
    public delegate (float value, float max)? StatReader(Simulation sim, int player);
    public delegate void MapSource(Simulation sim, int player, List<MapMark> into);
    public delegate void FlagSource(Simulation sim, int player, List<OrderFlag> into);
    public delegate string LineReader(Simulation sim, int player);
    /// <summary>Fills the inside of a menu screen: its rect (art pixels, top-left corner at the rect's) and whether it is a phone.</summary>
    public delegate void ScreenFill(RectTransform content, bool big);

    /// <summary>A section of the Settings screen: its id, the name in the list and, for a section that brings its own inside (the Debug menu), what fills it (null: the HUD's screen of the same id).</summary>
    public readonly struct SettingsSection
    {
        public readonly string Id, Title;
        public readonly ScreenFill Fill;

        public SettingsSection(string id, string title, ScreenFill fill) { Id = id; Title = title; Fill = fill; }
    }

    /// <summary>The sections of the Settings screen that plugins add (the Debug menu starts itself and nothing refers to it, so it cannot use the HUD's slots): by id, a second add of the same id replaces the first.</summary>
    public static class SettingsSections
    {
        static readonly List<SettingsSection> Plugins = new List<SettingsSection>();

        public static IReadOnlyList<SettingsSection> All => Plugins;

        /// <summary>How high a button a phone's finger taps is at least, in art pixels (data/hud.json phoneTapMin): the Settings screen sets it for the plugins' sections, which have no data of their own.</summary>
        public static int TapMin { get; set; } = 56;

        /// <summary>The game's data, for a plugin section that reads some of it (the Debug menu's load test): the Settings feature sets it when the game starts; null in a scene with no game.</summary>
        public static GD.Data.DataSet Data { get; set; }

        public static void Add(string id, string title, ScreenFill fill)
        {
            Plugins.RemoveAll(s => s.Id == id);
            Plugins.Add(new SettingsSection(id, title, fill));
        }

        public static void Remove(string id) => Plugins.RemoveAll(s => s.Id == id);
    }

    /// <summary>The places on the in-flight GUI where a feature puts what it owns (docs/architecture.md → Features): Combat its HP, shield and who is angry, Mining the cargo, Sol the
    /// place and the station, later features their screens. The HUD feature (Features/Hud) draws what is here and nothing more, so a feature that is removed takes its part of the GUI
    /// with it, and the HUD does not know any feature. The View reads <c>Driver.Sim</c> afresh every frame, so a reader gets the Sim each time.</summary>
    public sealed partial class HudSlots
    {
        /// <summary>The numbers of the status block: the bars and the level and lode.</summary>
        public const string Hp = "hp", Shield = "shield", Energy = "energy", Cargo = "cargo", Xp = "xp", Level = "level", Lode = "lode", Antimatter = "antimatter";

        /// <summary>The rank of a level (the feature that owns levels puts it here); null = no ranks in the game: the badge shows the number alone.</summary>
        public Func<int, RankMark?> Rank { get; set; }

        /// <summary>The HP and shield of any ship that has them (the feature that fights puts it here); null = no feature says: the tags over the pilots draw no bars. A ship it gives nothing for (the friendly pilots, never fought) gets no bars either.</summary>
        public VitalsReader Vitals { get; set; }

        /// <summary>The ship the player has marked or aims at, 0 for none (the feature that fights puts it here): the label over that ship shows its bars. Null = no feature says: no bars.</summary>
        public Func<int> Focused { get; set; }

        readonly Dictionary<string, StatReader> stats = new Dictionary<string, StatReader>();
        readonly List<Func<Simulation, int, bool>> angry = new List<Func<Simulation, int, bool>>();
        readonly List<MapSource> sources = new List<MapSource>();
        readonly List<LineReader> lines = new List<LineReader>();
        readonly List<bool> under = new List<bool>();
        readonly Dictionary<string, ScreenFill> screens = new Dictionary<string, ScreenFill>();
        readonly List<SettingsSection> sections = new List<SettingsSection>();
        readonly Dictionary<string, ScreenRack> racks = new Dictionary<string, ScreenRack>();
        readonly List<string> bottomIds = new List<string>();
        readonly Dictionary<string, float> bottoms = new Dictionary<string, float>();
        readonly Dictionary<string, List<Func<Simulation, int, bool>>> badges = new Dictionary<string, List<Func<Simulation, int, bool>>>();

        /// <summary>How high a button a phone's finger taps is at least, in art pixels (data/hud.json phoneTapMin): the HUD sets it, a feature's screen reads it.</summary>
        public int TapMin { get; set; } = 56;

        /// <summary>The name of the place and its zone colour (below the map and its border); null = no place.</summary>
        public string PlaceName { get; private set; }
        public Color32 PlaceColor { get; private set; }

        /// <summary>The feature that owns a number puts it here; the same id again replaces the earlier reader.</summary>
        public void Stat(string id, StatReader read) => stats[id] = read;

        public (float value, float max)? ReadStat(string id, Simulation sim, int player) => stats.TryGetValue(id, out var read) ? read(sim, player) : null;

        /// <summary>A ship the map draws in orange instead of grey.</summary>
        public void Angry(Func<Simulation, int, bool> isAngry) => angry.Add(isAngry);

        public bool IsAngry(Simulation sim, int id)
        {
            for (int i = 0; i < angry.Count; i++) if (angry[i](sim, id)) return true;
            return false;
        }

        /// <summary>Things the map shows besides the ships (the station).</summary>
        public void Map(MapSource source) => sources.Add(source);

        public void CollectMarks(Simulation sim, int player, List<MapMark> into)
        {
            for (int i = 0; i < sources.Count; i++) sources[i](sim, player, into);
        }

        /// <summary>A line of small text under the status block (the salvage); an empty string shows nothing. <paramref name="detail"/>: it belongs to the line above it (a goal under its order): closer to it and in the quieter colour.</summary>
        public void Line(LineReader read, bool detail = false) { lines.Add(read); under.Add(detail); }
        public bool IsDetail(int index) => under[index];

        public int LineCount => lines.Count;

        /// <summary>Where the features' small lines end: the y of the bottom of the last one, in GUI units from the top of the screen (the HUD sets it when it builds; 0 until then). A feature that puts its own card under the lines reads it.</summary>
        public float LinesBottom { get; set; }
        public string ReadLine(int index, Simulation sim, int player) => lines[index](sim, player);

        public void Place(string name, Color32 color) { PlaceName = name; PlaceColor = color; }

        readonly Dictionary<string, ZoneInfo> zones = new Dictionary<string, ZoneInfo>();

        /// <summary>The zones of the game (the feature that owns them tells the GUI once): the Map screen colours and explains a system by its zone.</summary>
        public void Zone(string id, string name, Color32 color, string rule) => zones[id] = new ZoneInfo(name, color, rule);

        public bool TryZone(string id, out ZoneInfo zone) => zones.TryGetValue(id, out zone);

        /// <summary>Where the ship is flying to (the feature that flies ships puts it here; null: it flies nowhere, or no feature says): the Map draws the course.</summary>
        public Func<Simulation, int, Vec2?> Course { get; set; }

        /// <summary>A panel at the bottom centre of the flight screen (the daily reward, the jump key) says how much of the bottom it takes now: GUI units up from the bottom edge, its gap included; 0 while it is not shown. Panels stack in the
        /// order they first said it, the first lowest (<see cref="BottomUnder"/>), so two never overlap and none knows the other.</summary>
        public void Bottom(string id, float height)
        {
            if (!bottoms.ContainsKey(id)) bottomIds.Add(id);
            bottoms[id] = height > 0f ? height : 0f;
        }

        /// <summary>How much of the bottom the panels before <paramref name="id"/> take now (0 for the first): it stands on them.</summary>
        public float BottomUnder(string id)
        {
            var sum = 0f;
            foreach (var other in bottomIds) { if (other == id) break; sum += bottoms[other]; }
            return sum;
        }

        /// <summary>Why the player cannot jump to the neighbour system with this id (no drive yet, no way charted, no fuel cell); null: they can, from the arc that faces it. The feature that jumps puts it here; null: no such feature.</summary>
        public Func<Simulation, int, string, string> JumpNote { get; set; }

        /// <summary>Where to fly for a jump to the neighbour system with this id: a point of the arc that faces it (sim, player, system); null: no arc leads there. The feature that jumps puts it here.</summary>
        public Func<Simulation, int, string, Vec2?> JumpCourse { get; set; }

        /// <summary>Why the Map shows the player no rocks (the words it says about it), or null: it shows them. The feature that teaches it puts it here; none: they are shown.</summary>
        public Func<Simulation, int, string> RocksHidden { get; set; }

        /// <summary>The system the skill Earth and back takes the player to now (Earth's; at Earth the one they came from), or null; and the order that starts it. The feature that jumps puts them here.</summary>
        public Func<Simulation, int, string> FarJump { get; set; }
        public Action FarPress { get; set; }

        /// <summary>How many jumps (= fuel cells) lead from the system the player is in to the system with this id (the feature that charts the stars puts it here; null: none says). 0: it is here; -1: no way (another galaxy, unknown).</summary>
        public Func<string, int> JumpsTo { get; set; }

        /// <summary>The steps of the player's orders that are in a star system (the feature that gives orders adds a source; none: no flags): the Universe map plants a flag on each system that holds one.</summary>
        public void Flags(FlagSource source) => flagSources.Add(source);

        readonly List<FlagSource> flagSources = new List<FlagSource>();

        public void CollectFlags(Simulation sim, int player, List<OrderFlag> into)
        {
            for (int i = 0; i < flagSources.Count; i++) flagSources[i](sim, player, into);
        }

        /// <summary>The system the player is in and what is in it (null: the game does not say).</summary>
        public SystemSketch Here { get; private set; }

        public void SystemHere(SystemSketch sketch) => Here = sketch;

        readonly List<FieldSketch> fields = new List<FieldSketch>();

        /// <summary>The ore fields of the game's systems (the feature that makes the rocks tells the GUI once).</summary>
        public void Field(FieldSketch field) => fields.Add(field);

        public IReadOnlyList<FieldSketch> Fields => fields;

        /// <summary>The screen of a menu button (the id of the HUD's menu: Fit, Lab, Missions, Settings, Trade, Garage; Achievements and Account are screens inside Settings, see <see cref="Section"/>). A button with none shows an empty frame; with a <paramref name="wish"/> the panel is that size, else full.</summary>
        public void Screen(string id, ScreenFill fill, ScreenWish wish = null) { screens[id] = fill; Wish(id, wish); }

        /// <summary>True while a screen is being filled because it was just opened, not because it is made again (a resize): a screen that starts fresh each time asks it.</summary>
        public bool Opening { get; set; }

        readonly System.Collections.Generic.HashSet<string> halves = new System.Collections.Generic.HashSet<string>();
        /// <summary>On a desktop this screen's window is half the screen (user, 2026-12-23), never smaller than what menus are laid out for: a larger UI scale makes it grow up to the whole screen. With a wish of its own only the width is halved. A phone keeps it whole.</summary>
        public void Half(string id) => halves.Add(id);
        public bool IsHalf(string id) => halves.Contains(id);

        /// <summary>The Settings screen lists this screen as one of its sections (Achievements, Account): <paramref name="screenId"/> is a screen made with <see cref="Screen"/>, <paramref name="title"/> its name in the list.</summary>
        public void Section(string screenId, string title) { if (!sections.Exists(s => s.Id == screenId)) sections.Add(new SettingsSection(screenId, title, null)); }

        public IReadOnlyList<SettingsSection> Sections => sections;

        /// <summary>Fills the rack in the room of the menu screen of this id (one feature per screen: the last wins).</summary>
        public void Rack(string screenId, ScreenRack rack) => racks[screenId] = rack;

        /// <summary>What a feature put on the rack of this screen (null: nothing).</summary>
        public ScreenRack RackOf(string screenId) => racks.TryGetValue(screenId, out var rack) ? rack : null;

        public ScreenFill ScreenOf(string id) => screens.TryGetValue(id, out var fill) ? fill : null;

        /// <summary>A small dot on the menu button of this screen while <paramref name="says"/> is true (the Lab: something finished). Several features may add one to the same button; any true one lights it.</summary>
        public void Badge(string screenId, Func<Simulation, int, bool> says)
        {
            if (!badges.TryGetValue(screenId, out var list)) badges[screenId] = list = new List<Func<Simulation, int, bool>>();
            list.Add(says);
        }

        public bool HasBadge(string screenId, Simulation sim, int player)
        {
            if (!badges.TryGetValue(screenId, out var list)) return false;
            for (int i = 0; i < list.Count; i++) if (list[i](sim, player)) return true;
            return false;
        }
    }
}
