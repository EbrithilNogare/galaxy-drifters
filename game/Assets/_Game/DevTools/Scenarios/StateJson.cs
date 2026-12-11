using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.DevTools.Scenarios
{
    /// <summary>The state document that expectations read, snapshots keep and <c>gd.state()</c> answers: tick, the Sim's hash, every
    /// entity with what its stores write (<c>pos</c>, <c>vel</c>, <c>ship</c>, a feature's own), and the commands the last tick ran. It grows with the Sim.</summary>
    public static class StateJson
    {
        public static Json Of(Simulation sim)
        {
            var entities = Json.Arr();
            for (var id = 1; id < sim.World.NextId; id++)
            {
                if (!sim.World.Alive(id)) continue;
                var e = Json.Obj().Add("id", Json.Of(id));
                sim.World.Describe(id, e); // every component a store writes: Core's pos, vel, ship; a feature's own (flight: heading, dest)
                entities.Add(e);
            }
            var commands = Json.Arr();
            foreach (var c in sim.Commands) if (!c.Internal) commands.Add(CommandJson(c));
            return Json.Obj().Add("tick", Json.Of(sim.Tick)).Add("hash", Json.Of(sim.Hash().ToString("x16", CultureInfo.InvariantCulture)))
                .Add("entities", entities).Add("commands", commands);
        }

        public static Json CommandJson(in Command c) =>
            Json.Obj().Add("type", Json.Of(c.Type)).Add("entity", Json.Of(c.Entity)).Add("point", Vec(c.Point));

        public static Json EventJson(in EventRecord e) =>
            Json.Obj().Add("tick", Json.Of(e.Tick)).Add("type", Json.Of(e.Type)).Add("entity", Json.Of(e.Entity)).Add("other", Json.Of(e.Other))
                .Add("point", Vec(e.Point)).Add("value", SimHash.ToJson(e.Value));

        public static Json Vec(Vec2 v) => SimHash.ToJson(v);
    }

    /// <summary>One event the Sim emitted, with the tick it came in.</summary>
    public readonly struct EventRecord
    {
        public readonly int Tick, Entity, Other;
        public readonly string Type;
        public readonly Vec2 Point;
        public readonly float Value;

        public EventRecord(int tick, in Event e) { Tick = tick; Type = e.Type; Entity = e.Entity; Other = e.Other; Point = e.Point; Value = e.Value; }
    }
}
