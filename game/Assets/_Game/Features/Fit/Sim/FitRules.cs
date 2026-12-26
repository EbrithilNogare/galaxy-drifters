using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Fit.Sim
{
    /// <summary>The numbers of fitting, data/fit.json (one entry, "default"; design/gdd-data.js → shipRules): the built-in power is
    /// <see cref="PowerBase"/> + <see cref="PowerPerSlot"/> for every engine and laser slot, the built-in battery <see cref="Energy"/>, and with an empty battery modules never run slower than <see cref="MinPower"/>.
    /// <see cref="ViewAngle"/> is only for the Fit screen's 3D camera (its View reads it).</summary>
    public sealed class FitTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public float PowerBase { get; }
        public float PowerPerSlot { get; }
        public float Energy { get; }
        public float MinPower { get; }
        /// <summary>How high the Fit screen's camera looks from, in degrees above the horizon (90 = straight down; 80 = nearly top-down, the ship's shape still reads).</summary>
        public float ViewAngle { get; }

        public FitTuning(Fields f)
        {
            Id = f.String("id"); PowerBase = f.Float("powerBase"); PowerPerSlot = f.Float("powerPerSlot"); Energy = f.Float("energy"); MinPower = f.Float("minPower"); ViewAngle = f.Float("viewAngle");
            if (!(PowerBase >= 0 && PowerBase <= 50)) throw f.Bad("powerBase", $"is {PowerBase}, must be 0 to 50");
            if (!(PowerPerSlot >= 0 && PowerPerSlot <= 50)) throw f.Bad("powerPerSlot", $"is {PowerPerSlot}, must be 0 to 50");
            if (!(Energy >= 0 && Energy <= 1000)) throw f.Bad("energy", $"is {Energy}, must be 0 to 1000");
            if (!(MinPower > 0 && MinPower <= 1)) throw f.Bad("minPower", $"is {MinPower}, must be above 0 and at most 1");
            if (!(ViewAngle >= 30 && ViewAngle <= 90)) throw f.Bad("viewAngle", $"is {ViewAngle}, must be 30 to 90 degrees above the horizon");
        }

        public static Topic<FitTuning> Topic() => new Topic<FitTuning>("fit", f => new FitTuning(f));
    }

    /// <summary>What a ship with a fitting makes of it (tools/ship-rules.js → stats): the numbers the rest of the game reads (<see cref="Stats"/>) and the power figures of the Fit screen.
    /// <see cref="Low"/> is how fast modules run once the battery is empty (1 = full speed); <see cref="Used"/> of <see cref="Cells"/> inner cells are taken. <see cref="ShipStats.Speed"/> is the fitted thrust over the class's mass (<see cref="ShipSpeeds.Of"/>): 0 with no engine.</summary>
    public struct FitReport
    {
        public ShipStats Stats;
        public float Supply, Use, Energy, Low;
        public int Cells, Used;
    }

    /// <summary>The rules of fitting, ported from tools/ship-rules.js (place, remove, stats), plain functions over the data. A fitting is a list of <see cref="Placed"/>, each with the cell of its anchor
    /// (<see cref="ShipShape"/>: the inner grid floor by floor and row by row, then the engine slots, then the laser slots). Every check answers null when it is fine or the reason, in the words the Fit screen shows.</summary>
    public sealed partial class FitRules
    {
        readonly Dictionary<string, ModuleKind> modules = new Dictionary<string, ModuleKind>();
        readonly Dictionary<int, Mark> marks = new Dictionary<int, Mark>();
        readonly Dictionary<string, ShipClass> ships = new Dictionary<string, ShipClass>();
        readonly FitTuning tuning;

        public FitRules(DataSet data)
        {
            foreach (var m in data.Get(ModuleKind.Topic())) modules[m.Id] = m;
            foreach (var m in data.Get(Mark.Topic())) marks[m.Number] = m;
            foreach (var s in data.Get(Ships.Topic())) ships[s.Id] = s;
            foreach (var t in data.Get(FitTuning.Topic())) if (t.Id == FitTuning.Default) tuning = t;
            if (tuning == null) throw new DataException(new[] { "fit.json: no entry \"default\"" });
            var problems = new List<string>();
            foreach (var m in modules.Values)
                if (m.Factors != null && m.Factors.Count != marks.Count) problems.Add($"modules.json: {m.Id} has {m.Factors.Count} factors, but there are {marks.Count} marks");
            if (problems.Count > 0) throw new DataException(problems);
        }

        public ModuleKind Module(string id) => modules.TryGetValue(id, out var m) ? m : null;
        public Mark MarkOf(int number) => marks.TryGetValue(number, out var m) ? m : null;
        public ShipClass Ship(string id) => ships.TryGetValue(id, out var s) ? s : null;
        public IEnumerable<ModuleKind> Modules => modules.Values;
        public IEnumerable<Mark> Marks => marks.Values;
        public FitTuning Tuning => tuning;

        /// <summary>Cells across and down a placed module takes (turned swaps them).</summary>
        public (int w, int h) Size(in Placed p)
        {
            var (w, h) = marks[p.Mark].SizeFor(modules[p.Module]);
            return p.Turned ? (h, w) : (w, h);
        }

        /// <summary>Which kind of slot a cell of the ship is, or null when it is no cell.</summary>
        public static SlotKind? KindOf(in ShipShape shape, int cell)
        {
            if (shape.Has(SlotKind.Inner, cell)) return SlotKind.Inner;
            if (shape.Has(SlotKind.Engine, cell)) return SlotKind.Engine;
            if (shape.Has(SlotKind.Outer, cell)) return SlotKind.Outer;
            return null;
        }

        /// <summary>Where an inner cell is: floor, column, row.</summary>
        public static (int f, int x, int y) Where(in ShipShape shape, int cell)
        {
            var per = shape.W * shape.H;
            var r = cell % per;
            return (cell / per, r % shape.W, r / shape.W);
        }

        bool Covers(in ShipShape shape, in Placed p, int cell)
        {
            if (p.Cell == cell) return true;
            if (modules[p.Module].Kind != SlotKind.Inner || !shape.Has(SlotKind.Inner, cell)) return false;
            var (f, x, y) = Corner(shape, p);
            var (cf, cx, cy) = Where(shape, cell);
            var (w, h) = Size(p);
            return cf == f && cx >= x && cx < x + w && cy >= y && cy < y + h && modules[p.Module].Fills(cx - x, cy - y, p.Turned);
        }

        /// <summary>The index of the module that covers a cell, or -1.</summary>
        public int At(in ShipShape shape, List<Placed> fitting, int cell)
        {
            for (int i = 0; i < fitting.Count; i++) if (Covers(shape, fitting[i], cell)) return i;
            return -1;
        }

        /// <summary>Every index of the modules whose cells overlap those of <paramref name="p"/> (a module on the same slot, or inner cells it would cover).</summary>
        List<int> Overlapping(in ShipShape shape, List<Placed> fitting, in Placed p)
        {
            var found = new List<int>();
            var kind = modules[p.Module].Kind;
            if (kind != SlotKind.Inner) { var i = At(shape, fitting, p.Cell); if (i >= 0) found.Add(i); return found; }
            var (f, x, y) = Corner(shape, p);
            var (w, h) = Size(p);
            for (int i = 0; i < fitting.Count; i++)
            {
                if (modules[fitting[i].Module].Kind != SlotKind.Inner) continue;
                var (qf, qx, qy) = Corner(shape, fitting[i]);
                var (qw, qh) = Size(fitting[i]);
                if (qf == f && Share(p, x, y, w, h, fitting[i], qx, qy, qw, qh)) found.Add(i);
            }
            return found;
        }

        /// <summary>Does the module go in that cell: the right kind of slot, inside the grid? It does not look at what is there.</summary>
        public string Geometry(in ShipShape shape, in Placed p)
        {
            var kind = modules[p.Module].Kind;
            var at = KindOf(shape, p.Cell);
            if (at != kind) return kind == SlotKind.Inner ? "This goes inside the ship." : kind == SlotKind.Outer ? "Lasers go outside." : "This goes in an engine slot.";
            if (kind != SlotKind.Inner) return null;
            var (f, x, y) = Corner(shape, p);
            var (w, h) = Size(p);
            return x >= 0 && y >= 0 && x + w <= shape.W && y + h <= shape.H && f < shape.Floors ? null : "Not enough space there.";
        }

        /// <summary>Copies of a module not yet used in this fitting.</summary>
        public static int Free(ModuleStock stock, List<Placed> fitting, string module, int mark)
        {
            var used = 0;
            foreach (var p in fitting) if (p.Module == module && p.Mark == mark) used++;
            return stock.Count(module, mark) - used;
        }

        /// <summary>Puts a module at a cell of a fitting made on <paramref name="next"/> (a copy the caller keeps only when this answers null): what is under it goes back to the stock (a swap).
        /// More than one module under it is no swap: "Not enough space".</summary>
        public string Put(in ShipShape shape, ModuleStock stock, List<Placed> next, in Placed p)
        {
            if (!modules.ContainsKey(p.Module)) return "There is no such module.";
            if (!marks.ContainsKey(p.Mark)) return "There is no such level.";
            var no = Geometry(shape, p);
            if (no != null) return no;
            var under = Overlapping(shape, next, p);
            if (under.Count > 1) return "Not enough space there.";
            if (under.Count == 1) next.RemoveAt(under[0]);
            var name = modules[p.Module].Name + " " + marks[p.Mark].Name;
            if (stock.Count(p.Module, p.Mark) <= 0) return "You do not own a " + name + " yet.";
            if (Free(stock, next, p.Module, p.Mark) < 1) return "Every " + name + " you own is already on this ship. Buy another one.";
            next.Add(p);
            return null;
        }

        /// <summary>A saved module, when it still fits as it was placed (a module and level the data knows, the right slot, nothing under it, a copy owned and free): added to <paramref name="next"/>, true. No swap.</summary>
        public bool Keep(in ShipShape shape, ModuleStock stock, List<Placed> next, in Placed p) =>
            modules.ContainsKey(p.Module) && marks.ContainsKey(p.Mark) && Geometry(shape, p) == null && Overlapping(shape, next, p).Count == 0
            && Free(stock, next, p.Module, p.Mark) >= 1 && Add(next, p);

        static bool Add(List<Placed> next, in Placed p) { next.Add(p); return true; }

        /// <summary>Like <see cref="Put"/> for a tap on a cell of the grid, as tools/ship-rules.js does: when the module is not turned and does not go with its first cell on that cell, it tries every
        /// way it could cover the cell, unturned first and then turned (only a module that is not square can be turned). The first that fits is kept on <paramref name="next"/>.</summary>
        public string PutAround(in ShipShape shape, ModuleStock stock, List<Placed> next, in Placed p)
        {
            var copy = new List<Placed>(next);
            var first = Put(shape, stock, copy, p);
            if (first == null) { next.Clear(); next.AddRange(copy); return null; }
            if (p.Turned || !modules.TryGetValue(p.Module, out var kind) || kind.Kind != SlotKind.Inner || !shape.Has(SlotKind.Inner, p.Cell)) return first;
            var (f, cx, cy) = Where(shape, p.Cell);
            var (w, h) = Size(p);
            for (var turned = 0; turned < (w == h && kind.Cells == null ? 1 : 2); turned++)
            {
                var (tw, th) = turned == 0 ? (w, h) : (h, w);
                var (ax, ay) = kind.Anchor(turned == 1);
                for (var v = 0; v < th; v++)
                    for (var u = 0; u < tw; u++)
                    {
                        int x = cx - u, y = cy - v;
                        if (x < 0 || y < 0 || x + tw > shape.W || y + th > shape.H || (u == ax && v == ay && turned == 0) || !kind.Fills(u, v, turned == 1)) continue;
                        copy = new List<Placed>(next);
                        if (Put(shape, stock, copy, new Placed(p.Module, p.Mark, shape.W * shape.H * f + (y + ay) * shape.W + x + ax, turned == 1)) != null || copy.Count != next.Count + 1) continue;   // only free places: a swap is the plain try above
                        next.Clear(); next.AddRange(copy);
                        return null;
                    }
            }
            return first;
        }

        /// <summary>For the shop (through Core's <see cref="Spare"/>): each module and mark that, with one more copy owned, would go in a free place or replace a fitted module of another kind
        /// or of a lower mark. The same module at the same or a higher mark is no use; neither is one with no place for it.</summary>
        public ModuleStock Useful(in ShipShape shape, ModuleStock stock, List<Placed> fitting)
        {
            var found = new ModuleStock();
            foreach (var m in modules.Values)
                foreach (var mark in marks.Values)
                {
                    var plus = new ModuleStock();
                    for (int i = 0; i < stock.Entries; i++) plus.Add(stock.At(i).Module, stock.At(i).Mark, stock.At(i).Count);
                    plus.Add(m.Id, mark.Number, 1);
                    var cells = m.Kind == SlotKind.Inner ? shape.Inner : m.Kind == SlotKind.Engine ? shape.Engines : shape.Outer;
                    var from = m.Kind == SlotKind.Inner ? 0 : m.Kind == SlotKind.Engine ? shape.Inner : shape.Inner + shape.Engines;
                    for (var cell = from; cell < from + cells; cell++)
                    {
                        var test = new List<Placed>(fitting);
                        var at = new Placed(m.Id, mark.Number, cell);
                        if (Geometry(shape, at) != null) continue;
                        var under = Overlapping(shape, fitting, at);
                        if (under.Count > 1 || (under.Count == 1 && fitting[under[0]].Module == m.Id && fitting[under[0]].Mark >= mark.Number)) continue;
                        if (Put(shape, plus, test, at) != null) continue;
                        found.Add(m.Id, mark.Number, 1);
                        break;
                    }
                }
            return found;
        }

        /// <summary>The module at a cell leaves the fitting (<paramref name="next"/>).</summary>
        public string Take(in ShipShape shape, List<Placed> next, int cell)
        {
            var i = At(shape, next, cell);
            if (i < 0) return "There is nothing there.";
            next.RemoveAt(i);
            return null;
        }

        /// <summary>Moves the module at <paramref name="from"/> so that its anchor sits at <paramref name="to"/>; one that is in the way goes to the cell the first one left (a swap). Nothing is kept unless both fit.</summary>
        public string Move(in ShipShape shape, List<Placed> next, int from, int to)
        {
            var i = At(shape, next, from);
            if (i < 0) return "There is nothing there.";
            var moving = next[i];
            next.RemoveAt(i);
            var there = new Placed(moving.Module, moving.Mark, to, moving.Turned);
            var no = Geometry(shape, there);
            if (no != null) return no;
            var under = Overlapping(shape, next, there);
            if (under.Count > 1) return "Not enough space there.";
            Placed? other = null;
            if (under.Count == 1) { other = next[under[0]]; next.RemoveAt(under[0]); }
            next.Add(there);
            if (other == null) return null;
            var back = new Placed(other.Value.Module, other.Value.Mark, moving.Cell, other.Value.Turned);
            no = Geometry(shape, back);
            if (no != null) return no;
            if (Overlapping(shape, next, back).Count > 0) return "Not enough space there.";
            next.Add(back);
            return null;
        }

        /// <summary>The final numbers of a ship with a fitting (tools/ship-rules.js → stats), with full-speed modules.</summary>
        public FitReport Report(string ship, List<Placed> fitting)
        {
            var s = ships[ship];
            float shield = 0, regen = 0, dps = 0, thrust = 0, cargo = 0, repair = 0, power = 0, energy = 0, use = 0, gunLevels = 0, pickup = 0, cloak = 0, robot = 0, shard = 0, prism = 0, web = 0, dim = 0, bud = 0, safe = 0, remote = 0;
            int used = 0;
            foreach (var p in fitting)
            {
                var kind = modules[p.Module];
                var factor = marks[p.Mark].FactorFor(kind);
                var (w, h) = Size(p);
                use += kind.Use * (kind.Grows ? w * h : 1);
                if (kind.Kind == SlotKind.Inner) used += kind.Cells?.Count ?? w * h;
                shield += kind.Of("shield") * factor; regen += kind.Of("regen") * factor; dps += kind.Of("dps") * factor; thrust += kind.Of("thrust") * factor;
                gunLevels += kind.Of("dps") * factor * p.Mark;
                cargo += kind.Of("cargo") * factor; repair += kind.Of("repair") * factor; power += kind.Of("power") * factor; energy += kind.Of("energy") * factor; pickup += kind.Of("pickup") * factor;
                cloak = Math.Max(cloak, kind.Of("cloak") * factor);   // two hide no longer than one
                shard += kind.Of("shard") * factor; prism = Math.Max(prism, kind.Of("prism") * factor);   // two plates send no more back than one
                web = Math.Max(web, kind.Of("web") * factor);   // two webs reach no farther than one
                dim = Math.Max(dim, kind.Of("dim") * factor); bud = Math.Max(bud, kind.Of("bud") * factor);   // and two of these do no more than one
                safe += kind.Of("cargo") * factor * kind.Of("safe"); remote = Math.Max(remote, kind.Of("remote") * factor);   // every vault keeps its own room; two ledgers sell for no more than one
                robot = Math.Max(robot, kind.Of("robot") * factor);   // one robot flies, however many are fitted
            }
            var supply = tuning.PowerBase + tuning.PowerPerSlot * (s.Shape.Engines + s.Shape.Outer) + power;
            return new FitReport
            {
                Stats = new ShipStats { Cloak = cloak, Robot = robot, Shard = shard, Prism = prism, Web = web, Dim = dim, Bud = bud, Safe = safe, Remote = remote, Speed = ShipSpeeds.Of(thrust, s.Mass), Cargo = s.Cargo + cargo, Shield = shield, Regen = regen, Dps = dps, RepairBoost = 1 + repair / 100f, GunLevel = dps > 0 ? gunLevels / dps : 0f, PickupBoost = pickup / 100f },
                Supply = supply, Use = use, Energy = tuning.Energy + energy,
                Low = use > 0 ? Math.Max(tuning.MinPower, Math.Min(1f, supply / use)) : 1f,
                Cells = s.Shape.Inner, Used = used,
            };
        }
    }
}
