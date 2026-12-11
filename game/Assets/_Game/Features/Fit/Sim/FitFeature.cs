using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Fit.Sim
{
    /// <summary>The fitting feature (task slice-fit; docs/design/01-ship.md → Three places for modules, Garage and shared modules): a ship has an inner grid for modules, engine slots and laser
    /// slots, the player puts the modules it owns (Core's <see cref="Locker"/>) in them, takes them out and moves them, and what the ship can do (<see cref="ShipStats"/>) follows from what is fitted.
    /// Commands (entity = the ship): <see cref="Place"/>, <see cref="Take"/>, <see cref="Move"/>. Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is FitView.
    /// Flight, Mining and Combat read <see cref="ShipStats"/> when it is there and fall back to the class's own numbers when it is not, so this feature can be removed.</summary>
    public static class FitFeature
    {
        /// <summary>Put a module you own in a cell: the type is <c>fit.place:&lt;module id&gt;:&lt;mark&gt;</c> (use <see cref="PlaceOf"/>), <see cref="Command.Point"/> = (cell, 1 when turned). What is in the way goes back to the stock if it can (a swap).</summary>
        public const string Place = "fit.place";
        /// <summary>Take the module at a cell out of the ship: Point.X = the cell (any cell the module covers).</summary>
        public const string Take = "fit.take";
        /// <summary>Move a fitted module: Point = (the cell it is in, the cell its anchor goes to); a module in the way takes its place (a swap).</summary>
        public const string Move = "fit.move";
        /// <summary>The fitting changed: entity = the ship.</summary>
        public const string Changed = "fit.changed";

        public static string PlaceOf(string module, int mark) => Place + ":" + module + ":" + mark.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static Topic[] Topics() => new Topic[] { FitTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new FitSystem(data) };

        /// <summary>The fitting of a class in the ship's setups, or null.</summary>
        public static List<Placed> Of(in Fitted fitted, string shipClass)
        {
            foreach (var s in fitted.Setups) if (s.Ship == shipClass) return s.Fitting;
            return null;
        }
    }

    /// <summary>Fit's component, on the ship that flies: a setup for every class it has flown (a setup belongs to the class, so it outlives the ship: docs/design/01-ship.md), why the last change was refused
    /// (<see cref="Message"/>, with <see cref="Refused"/> counting them so the View shows a new one) and <see cref="Version"/>, which grows with every change (the View redraws by it).</summary>
    public struct Fitted
    {
        public List<ShipSetup> Setups;
        public string Message;
        public int Refused, Version;

        internal static ulong Hash(ulong h, in Fitted f)
        {
            foreach (var s in f.Setups)
            {
                h = SimHash.Text(h, s.Ship);
                foreach (var p in s.Fitting) h = SimHash.Mix(SimHash.Mix(SimHash.Text(h, p.Module), (ulong)p.Mark), ((ulong)(uint)p.Cell << 1) | (p.Turned ? 1UL : 0UL));
            }
            return SimHash.Mix(SimHash.Text(h, f.Message), ((ulong)(uint)f.Refused << 32) | (uint)f.Version);
        }

        internal static void State(in Fitted f, Json e)
        {
            var fitted = Json.Obj();
            foreach (var s in f.Setups)
                foreach (var p in s.Fitting) fitted.Set(s.Ship + "_" + p.Cell, Json.Of(p.Module + ":" + p.Mark));
            e.Add("fitted", fitted).Add("fitRefused", Json.Of(f.Refused));
        }
    }
}
