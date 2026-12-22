using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The line from the card (LabCard.cs) to its plate: straight up where the plate is over the card, else from the card's right side across and up, or across alone to a plate beside it, or up, across and up; never through another plate
    /// (the words of the screen).</summary>
    public sealed partial class LabScreen
    {
        readonly List<Rect> links = new List<Rect>();

        /// <summary>The straight pieces of the card's line to its plate, each 1 unit thin (the tests read them).</summary>
        public IReadOnlyList<Rect> Links => links;

        void Link()
        {
            Plate own = null;
            foreach (var p in plates) if (p.Id == chosen) own = p;
            if (own == null) return;
            var colour = Palette.A(Palette.Chosen, .7f);
            float top = own.Y + own.H, mid = Mathf.Round(own.X + own.W / 2f);
            if (top > cardRect.y)   // a plate beside the card
            {
                var at = Mathf.Round(Mathf.Clamp(own.Y + own.H / 2f, cardRect.y + 4, cardRect.yMax - 4));
                Segment(cardRect.xMax, at, own.X, at, colour);
                return;
            }
            for (var off = 0f; off <= own.W / 2f - 6; off += 4)   // straight up from the card's top
                foreach (var x in new[] { mid - off, mid + off })
                    if (x >= cardRect.xMin + 4 && x <= cardRect.xMax - 4 && Free(x, top, x, cardRect.y, own)) { Segment(x, cardRect.y, x, top, colour); return; }
            for (var down = 10f * z; down < cardRect.height - 4; down += 4)   // across from the card's side, then up
                for (var off = 0f; off <= own.W / 2f - 6; off += 4)
                    foreach (var x in new[] { mid - off, mid + off })
                    {
                        var y = Mathf.Round(cardRect.y + down);
                        if (x <= cardRect.xMax || !Free(cardRect.xMax, y, x, y, own) || !Free(x, top, x, y, own)) continue;
                        Segment(cardRect.xMax, y, x, y, colour);
                        Segment(x, y, x, top, colour);
                        return;
                    }
            var side = cardRect.xMax - 8;   // up from the card's top, across in the gap over what stands beside it, up again
            for (var y = Mathf.Round(cardRect.y - 4); y > top + 4; y -= 4)
                for (var off = 0f; off <= own.W / 2f - 6; off += 4)
                    foreach (var x in new[] { mid - off, mid + off })
                    {
                        if (!Free(side, y, side, cardRect.y, own) || !Free(side, y, x, y, own) || !Free(x, top, x, y, own)) continue;
                        Segment(side, y, side, cardRect.y, colour);
                        Segment(side, y, x, y, colour);
                        Segment(x, y, x, top, colour);
                        return;
                    }
        }

        /// <summary>Whether the straight piece from (x0, y0) to (x1, y1) crosses no other plate.</summary>
        bool Free(float x0, float y0, float x1, float y1, Plate own)
        {
            var piece = Piece(x0, y0, x1, y1);
            foreach (var p in plates) if (p != own && new Rect(p.X, p.Y, p.W, p.H).Overlaps(piece)) return false;
            return true;
        }

        static Rect Piece(float x0, float y0, float x1, float y1) => new Rect(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Abs(x1 - x0) + 1, Mathf.Abs(y1 - y0) + 1);

        void Segment(float x0, float y0, float x1, float y1, Color32 colour)
        {
            var piece = Piece(x0, y0, x1, y1);
            links.Add(piece);
            LabKit.Fill(lineRoot, piece.x, piece.y, piece.width, piece.height, colour);
        }
    }
}
