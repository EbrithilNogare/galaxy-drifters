using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>What the place a ship is in does to it (docs/design/03-universe-zones.md → Zone rules), a component of a ship, set by whoever knows the rules of the system (the system rules feature) and read by
    /// whoever flies and fights it. A ship without it is in a normal place. The factors are 1 when the thing is normal.</summary>
    public struct Conditions
    {
        /// <summary>The ship's top speed is multiplied by this.</summary>
        public float Speed;
        /// <summary>The share of its full shield lost every second; above 0 the shield does not recharge either. Never the hull. An enemy or a crew has no shield there at all: it lives there, its shield is long gone.</summary>
        public float ShieldDrain;
        /// <summary>Enemies see the ship from this share of their sensors' range.</summary>
        public float Sensors;
        /// <summary>Enemies give up on the ship at this share of their forgetting range.</summary>
        public float Forgets;
        /// <summary>How far the player sees round the ship, in pixels of a 1920 wide screen whatever the zoom; 0 = everything. For the Views.</summary>
        public float View;
        /// <summary>Up to here the sight is clear; from here to <see cref="View"/> it fades.</summary>
        public float Clear;

        /// <summary>How far that ship sees now, in the measure of <see cref="View"/>: the place's short sight, longer with an Echo Dish (<see cref="ShipStats.Echo"/>); 0 = everything. <paramref name="clear"/>: up to where it is clear.</summary>
        public static float Sight(World world, int id, out float clear)
        {
            var here = world.Conditions.Has(id) ? world.Conditions.Get(id) : default;
            var far = here.View > 0f && world.Stats.Has(id) ? 1f + world.Stats.Get(id).Echo : 1f;
            clear = here.Clear * far;
            return here.View * far;
        }

        /// <summary>The share of its top speed that the place leaves a ship; 1 in a normal place.</summary>
        public static float SpeedOf(World world, int id) => world.Conditions.Has(id) ? world.Conditions.Get(id).Speed : 1f;

        public static ulong Hash(ulong h, in Conditions c)
        {
            h = SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(c.Speed) << 32) | SimHash.Bits(c.ShieldDrain)), (SimHash.Bits(c.Sensors) << 32) | SimHash.Bits(c.Forgets));
            return SimHash.Mix(h, (SimHash.Bits(c.Clear) << 32) | SimHash.Bits(c.View));
        }

        public static void State(in Conditions c, Json e) =>
            e.Add("conditions", Json.Obj().Add("speed", SimHash.ToJson(c.Speed)).Add("drain", SimHash.ToJson(c.ShieldDrain)).Add("sensors", SimHash.ToJson(c.Sensors))
                .Add("forgets", SimHash.ToJson(c.Forgets)).Add("view", SimHash.ToJson(c.View)).Add("clear", SimHash.ToJson(c.Clear)));
    }
}
