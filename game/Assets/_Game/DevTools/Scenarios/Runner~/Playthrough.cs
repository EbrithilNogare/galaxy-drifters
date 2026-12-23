using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using GD.Core.Sim;
using GD.Data;
using GD.DevTools.Bot;

namespace GD.DevTools.Scenarios.Runner
{
    /// <summary>The playthrough (docs/testing.md → The playthrough): the bot plays a new game on the Sim for N game hours and writes out/playthrough/milestones.json
    /// (what happened first, and when, in game ticks and seconds). Started by <c>npm run playthrough</c> (tools/playthrough.js, which also writes the report).
    /// Exit 0 = played to the end, 1 = the bot got stuck, 2 = bad arguments or data. A Sim exception is a crash (exit code 1 from the runtime, text on stderr).</summary>
    static class Playthrough
    {
        public static int Run(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            double hours = 3, skill = 0.8;
            ulong seed = 1;
            string plan = null, outDir = Path.Combine("out", "playthrough");
            for (int i = 0; i < args.Length; i++)
            {
                var more = i + 1 < args.Length;
                if (args[i] == "--hours" && more) hours = double.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (args[i] == "--skill" && more) skill = double.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (args[i] == "--seed" && more) seed = ulong.Parse(args[++i], CultureInfo.InvariantCulture);
                else if (args[i] == "--plan" && more) plan = args[++i];
                else if (args[i] == "--out" && more) outDir = args[++i];
                else { Console.Error.WriteLine("usage: playthrough [--hours N] [--skill 0.8] [--seed 1] [--plan plan.json] [--out folder]"); return 2; }
            }
            if (!(hours > 0 && hours <= 400) || !(skill > 0 && skill <= 1)) { Console.Error.WriteLine("--hours must be 0 to 400 and --skill above 0 and at most 1"); return 2; }
            var outRoot = Path.GetFullPath("out") + Path.DirectorySeparatorChar;
            if (!(Path.GetFullPath(outDir) + Path.DirectorySeparatorChar).StartsWith(outRoot, StringComparison.Ordinal)) { Console.Error.WriteLine("--out: the folder must be under out/"); return 2; }

            var host = Host.Load(".");
            var data = BotData.Read(host.Files);
            var bot = new AiPlayer(host.NewGame(seed), data, BotPlan.Read(plan == null ? null : File.ReadAllText(plan), data), (float)skill, seed, new Galaxy(host, seed));
            var clock = Stopwatch.StartNew();
            var end = (int)Math.Round(hours * 3600 * Simulation.TickRate);
            bot.Run(end);
            clock.Stop();
            var encounters = Encounters.Measure(host, seed, new[] { data.Home, "narrows" }, 10, 3);   // the start system and the first one beyond it

            Directory.CreateDirectory(outDir);
            var doc = Json.Obj().Add("version", Json.Of(1)).Add("hours", Json.Of((float)hours)).Add("skill", Json.Of((float)skill)).Add("seed", Json.Of((int)seed))
                .Add("tickRate", Json.Of(Simulation.TickRate)).Add("ticks", Json.Of(bot.Ticks)).Add("stuck", Json.Of(bot.Stuck)).Add("stuckNote", Json.Of(bot.StuckNote))
                .Add("wallSeconds", Json.Of((float)clock.Elapsed.TotalSeconds)).Add("end", bot.Summary()).Add("milestones", bot.Ms.ToJson()).Add("encounters", encounters);
            File.WriteAllText(Path.Combine(outDir, "milestones.json"), doc + "\n");
            Console.WriteLine($"playthrough: {hours} h at skill {skill} (seed {seed}): {bot.Ticks / (double)Simulation.TickRate / 3600:0.00} game hours in {clock.Elapsed.TotalSeconds:0.0} s, {bot.Ms.Items.Count} milestones{(bot.Stuck ? ", STUCK" : "")}");
            return bot.Stuck ? 1 : 0;
        }
    }
}
