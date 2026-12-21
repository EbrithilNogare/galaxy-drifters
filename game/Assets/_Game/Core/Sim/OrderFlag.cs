namespace GD.Core.Sim
{
    /// <summary>The kinds of order a Map flag shows (<see cref="OrderFlag.Kind"/>): the Map draws one icon and one colour for each, the feature that gives orders says which kind a step is.</summary>
    public static class FlagKinds
    {
        public const string Collect = "collect", Deliver = "deliver", Hunt = "hunt", Find = "find";
    }

    /// <summary>One step of an order, as the Map's flags know it: the star system it is in (an id of data/starmap.json), its kind, the order it belongs to (<see cref="Order"/>: the feature's own key, "m", "c0"),
    /// the order's name for the card and whether the player tracks it. The feature that gives orders lists them (<c>HudSlots.Flags</c>), the Map groups them by system; neither knows the other.</summary>
    public readonly struct OrderFlag
    {
        public readonly string System, Kind, Order, Title;
        public readonly bool Tracked;

        public OrderFlag(string system, string kind, string order, string title, bool tracked)
        {
            System = system; Kind = kind; Order = order; Title = title; Tracked = tracked;
        }
    }
}
