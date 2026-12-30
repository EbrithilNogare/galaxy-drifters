using GD.Core.View;
using UnityEngine;

namespace GD.Features.Trade.View
{
    /// <summary>The two sides of the hall (card #481, the user's pick "Platforms like in Buy"): the model holds the Buy side, its eight platforms under the crane; left of it hang ten more, made here from the same platforms,
    /// for the hold. The camera slides from one side to the other (<see cref="Open"/>); it looks the same way on both.</summary>
    sealed partial class TradeHall
    {
        public const int Buying = 0, Selling = 1;
        const int Columns = SellSlots / 2;
        /// <summary>How far the Sell side's last column hangs from the Buy side's first, in columns (the hall's pillar stands between them), and how long the camera slides (seconds).</summary>
        const float Between = 2.4f, SlideSeconds = .55f;

        readonly Vector3[] eyes = new Vector3[2];   // where the camera rests before each side
        float nearest = float.MaxValue, farthest;
        int side;        // the open one
        float slide;     // 0 at Buy to 1 at Sell

        public static int SideOf(int slot) => slot < BuySlots ? Buying : Selling;
        /// <summary>0 for the front row, 1 for the back row of its side.</summary>
        static int RowOf(int slot) => slot < BuySlots ? slot / (BuySlots / 2) : (slot - BuySlots) / Columns;

        /// <summary>The side whose lamps burn: the one the camera is nearer to.</summary>
        int Lighted => slide < .5f ? Buying : Selling;

        /// <summary>Whether the camera is on its way.</summary>
        public bool Sliding => slide != side;

        /// <summary>Hangs the Sell side: platforms, plates and anchors like the first of each Buy row, one crane more over them, and the stars and hall lamps once more. Before the parts are looked up by name.</summary>
        void Extend()
        {
            Transform Find(string name) { foreach (var t in room.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }
            if (Find("item_0") is not { } first || Find("item_1") is not { } second) return;
            var step = first.position - second.position;   // one column to the left
            void Copy(string name, Vector3 by, string called)
            {
                if (Find(name) is not { } from) return;
                var copy = UnityEngine.Object.Instantiate(from.gameObject, from.parent).transform;
                copy.name = called;
                copy.position = from.position + by;
            }
            for (var i = 0; i < SellSlots; i++)
            {
                var by = step * (Between + (Columns - 1) - i % Columns);
                var like = i < Columns ? 0 : BuySlots / 2;
                foreach (var part in new[] { "trade_lift_", "trade_plate_", "item_" }) Copy(part + like, by, part + (BuySlots + i));
            }
            var middle = step * (Between + (Columns - 1) / 2f + (BuySlots / 2 - 1) / 2f);   // from the middle of Buy to the middle of Sell
            Copy("trade_crane", middle, "trade_crane_sell");
            for (var i = 0; i < 3; i++) Copy("light_hall_" + i, middle, "light_hall_" + (3 + i));
            if (Find("trade_stars") is { } stars) Copy("trade_stars", step.normalized * (Vector3.Project(ModelParts.BoundsOf(stars.gameObject).size, step).magnitude), "trade_stars_sell");
        }

        /// <summary>Puts the camera where it rests before a side.</summary>
        void Face(int at) => picture.Camera.transform.position = eyes[at];

        /// <summary>Turns to a side: the camera slides there, or is there at once.</summary>
        public void Open(int to, bool atOnce)
        {
            side = to;
            if (!atOnce) return;
            slide = to;
            Lights();
            Place();
            dirty = 2;
        }

        /// <summary>One frame of the camera's way; true while it moves.</summary>
        bool Slide(float dt)
        {
            if (!Sliding) return false;
            var was = Lighted;
            slide = Mathf.MoveTowards(slide, side, dt / SlideSeconds);
            if (Lighted != was) Lights();
            return true;
        }

        void Lights() { for (var i = 0; i < Slots; i++) Shine(i); }
    }
}
