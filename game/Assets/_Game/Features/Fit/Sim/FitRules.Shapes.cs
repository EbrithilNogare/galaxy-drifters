using System;
using GD.Core.Sim;

namespace GD.Features.Fit.Sim
{
    /// <summary>Modules that are no rectangle: the alien ones (docs/design/01-ship.md).</summary>
    public sealed partial class FitRules
    {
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
