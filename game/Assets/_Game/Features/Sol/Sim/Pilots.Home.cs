using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The respawn point (docs/design/04-combat-death.md): the system whose station the player docked at last (<see cref="SaveData.Home"/>). A lost ship wakes at this system's station: here when it is this system,
    /// else the ship wakes here as the Sim must put it somewhere and <see cref="FarWake"/> names the system the game goes on in (App's Travel.Respawn builds it from the save). Never docked, or a station that is gone: the start system's.</summary>
    public sealed partial class Pilots
    {
        DataSet data;
        string home = "", farWake;

        /// <summary>The system a ship lost in this Sim wakes in when that is not this one (set by the loss), else null.</summary>
        public string FarWake => farWake;

        /// <summary>The game goes on here after all (the trip to <see cref="FarWake"/> gave up): docking is tracked again.</summary>
        public void StayHere() => farWake = null;

        /// <summary>The system a lost ship wakes in: the last docked one when the data still has a station there, else the start system.</summary>
        public static string Respawn(DataSet data, string home)
        {
            var s = string.IsNullOrEmpty(home) ? null : StarSystem.Find(data, home);
            return s != null && s.Stations.Length > 0 ? s.Id : StartKit.Of(data).SystemId;
        }

        /// <summary>The player (the ship with a locker) inside the station's dock circle has docked here.</summary>
        void TrackDock(World world)
        {
            if (farWake != null || system.Stations.Length == 0) return;
            for (int id = 1; id < world.NextId; id++)
                if (world.Lockers.Has(id) && world.Ships.Has(id) && world.Bodies.Has(id) && Dock.At(world, world.Bodies.Get(id).Pos, out _)) { home = system.Id; return; }
        }

        void Wake(Simulation sim, int ship)
        {
            var target = Respawn(data, home);
            farWake = target == system.Id ? null : target;
            WakeAtStation(sim, ship);
        }
    }
}
