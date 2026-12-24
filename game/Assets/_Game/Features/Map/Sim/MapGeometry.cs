using System;

namespace GD.Features.Map.Sim
{
    /// <summary>A rect of the Map's stage: from its top-left corner, x right, y down, in GUI units.</summary>
    public readonly struct Box
    {
        public readonly float X, Y, W, H;

        public Box(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }

        public float Right => X + W;
        public float Bottom => Y + H;
        public float MidX => X + W / 2f;
        public float MidY => Y + H / 2f;

        /// <summary>A box <paramref name="w"/> by <paramref name="h"/> round a point.</summary>
        public static Box Round(float x, float y, float w, float h) => new Box(x - w / 2f, y - h / 2f, w, h);

        public bool Overlaps(in Box o) => X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom;

        /// <summary>How much of the two lies on each other, in square units.</summary>
        public float Shared(in Box o) => Math.Max(0f, Math.Min(Right, o.Right) - Math.Max(X, o.X)) * Math.Max(0f, Math.Min(Bottom, o.Bottom) - Math.Max(Y, o.Y));
    }

    /// <summary>How a galaxy's picture lies in a room: its systems' bounds with a margin (so the ends of the arms are in it), scaled evenly to fit and centred.</summary>
    public readonly struct GalaxyFit
    {
        const float Margin = .7f;

        /// <summary>GUI units for one unit of <see cref="MapPlan.Position"/>.</summary>
        public readonly float Scale;
        /// <summary>The picture's rect.</summary>
        public readonly Box Used;
        readonly float x0, y0;

        GalaxyFit(float scale, Box used, float x0, float y0) { Scale = scale; Used = used; this.x0 = x0; this.y0 = y0; }

        public static GalaxyFit Of(MapPlan plan, string galaxy, in Box room)
        {
            var b = plan.Bounds(galaxy);
            float x = b.x0 - Margin, y = b.y0 - Margin, w = b.x1 - b.x0 + 2 * Margin, h = b.y1 - b.y0 + 2 * Margin;
            var scale = Math.Min(room.W / w, room.H / h);
            return new GalaxyFit(scale, Box.Round(room.MidX, room.MidY, w * scale, h * scale), x, y);
        }

        /// <summary>Where a point of the galaxy (the units of <see cref="MapPlan.Position"/>) is in the room.</summary>
        public (float x, float y) At(float x, float y) => (Used.X + (x - x0) * Scale, Used.Y + (y - y0) * Scale);
    }

    /// <summary>Where a layer of a zoom stands: its scale, its top-left corner on the stage and how much it shows (0 to 1).</summary>
    public readonly struct LayerPlace
    {
        public readonly float Scale, X, Y, Alpha;
        public LayerPlace(float scale, float x, float y, float alpha) { Scale = scale; X = x; Y = y; Alpha = alpha; }

        /// <summary>A layer at <paramref name="scale"/> with its point (fx, fy) put on the stage at (tx, ty).</summary>
        public static LayerPlace Put(float scale, float fx, float fy, float tx, float ty, float alpha) => new LayerPlace(scale, tx - scale * fx, ty - scale * fy, alpha);

        /// <summary>A rect of the layer as it lies on the stage.</summary>
        public Box On(in Box b) => new Box(X + Scale * b.X, Y + Scale * b.Y, Scale * b.W, Scale * b.H);
    }

    /// <summary>The numbers of the Map's stage: the room a galaxy gets, the plate's column on a low stage, where the flags and the hexagon of the picked star go, and the zoom between the levels. Pure numbers, so tests can
    /// ask them for every screen size.</summary>
    public static class MapGeometry
    {
        /// <summary>A low stage (a phone, a very small window): the plate has a column of its own on the right, and a galaxy framed on the stage keeps left of it.</summary>
        public static bool Low(float w, float h, bool big) => h < (big ? 500f : 450f) && w > h * 1.9f;

        /// <summary>The column of the plate on a low stage, left of the level keys (<paramref name="keys"/>: their width).</summary>
        public static Box PlateColumn(float w, float h, float keys)
        {
            var width = Math.Min(w * .45f, 380f);
            return new Box(w - keys - 20f - width, 0f, width, h);
        }

        /// <summary>The room a galaxy's picture fits on the stage: how large it is on the Universe. On a low stage it is left of the plate's column, under the galaxy's name.</summary>
        public static Box GalaxyRoom(float w, float h, bool big, float keys)
        {
            if (!Low(w, h, big))
            {
                float top = big ? 70f : 44f, side = big ? 190f : 110f;
                return new Box(20f, top, w - 40f - (side - 20f), h - top - 30f);
            }
            var right = PlateColumn(w, h, keys).X - 40f;   // the names of the outermost stars reach past the picture
            return new Box(40f, 34f, right - 40f, h - 34f - 16f);   // under the title's line; a name with no room under its star stands above it
        }

        /// <summary>The two layers of a zoom at <paramref name="u"/> (0: the outer level as it is, 1: the inner one as it is): the outer grows <paramref name="depth"/> times round its point (fx, fy), the inner grows out of that point to its
        /// full size as its point (cx, cy) goes home. A point of the outer and the same point of the inner (depth times bigger) stay on each other all the way.</summary>
        public static (LayerPlace outer, LayerPlace inner) Zoom(float u, float depth, float fx, float fy, float cx, float cy)
        {
            var grow = (float)Math.Pow(depth, u);
            float x = fx + (cx - fx) * u, y = fy + (cy - fy) * u;
            return (LayerPlace.Put(grow, fx, fy, x, y, 1f - Smooth(.1f, .7f, u)), LayerPlace.Put(grow / depth, cx, cy, x, y, Smooth(.3f, .9f, u)));
        }

        static float Smooth(float a, float b, float x)
        {
            var t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        // ---- the stars of the Universe

        /// <summary>How big a star's marks are.</summary>
        public static float StarScale(bool big) => big ? 1.5f : 1f;

        /// <summary>The box of a star's marks (the "You are here" ring is this wide).</summary>
        public static Box RingBox(float x, float y, float k) => Box.Round(x, y, 22f * k, 22f * k);

        /// <summary>The box of a star's name, under it; <paramref name="line"/> 1 is the line under the name ("You are here").</summary>
        public static Box NameBox(float x, float y, float k, float width, float cap, int line = 0) => new Box(x - width / 2f, y + 17f * k + line * (cap + 4f), width, cap);

        /// <summary>The hexagon on its point round a star at (x, y) and its words (<paramref name="words"/>: the box of its name lines, under or over it): its middle height and the radius to its corners.</summary>
        public static (float y, float r) HexAround(float x, float y, float k, in Box words)
        {
            float top = Math.Min(y - 11f * k, words.Y - 3f), bottom = Math.Max(y + 11f * k, words.Bottom + 3f), mid = (top + bottom) / 2f, hy = (bottom - top) / 2f;
            float hw = Math.Max(Math.Max(x - words.X, words.Right - x) + 4f, 11f * k);
            const float root3 = 1.7320508f;
            return (mid, Math.Max(2f * hw / root3, hy + hw / root3));
        }

        /// <summary>Whether a box lies on the hexagon on its point of radius <paramref name="r"/> round (x, y).</summary>
        public static bool HexCovers(float x, float y, float r, in Box box)
        {
            float dx = box.MidX - x, dy = box.MidY - y, hw = box.W / 2f, hh = box.H / 2f, side = r * .8660254f;
            return Math.Abs(dx) < side + hw && Math.Abs(dy) < r + hh
                && Math.Abs(.5f * dx + .8660254f * dy) < side + .5f * hw + .8660254f * hh
                && Math.Abs(.5f * dx - .8660254f * dy) < side + .5f * hw + .8660254f * hh;
        }

        /// <summary>The size of a flag's tag; <paramref name="count"/> is the width of its "x3", 0 for one order. On a low stage it is smaller, so it fits between the stars (its press stays a finger wide).</summary>
        public static (float w, float h) FlagTag(bool low, bool big, float tapMin, float ts, float count)
        {
            var h = low ? 28f : big ? (float)Math.Round(tapMin * .72f) : 24f;
            return (h + (low ? 4f : 6f * ts) + (count > 0f ? count + (low ? 4f : 8f) * ts : 0f), h);
        }

        /// <summary>The place of a flag's tag (w by h) beside the star at (x, y) on a low stage: the first of the spots round the star that lies inside <paramref name="stage"/> and on nothing of <paramref name="keep"/>, else the one that covers least.</summary>
        public static Box FlagSpotFor(float x, float y, float k, float w, float h, System.Collections.Generic.IReadOnlyList<Box> keep, in Box stage)
        {
            var best = default(Box);
            var least = float.MaxValue;
            // rings round the star, near to far; on each ring over it first, then beside it, then under
            for (var ring = 0; ring < 9; ring++)
                for (var step = 0; step < 24; step++)
                {
                    var turn = (step + 1) / 2 * (step % 2 == 0 ? -1 : 1) * (Math.PI / 12.0);   // 0, +15, -15, +30 ... degrees from straight up
                    float dx = (float)Math.Sin(turn), dy = -(float)Math.Cos(turn), gap = 11f * k + 1f + ring * 9f;
                    var tag = Box.Round(x + dx * (gap + w / 2f), y + dy * (gap + h / 2f), w, h);
                    var covered = (w * h - tag.Shared(stage)) * 4f;   // off the stage counts heavily
                    foreach (var other in keep) covered += tag.Shared(other);
                    if (covered <= 0f) return tag;
                    if (covered < least) { least = covered; best = tag; }
                }
            return best;
        }
    }

    /// <summary>The Universe level: every galaxy on one canvas, each as large as it fits the stage's <see cref="Room"/> (on a low stage maptuning phoneGrow times bigger) and placed by data/galaxies.json `at` (maptuning universeSpread apart), so the words of one never reach another's.
    /// The player's zoom makes the galaxies and the room between them larger or smaller, never the words: the places at one zoom are those of another times their ratio, from an origin of their own (<see cref="After"/>, <see cref="Before"/>). An "offset" is where its top-left corner lies on the stage, in whole units; the drag limit (<see cref="Limit"/>) keeps the middle of the stage on the canvas, which is the box round the middles of the galaxies (on a low stage nearly to the outermost stars).</summary>
    public sealed class UniverseMap
    {
        // how much further left than the middle of its room a picked star goes; the room of a galaxy's words round its picture: beside it, over it (its name) and under it
        const float PlateGap = 10f, Side = 40f, Above = 34f, Below = 16f, NameTop = 10f;
        /// <summary>How far the top of a galaxy's name is over the top of its room, at every zoom.</summary>
        public const float NameUp = Above - NameTop;

        /// <summary>The room a galaxy's picture fits, on the stage.</summary>
        public Box Room { get; }
        /// <summary>The canvas's size.</summary>
        public float W { get; }
        public float H { get; }
        const float EdgeX = .2f, EdgeY = .22f;
        readonly bool low;
        readonly float windowW, windowH, zoom, fromX, fromY, nameUp;
        readonly GalaxyFit[] fits;
        readonly Box[] pictures, cells;
        readonly Box all;   // every galaxy with its name
        readonly float[] x, y;

        /// <summary>For a stage <paramref name="w"/> by <paramref name="h"/> (inside its frame of one unit).</summary>
        public UniverseMap(MapPlan plan, MapTuning tune, float w, float h, bool big, float keys, float zoom = 1f)
        {
            this.zoom = zoom; windowW = w - 2f; windowH = h - 2f;
            Room = MapGeometry.GalaxyRoom(w, h, big, keys);
            low = MapGeometry.Low(w, h, big);
            var full = low ? Box.Round(Room.MidX, Room.MidY, Room.W * tune.PhoneGrow, Room.H * tune.PhoneGrow) : Room;
            var n = plan.Galaxies.Length;
            fits = new GalaxyFit[n]; pictures = new Box[n]; cells = new Box[n];
            float widest = 0f;
            for (var g = 0; g < n; g++) { fits[g] = GalaxyFit.Of(plan, plan.Galaxies[g].Id, full); widest = Math.Max(widest, fits[g].Used.W); }
            float cellW = widest + 2f * Side, cellH = full.H + Above + Below;
            var mid = new (float x, float y)[n];
            nameUp = full.H * zoom / 2f + NameUp;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            void Take(float px, float py) { x0 = Math.Min(x0, px); y0 = Math.Min(y0, py); x1 = Math.Max(x1, px); y1 = Math.Max(y1, py); }
            x = new float[plan.Systems.Length]; y = new float[plan.Systems.Length];
            for (var g = 0; g < n; g++)
            {
                var gal = plan.Galaxies[g];
                mid[g] = (gal.AtX * tune.SpreadX * cellW * zoom, gal.AtY * tune.SpreadY * cellH * zoom);
                Take(mid[g].x + windowW / 2f - Room.MidX, mid[g].y + windowH / 2f - Room.MidY);   // where the middle of the stage is while this galaxy is framed
                foreach (var s in plan.SystemsOf(gal.Id))
                {
                    var (ux, uy) = plan.Position(s);
                    var (rx, ry) = fits[g].At(ux, uy);
                    x[s] = mid[g].x + (rx - fits[g].Used.MidX) * zoom; y[s] = mid[g].y + (ry - fits[g].Used.MidY) * zoom;
                    if (!low && zoom <= 1f) continue;   // the stage holds the whole galaxy
                    // the outermost stars stop a little before the middle of the stage, so it is never mostly empty; zoomed in they reach it, or the zoom would slip off the pointer
                    float edgeX = zoom > 1f ? 0f : EdgeX, edgeY = zoom > 1f ? 0f : EdgeY;
                    if (x[s] < mid[g].x) Take(x[s] + edgeX * windowW, mid[g].y);
                    Take(mid[g].x, y[s] + (y[s] < mid[g].y ? edgeY : -edgeY) * windowH);
                    Take(x[s] + windowW / 2f - Room.MidX + PlateGap, mid[g].y);   // left of its plate
                }
            }
            W = x1 - x0; H = y1 - y0; fromX = x0; fromY = y0;
            for (var s = 0; s < x.Length; s++) { x[s] -= x0; y[s] -= y0; }
            for (var g = 0; g < n; g++)
            {
                float cx = mid[g].x - x0, cy = mid[g].y - y0;
                pictures[g] = Box.Round(cx, cy, fits[g].Used.W * zoom, fits[g].Used.H * zoom);
                var top = Math.Min(cy - nameUp, pictures[g].Y);
                all = g == 0 ? new Box(pictures[g].X, top, pictures[g].W, pictures[g].Bottom - top) : Around(all, pictures[g].X, top, pictures[g].Right, pictures[g].Bottom);
                cells[g] = new Box(cx - cellW * zoom / 2f, cy - (full.H / 2f + Above) * zoom, cellW * zoom, cellH * zoom);
            }
        }

        static Box Around(in Box b, float x0, float y0, float x1, float y1)
        {
            float left = Math.Min(b.X, x0), top = Math.Min(b.Y, y0);
            return new Box(left, top, Math.Max(b.Right, x1) - left, Math.Max(b.Bottom, y1) - top);
        }

        /// <summary>How much larger than its stage a galaxy is at zoom 1: the zoom out goes that much further, so all four galaxies come into sight on a phone too.</summary>
        public static float Grown(MapTuning tune, float w, float h, bool big) => MapGeometry.Low(w, h, big) ? tune.PhoneGrow : 1f;

        /// <summary>Where a system is on the canvas.</summary>
        public (float x, float y) At(int system) => (x[system], y[system]);

        /// <summary>Where a point of a galaxy (the units of <see cref="MapPlan.Position"/>) is on the canvas.</summary>
        public (float x, float y) At(int galaxy, float ux, float uy)
        {
            var (rx, ry) = fits[galaxy].At(ux, uy);
            return (pictures[galaxy].MidX + (rx - fits[galaxy].Used.MidX) * zoom, pictures[galaxy].MidY + (ry - fits[galaxy].Used.MidY) * zoom);
        }

        /// <summary>A galaxy's picture on the canvas.</summary>
        public Box Picture(int galaxy) => pictures[galaxy];

        /// <summary>The part of the canvas a galaxy's picture, name, stars and flags keep to; no two overlap.</summary>
        public Box Cell(int galaxy) => cells[galaxy];

        /// <summary>The box of a galaxy's name, <paramref name="width"/> by <paramref name="height"/>, over the middle of its picture.</summary>
        public Box Name(int galaxy, float width, float height) => new Box(pictures[galaxy].MidX - width / 2f, pictures[galaxy].MidY - nameUp, width, height);

        /// <summary>The offset that keeps the stage as it looks when the canvas of <paramref name="before"/>, lying at (ox, oy) and stretched to this zoom, is laid out again as this one.</summary>
        public (float x, float y) After(UniverseMap before, float ox, float oy)
        {
            var stretch = zoom / before.zoom;
            return Limit(ox - before.fromX * stretch + fromX, oy - before.fromY * stretch + fromY);
        }

        /// <summary>The other way round: where the canvas of <paramref name="before"/>, stretched to this zoom, lies when this one lies at (ox, oy).</summary>
        public (float x, float y) Before(UniverseMap before, float ox, float oy)
        {
            var stretch = zoom / before.zoom;
            return (ox - fromX + before.fromX * stretch, oy - fromY + before.fromY * stretch);
        }

        /// <summary>The offset nearest to (ox, oy) that the drag allows: the middle of the stage stays on the canvas; zoomed out so far that all galaxies fit the stage, they all stay on it.</summary>
        public (float x, float y) Limit(float ox, float oy) => (Clamp(ox, windowW, W, all.X, all.Right), Clamp(oy, windowH, H, all.Y, all.Bottom));

        /// <summary>Where the zoom out of a system of <paramref name="galaxy"/> lands: on its whole galaxy; on a low stage, which does not hold it, halfway between the system and its galaxy's middle.</summary>
        public (float x, float y) Land(int system, int galaxy) => low ? Limit((windowW - x[system] - pictures[galaxy].MidX) / 2f, (windowH - y[system] - pictures[galaxy].MidY) / 2f) : Frame(galaxy);

        /// <summary>The offset with a picked system's plate open: its whole galaxy; on a low stage the system in the middle of the <see cref="Room"/>, left of the plate's column.</summary>
        public (float x, float y) Beside(int system, int galaxy) => low || zoom > 1f ? Limit(Room.MidX - PlateGap - x[system], Room.MidY - y[system]) : Frame(galaxy);

        /// <summary>The offset with the middle of a galaxy's picture in the middle of the <see cref="Room"/>: all of it is in sight, except on a low stage.</summary>
        public (float x, float y) Frame(int galaxy) => Limit(Room.MidX - pictures[galaxy].MidX, Room.MidY - pictures[galaxy].MidY);

        /// <summary>Whether a system lies right of the <see cref="Room"/> at the offset <paramref name="ox"/>: on a low stage the plate's column would cover it.</summary>
        public bool Covered(int system, float ox) => ox + x[system] > Room.Right;

        // the limits are rounded like the offset, so an offset inside them (a framed galaxy at the edge of the canvas) is not moved by a rounding
        static float Clamp(float offset, float window, float canvas, float first, float last)
        {
            var whole = last - first <= window;
            double least = whole ? Math.Round(-first) : Math.Round(window / 2f - canvas), most = whole ? Math.Round(window - last) : Math.Round(window / 2f);
            return (float)Math.Max(least, Math.Min(Math.Max(least, most), Math.Round(offset)));
        }
    }
}
