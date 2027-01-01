using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Fit.Sim
{
    /// <summary>Modules that are no rectangle (the alien ones) and the ones a ship carries only so many of (docs/design/01-ship.md).</summary>
    public sealed partial class FitRules
    {
        /// <summary>Where the front left corner of a placed module's box is: floor, column, row (outside the grid when it does not fit). <see cref="Placed.Cell"/> is the module's first cell, the corner itself for all but a plus.</summary>
        public (int f, int x, int y) Corner(in ShipShape shape, in Placed p)
        {
            var (f, x, y) = Where(shape, p.Cell);
            var (ax, ay) = modules[p.Module].Anchor(p.Turned);
            return (f, x - ax, y - ay);
        }

        /// <summary>Has this fitting as many of that module as one ship carries (<see cref="ModuleKind.PerShip"/>)?</summary>
        static bool Full(List<Placed> fitting, ModuleKind kind)
        {
            if (kind.PerShip == 0) return false;
            var n = 0;
            foreach (var p in fitting) if (p.Module == kind.Id) n++;
            return n >= kind.PerShip;
        }

        static string Limit(ModuleKind kind) => "A ship carries only " + (kind.PerShip == 1 ? "one " + kind.Name : kind.PerShip + " of " + kind.Name) + ".";

        /// <summary>Do two modules on one floor fill a cell in common? (A shape that is no rectangle leaves cells of its box free.)</summary>
        bool Share(in Placed p, int x, int y, int w, int h, in Placed q, int qx, int qy, int qw, int qh)
        {
            ModuleKind a = modules[p.Module], b = modules[q.Module];
            for (int cy = Math.Max(y, qy); cy < Math.Min(y + h, qy + qh); cy++)
                for (int cx = Math.Max(x, qx); cx < Math.Min(x + w, qx + qw); cx++)
                    if (a.Fills(cx - x, cy - y, p.Turned) && b.Fills(cx - qx, cy - qy, q.Turned)) return true;
            return false;
        }
    }
}
