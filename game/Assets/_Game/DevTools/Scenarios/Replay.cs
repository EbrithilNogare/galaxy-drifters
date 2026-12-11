using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GD.Core.Sim;
using GD.Data;

namespace GD.DevTools.Scenarios
{
    /// <summary>The fingerprint of the data a run used (FNV-1a of the bundle text, <see cref="Bundle.Write"/>), kept in a replay so a
    /// scenario is not run against other data without a word.</summary>
    public static class DataHash
    {
        public static string Of(string bundleText)
        {
            ulong h = 14695981039346656037UL;
            foreach (var b in Encoding.UTF8.GetBytes(bundleText ?? "")) h = (h ^ b) * 1099511628211UL;
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>A system that notes every command the Sim runs, with the tick it was sent at. Put it last in a Sim that is to be replayed.</summary>
    public sealed class CommandRecorder : ISystem
    {
        readonly List<(int At, Command Command)> commands = new List<(int, Command)>();

        public int Count => commands.Count;

        public void Tick(Simulation sim)
        {
            // A command sent when the Sim was at tick N runs in tick N + 1, so a scenario step "at N" sends it again.
            foreach (var c in sim.Commands) if (!c.Internal) commands.Add((sim.Tick - 1, c));   // the rules send the others again themselves
        }

        /// <summary>The run so far as a scenario: the seed, the data hash, the commands, and a snapshot "end" at the tick now.
        /// Played again from the seed it gives the same run (the replay of a playtester's "it broke").</summary>
        public string Export(ulong seed, string dataHash, int tickNow)
        {
            var start = Json.Obj().Add("seed", Json.Of((int)seed));
            if (dataHash != null) start.Add("dataHash", Json.Of(dataHash));
            var steps = Json.Arr();
            foreach (var (at, c) in commands) steps.Add(Json.Obj().Add("at", Json.Of(at)).Add("command", StateJson.CommandJson(c)));
            steps.Add(Json.Obj().Add("at", Json.Of(tickNow)).Add("snapshot", Json.Of("end")));
            return Json.Obj().Add("version", Json.Of(1)).Add("start", start).Add("steps", steps).ToString();
        }
    }
}
