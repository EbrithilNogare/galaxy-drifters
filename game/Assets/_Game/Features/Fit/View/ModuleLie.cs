using GD.Core.Sim;

namespace GD.Features.Fit.View
{
    /// <summary>How the model of a module lies on its cells. Turned, a module has its rows and columns swapped (<see cref="ModuleKind.Fills"/>), which is its mirror image: a shape that looks the same in a mirror (a T, a U,
    /// a plus) gets there by a turn, any other (a Z, a long L) only mirrored too.</summary>
    public readonly struct ModuleLie
    {
        /// <summary>Clockwise from above, degrees.</summary>
        public readonly float Degrees;
        /// <summary>Its left and right are swapped before the turn.</summary>
        public readonly bool Mirrored;

        public ModuleLie(float degrees, bool mirrored) { Degrees = degrees; Mirrored = mirrored; }

        public static ModuleLie Of(ModuleKind kind, bool turned)
        {
            if (!turned) return default;
            if (kind?.Cells == null) return new ModuleLie(90f, false);
            for (var quarter = 1; quarter <= 4; quarter++) if (Lands(kind, quarter % 4, false)) return new ModuleLie(quarter % 4 * 90f, false);
            return new ModuleLie(270f, true);
        }

        /// <summary>Whether that many quarter turns bring every cell of the module onto one of the turned module's.</summary>
        public static bool Lands(ModuleKind kind, int quarters, bool mirrored)
        {
            int w = kind.BoxW, h = kind.BoxH;
            if ((quarters % 2 == 0) != (w == h) && w != h) return false;   // the turned box is h wide and w high
            foreach (var c in kind.Cells)
            {
                int x = mirrored ? w - 1 - c.x : c.x, y = c.y;
                var (u, v) = quarters == 0 ? (x, y) : quarters == 1 ? (h - 1 - y, x) : quarters == 2 ? (w - 1 - x, h - 1 - y) : (y, w - 1 - x);
                if (!kind.Fills(u, v, true)) return false;
            }
            return true;
        }
    }
}
