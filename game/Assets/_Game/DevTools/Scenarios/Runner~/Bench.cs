using System;
using System.Diagnostics;
using System.Globalization;
using GD.Core.Sim;

namespace GD.DevTools.Scenarios.Runner
{
    /// <summary>The Sim's tick time (task living-system): a new game (seed 1) runs N game minutes with nobody steering (<c>still</c>), then again with the ship flown round the
    /// system's circle (<c>tour</c>: the cast changes between near and far), then with the Debug menu's load test at a factor (<c>load</c>). Prints ticks per second and the mean and
    /// worst second's time per tick. Started by <c>node tools/dotnet.js run bench [--minutes 10] [--load 8]</c> from the repo root; one warm-up run first so the JIT is done.</summary>
    static class Bench
    {
        public static int Run(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            double minutes = 10; float load = 8;
            for (int i = 0; i < args.Length; i++)
            {
                var more = i + 1 < args.Length;
                if (args[i] == "--minutes" && more) minutes = double.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (args[i] == "--load" && more) load = float.Parse(args[++i], CultureInfo.InvariantCulture);
                else { Console.Error.WriteLine("usage: bench [--minutes 10] [--load 8]"); return 2; }
            }
            var host = Host.Load(".");
            var ticks = (int)Math.Round(minutes * 60 * Simulation.TickRate);
            Time(host, "warm-up", Math.Min(ticks, 1800), 1f, false);
            Time(host, "still", ticks, 1f, false);
            Time(host, "tour", ticks, 1f, true);
            Time(host, $"load x{load}", ticks, load, false);
            return 0;
        }

        static void Time(Host host, string name, int ticks, float load, bool tour)
        {
            var sim = GD.App.Sim.NewGame.Create(1, host.Data, out var player);
            sim.Step(3);
            if (load > 1f) sim.Send(new Command(WorldLoad.Name, player, new Vec2(load, 0)));
            var places = sim.World.Find<Place>();
            var mid = places != null && places.Has(player) ? places.Get(player).Middle : Vec2.Zero;
            var radius = places != null && places.Has(player) ? places.Get(player).Radius * 0.8f : 500f;
            var clock = Stopwatch.StartNew();
            long worst = 0, second = 0;
            for (int t = 0; t < ticks; t++)
            {
                if (tour && t % (Simulation.TickRate * 20) == 0)   // a new point on the circle every 20 s: eight points round it
                {
                    var a = t / (Simulation.TickRate * 20) * MathF.PI / 4f;
                    sim.Send(new Command(Commands.MoveTo, player, mid + new Vec2(MathF.Cos(a), MathF.Sin(a)) * radius));
                }
                var before = clock.ElapsedTicks;
                sim.Step();
                second += clock.ElapsedTicks - before;
                if ((t + 1) % Simulation.TickRate == 0) { worst = Math.Max(worst, second); second = 0; }
            }
            clock.Stop();
            var s = clock.Elapsed.TotalSeconds;
            var us = 1e6 / Stopwatch.Frequency;
            Console.WriteLine($"bench {name}: {ticks} ticks in {s:0.00} s = {ticks / s:0} ticks/s, mean {s * 1e6 / ticks:0.0} us/tick, worst second {worst * us / Simulation.TickRate:0.0} us/tick, {sim.World.NextId} entity ids");
        }
    }
}
