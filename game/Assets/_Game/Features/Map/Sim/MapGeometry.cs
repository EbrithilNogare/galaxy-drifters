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

    /// <summary>How a galaxy's picture lies in a room: its systems' bounds with a margin (so the ends of the arms are in it), scaled evenly to fit and centred. The Galaxy level and the four galaxies of the Universe level use the same,
    /// so the two pictures of a galaxy differ only in size and place.</summary>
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

    /// <summary>The numbers of the Map's stage: the room a galaxy gets on each level, the plate's column on a low stage, where the flags and the hexagon of the picked star go, and the zoom between levels. Pure numbers, so tests can
    /// ask them for every screen size.</summary>
    public static class MapGeometry
    {
        /// <summary>A low stage (a phone, a very small window): the galaxy keeps to the left and the plate has a column of its own on the right.</summary>
        public static bool Low(float w, float h, bool big) => h < (big ? 500f : 450f) && w > h * 1.9f;

        /// <summary>The column of the plate on a low stage, left of the level keys (<paramref name="keys"/>: their width).</summary>
        public static Box PlateColumn(float w, float h, float keys)
        {
            var width = Math.Min(w * .45f, 380f);
            return new Box(w - keys - 20f - width, 0f, width, h);
        }

        /// <summary>The room of the galaxy on the Galaxy level. On a low stage it is left of the plate's column and of the order chips (<paramref name="chipsLeft"/>; the stage's width when there are none), under the title.</summary>
        public static Box GalaxyRoom(float w, float h, bool big, float keys, float chipsLeft)
        {
            if (!Low(w, h, big))
            {
                float top = big ? 70f : 44f, side = big ? 190f : 110f;
                return new Box(20f, top, w - 40f - (side - 20f), h - top - 30f);
            }
            var right = Math.Min(PlateColumn(w, h, keys).X - 40f, chipsLeft - 6f);   // the names of the outermost stars reach past the picture
            return new Box(40f, 34f, right - 40f, h - 34f - 16f);   // under the title's line; a name with no room under its star stands above it
        }

        /// <summary>The room of a galaxy on the canvas of the four galaxies (data/galaxies.json at, maptuning universe and galaxyBox); its name stands under it.</summary>
        public static Box UniverseRoom(Galaxy g, MapTuning t) => new Box(t.UniverseW * g.AtX - t.GalaxyW / 2f, t.UniverseH * g.AtY - t.GalaxyH / 2f, t.GalaxyW, t.GalaxyH * .86f);

        /// <summary>How many times a galaxy is bigger on its own level than on the canvas of the four at <paramref name="zoom"/>: the zoom between the two levels uses it, so the galaxy ends at exactly the size and place it has there.</summary>
        public static float Depth(in GalaxyFit own, in GalaxyFit onUniverse, float zoom) => own.Used.W / (onUniverse.Used.W * zoom);

        /// <summary>The furthest the player can zoom out of the four galaxies (a small phone needs it further than the pan's own limit).</summary>
        public const float FurthestOut = .3f;

        /// <summary>The zoom of the first look at the four galaxies: the player's galaxy is clearly smaller there than on its own level (on a low stage the canvas's own size would make it bigger).</summary>
        public static float FirstZoom(float galaxyWidth, float universeWidth, float min) => Math.Max(min, Math.Min(1f, .65f * galaxyWidth / universeWidth));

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

        // ---- the stars of the Galaxy level

        /// <summary>How big a star's marks are on the Galaxy level.</summary>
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
}
