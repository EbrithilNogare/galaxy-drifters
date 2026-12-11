using System;
using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    public enum MapKind { Ship, Angry, Station }

    /// <summary>Something the map shows: where it is, how big (cells, from its middle) and what it is.</summary>
    public struct MapMark
    {
        public Vec2 Pos;
        public float Radius;
        public MapKind Kind;
    }

    /// <summary>A number of the status block: its value and its most, or null when the player has none of it.</summary>
    public delegate (float value, float max)? StatReader(Simulation sim, int player);
    public delegate void MapSource(Simulation sim, int player, List<MapMark> into);
    public delegate string LineReader(Simulation sim, int player);
    /// <summary>Fills the inside of a menu screen: its rect (art pixels, top-left corner at the rect's) and whether it is a phone.</summary>
    public delegate void ScreenFill(RectTransform content, bool big);

    /// <summary>The places on the in-flight GUI where a feature puts what it owns (docs/architecture.md → Features): Combat its HP, shield and who is angry, Mining the cargo, Sol the
    /// place and the station, later features their screens. The HUD feature (Features/Hud) draws what is here and nothing more, so a feature that is removed takes its part of the GUI
    /// with it, and the HUD does not know any feature. The View reads <c>Driver.Sim</c> afresh every frame, so a reader gets the Sim each time.</summary>
    public sealed class HudSlots
    {
        /// <summary>The numbers of the status block: the bars and the level and coins.</summary>
        public const string Hp = "hp", Shield = "shield", Cargo = "cargo", Xp = "xp", Level = "level", Coins = "coins";

        readonly Dictionary<string, StatReader> stats = new Dictionary<string, StatReader>();
        readonly List<Func<Simulation, int, bool>> angry = new List<Func<Simulation, int, bool>>();
        readonly List<MapSource> sources = new List<MapSource>();
        readonly List<LineReader> lines = new List<LineReader>();
        readonly Dictionary<string, ScreenFill> screens = new Dictionary<string, ScreenFill>();
        readonly Dictionary<string, List<Func<Simulation, int, bool>>> badges = new Dictionary<string, List<Func<Simulation, int, bool>>>();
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

        /// <summary>A line of small text under the status block (the salvage); an empty string shows nothing.</summary>
        public void Line(LineReader read) => lines.Add(read);

        public int LineCount => lines.Count;
        public string ReadLine(int index, Simulation sim, int player) => lines[index](sim, player);

        public void Place(string name, Color32 color) { PlaceName = name; PlaceColor = color; }

        /// <summary>The screen of a menu button (the id of the HUD's menu: Fit, Lab, Missions, Achievements, Account, Trade, Garage). A button with none shows an empty frame.</summary>
        public void Screen(string id, ScreenFill fill) => screens[id] = fill;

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
