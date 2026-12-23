using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The part of <see cref="MissionsSystem"/> for a trail that is flown unseen (<see cref="MainMission.Unseen"/>, "Lights off"): from the first mark on the ship's lights are off (Core's <see cref="LightsOut"/>, which Combat obeys);
    /// an enemy that hunts it, a hit or its own guns put them on again and send it back to the first mark. Nothing is saved: the lights follow from how far the trail is.</summary>
    public sealed partial class MissionsSystem
    {
        Store<LightsOut> dark;

        void Darken(Simulation sim, int ship, ref Orders o)
        {
            var main = MissionsFeature.Current(missions, o);
            var on = main != null && main.Unseen > 0f && o.Progress > 0;
            if (on && (main.Goal.SystemId != system || !sim.World.Ships.Has(ship) || Found(sim, ship)))   // found, or gone from the system half way
            {
                o.Progress = 0; o.Version++;
                if (main.Goal.SystemId == system) sim.Emit(new Event(MissionsFeature.Spotted, ship));   // who left was not seen
                on = false;
            }
            if (on != LightsOut.Is(sim.World, ship)) dark.Set(ship, on ? new LightsOut { Seen = main.Unseen } : default);
        }

        /// <summary>Somebody hunts that ship, or it is in a fight.</summary>
        static bool Found(Simulation sim, int ship)
        {
            var world = sim.World;
            if (world.Ships.Has(ship) && world.Ships.Get(ship).CombatUntil > sim.Tick) return true;
            for (int id = 1; id < world.NextId; id++)
                if (world.Npcs.Has(id) && world.Npcs.Get(id).Follow == ship) return true;
            return false;
        }
    }
}
