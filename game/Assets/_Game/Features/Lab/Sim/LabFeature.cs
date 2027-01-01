using System;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lab.Sim
{
    /// <summary>The lab feature (task lab-sim; docs/design/10-lab.md): four gas collectors, a crafter that makes fuel cells and module parts, a research desk, a cell store and a queue rack, all upgraded with gas and lode, all working in
    /// real time, also while the game is closed (up to 8 hours). Commands (entity = the ship, the argument after the colon; use the helpers): <see cref="UpgradeOf"/>, <see cref="CraftOf"/>, <see cref="UnqueueOf"/>, <see cref="StudyOf"/>,
    /// <see cref="BookOf"/>, <see cref="DropOf"/> and <see cref="AwayOf"/>. What it gives the rest of the game is Core's <see cref="Cells"/> and <see cref="ModuleParts"/>; what it reads is Core's <see cref="Rank"/>, <see cref="Place"/> and <see cref="Wallet"/>
    /// (written by Levels, Sol and Trade, when they are in the game). Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View comes with the next task. The save: LabFeature.Save.cs.</summary>
    public static partial class LabFeature
    {
        /// <summary><c>lab.upgrade:&lt;collector gas id or crafter, desk, rack, store&gt;</c>: start the next level of that part (one upgrade at a time in the whole lab).</summary>
        public const string Upgrade = "lab.upgrade";
        /// <summary><c>lab.craft:&lt;recipe id&gt;</c>: queue one job (the screen sends it again for an amount); its gas is paid now.</summary>
        public const string Craft = "lab.craft";
        /// <summary><c>lab.unqueue:&lt;index&gt;</c>: take a job out (0 is the one crafting); its gas comes back.</summary>
        public const string Unqueue = "lab.unqueue";
        /// <summary><c>lab.study:&lt;research id&gt;</c>: start a topic (one at a time).</summary>
        public const string Study = "lab.study";
        /// <summary><c>lab.book:&lt;language id&gt;</c>: the player got the book of an alien language, which lets that topic start. Features/Books sends it with the last piece.</summary>
        public const string Book = "lab.book";
        /// <summary><c>lab.drop:&lt;resource id&gt;</c>: the player got one alien drop, which lets its topic start. The game itself looks at the drops lying with the salvage (LabSystem.Drops); this is for tests and tools.</summary>
        public const string Drop = "lab.drop";
        /// <summary><c>lab.away:&lt;seconds&gt;</c>: a tool for tests, scenarios and pictures: the lab works through that long, at most <see cref="LabTuning.OfflineHours"/> hours of it. The game does not send it: a load runs the time since the save, and a running game follows the clock (<see cref="LabRoom.KeepUp"/>).</summary>
        public const string Away = "lab.away";
        /// <summary><c>lab.fill:gas</c>: a debug tool: every gas tank full.</summary>
        public const string Fill = "lab.fill";
        /// <summary>Something finished in the lab (a craft, an upgrade, a research, a collector that opened): entity = the ship, value = how many things have finished so far.</summary>
        public const string Finished = "lab.finished";

        public static string UpgradeOf(string part) => Upgrade + ":" + part;
        public static string CraftOf(string recipe) => Craft + ":" + recipe;
        public static string UnqueueOf(int index) => Unqueue + ":" + index.ToString(CultureInfo.InvariantCulture);
        public static string StudyOf(string topic) => Study + ":" + topic;
        public static string BookOf(string language) => Book + ":" + language;
        public static string DropOf(string resource) => Drop + ":" + resource;
        public static string AwayOf(long seconds) => Away + ":" + seconds.ToString(CultureInfo.InvariantCulture);

        public static Topic[] Topics() => new Topic[] { Gas.Topic(), Machine.Topic(), Recipe.Topic(), Research.Topic(), LabTuning.Topic(), LabLook.Topic() };

        /// <param name="rule">The rule of the system the game is in (data/systemrules.json, "" for none): some research works only under one.</param>
        public static ISystem[] Systems(DataSet data, string rule = "") => new ISystem[] { new LabSystem(data, rule) };

        /// <summary>The lab of a ship, or null (no lab in the game, or the ship has none yet: it is given on the first tick).</summary>
        public static LabRoom RoomOf(World world, int ship)
        {
            var labs = world.Find<Laboratory>();
            return labs != null && labs.Has(ship) ? labs.Get(ship).Room : null;
        }
    }
}
