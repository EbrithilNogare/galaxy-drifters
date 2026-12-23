using GD.App.Sim;
using GD.Core.Sim;
using GD.DevTools.Bot;
using GD.Features.Jump.Sim;
using GD.Features.Sol.Sim;

namespace GD.DevTools.Scenarios.Runner
{
    /// <summary>The bot's way between systems, the game's own: the Map's course to an arc (the Jump feature) and, after a jump or a loss far from the last station, the next Sim built from a save that is written and
    /// read back, as App's JumpTrip and RespawnTrip do it. The game was never closed: the save's time is the time played.</summary>
    public sealed class Galaxy : IBotGalaxy
    {
        /// <summary>The wall clock of the run's first tick (any fixed moment: the Sim reads no clock).</summary>
        const long Start = 1_800_000_000;
        readonly Host host;
        readonly ulong seed;
        SaveData basis;

        public Galaxy(Host host, ulong seed, string system = null)
        {
            this.host = host;
            this.seed = seed;
            Here = system ?? StartKit.Of(host.Data).SystemId;
        }

        public string Here { get; private set; }

        public Vec2? Course(Simulation sim, int ship, string system) => JumpFeature.Of(sim)?.CourseTo(sim.World, ship, system);

        public bool InArc(Simulation sim, int ship, string system)
        {
            var jump = JumpFeature.Of(sim);
            var gate = jump == null ? -1 : jump.GateOf(sim.World, ship);
            return gate >= 0 && jump.Gates[gate].Target == system;
        }

        public Simulation Follow(Simulation sim, int ship, int played)
        {
            var now = Start + played / Simulation.TickRate;
            SaveData next = null;
            foreach (var e in sim.Events.Items)
                if (e.Type == JumpFeature.Done && e.Entity == ship) next = Travel.After(host.Data, sim, ship, basis, e, now);
            if (next == null && SolFeature.FarWake(sim) != null)
            {
                next = Travel.Respawn(host.Data, sim, ship, basis, now);
                if (next == null) Travel.StayHere(sim);
            }
            if (next == null) return null;
            var rules = GameSave.Rules(host.Data);
            basis = Save.Read(Save.Write(next, rules), rules);
            Here = basis.System;
            return NewGame.Create(seed, host.Data, out _, basis, now);
        }
    }
}
