using System;
using System.IO;
using System.Text;
using GD.Data;

namespace GD.DevTools.Scenarios.Runner
{
    /// <summary>The Sim runner (docs/testing.md → The three runners): plays one scenario on the Sim, with no engine, and writes what
    /// happened to out/sim/&lt;name&gt;/. Started by <c>npm run sim -- &lt;scenario.json&gt;</c> (tools/sim.js) from the repo root.
    /// Exit 0 = every expectation held, 1 = one failed, 2 = the scenario or the data could not be read.</summary>
    static class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false); // the failure text has a "±"
            if (args.Length > 0 && args[0] == "playthrough") return Playthrough.Run(args[1..]);   // the bot plays instead of a scenario (docs/testing.md → The playthrough)
            if (args.Length > 0 && args[0] == "bench") return Bench.Run(args[1..]);   // the Sim's tick time (Bench)
            string file = null, outDir = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--out" && i + 1 < args.Length) outDir = args[++i];
                else if (file == null && !args[i].StartsWith("--", StringComparison.Ordinal)) file = args[i];
                else return Usage();
            }
            if (file == null) return Usage();
            try { return Play(file, outDir); }
            catch (Exception e) when (e is ScenarioException || e is DataException || e is JsonException || e is IOException || e is UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"{file}: {e.Message}");
                return 2;
            }
        }

        static int Usage()
        {
            Console.Error.WriteLine("usage: npm run sim -- <scenario.json> [--out <folder>]   (default folder: out/sim/<scenario name>)");
            return 2;
        }

        static int Play(string file, string outDir)
        {
            var scenario = Scenario.Parse(File.ReadAllText(file));
            var name = scenario.Name ?? Path.GetFileNameWithoutExtension(file);
            var result = Host.Load(".").Start(scenario).Run();

            outDir ??= Path.Combine("out", "sim", name);
            // Old pictures are deleted from the folder, so it must be one under out/ (the ignored place for what tools write)
            var outRoot = Path.GetFullPath("out") + Path.DirectorySeparatorChar;
            if (!(Path.GetFullPath(outDir) + Path.DirectorySeparatorChar).StartsWith(outRoot, StringComparison.Ordinal))
                throw new IOException($"--out {outDir}: the folder must be under out/");
            Directory.CreateDirectory(outDir);
            foreach (var old in Directory.GetFiles(outDir))
            {
                var n = Path.GetFileName(old);
                if (n.StartsWith("state-", StringComparison.Ordinal) || n.StartsWith("map-", StringComparison.Ordinal) || n == "events.ndjson" || n == "result.json") File.Delete(old);
            }
            foreach (var s in result.Snapshots)
            {
                File.WriteAllText(Path.Combine(outDir, $"state-{s.Name}.json"), Pretty(s.State) + "\n");
                File.WriteAllText(Path.Combine(outDir, $"map-{s.Name}.svg"), MapSvg.Draw(s.State, $"{name}: {s.Name}"));
            }
            var ndjson = new StringBuilder();
            foreach (var e in result.Events) ndjson.Append(StateJson.EventJson(e)).Append('\n');
            File.WriteAllText(Path.Combine(outDir, "events.ndjson"), ndjson.ToString());
            File.WriteAllText(Path.Combine(outDir, "result.json"), Pretty(Summary(result, name)) + "\n");

            Console.WriteLine($"{name}: {result.Ticks} ticks, hash {result.Hash}, {result.Checked} expectation(s), {result.Failures.Count} failed, {result.Snapshots.Count} snapshot(s), {result.Events.Count} event(s)");
            foreach (var f in result.Failures) Console.WriteLine("  FAILED " + f);
            Console.WriteLine($"  wrote {outDir.Replace('\\', '/')}/");
            return result.Ok ? 0 : 1;
        }

        static Json Summary(ScenarioResult r, string name)
        {
            var failures = Json.Arr();
            foreach (var f in r.Failures) failures.Add(Json.Obj().Add("step", Json.Of(f.Step)).Add("tick", Json.Of(f.Tick)).Add("message", Json.Of(f.Message)));
            var snaps = Json.Arr();
            foreach (var s in r.Snapshots) snaps.Add(Json.Of(s.Name));
            return Json.Obj().Add("name", Json.Of(name)).Add("ok", Json.Of(r.Ok)).Add("ticks", Json.Of(r.Ticks)).Add("hash", Json.Of(r.Hash))
                .Add("checked", Json.Of(r.Checked)).Add("failures", failures).Add("snapshots", snaps).Add("events", Json.Of(r.Events.Count));
        }

        /// <summary>JSON for people: one member or item per line, except where the compact form is short.</summary>
        static string Pretty(Json j)
        {
            var sb = new StringBuilder();
            Pretty(j, sb, 0);
            return sb.ToString();
        }

        static void Pretty(Json j, StringBuilder sb, int depth)
        {
            var compact = j.ToString();
            if (compact.Length <= 90 || (j.Kind != JsonKind.Array && j.Kind != JsonKind.Object)) { sb.Append(compact); return; }
            var pad = new string(' ', 2 * (depth + 1));
            if (j.Kind == JsonKind.Array)
            {
                sb.Append("[\n");
                for (int i = 0; i < j.Count; i++) { sb.Append(pad); Pretty(j.Items[i], sb, depth + 1); sb.Append(i + 1 < j.Count ? ",\n" : "\n"); }
                sb.Append(new string(' ', 2 * depth)).Append(']');
                return;
            }
            sb.Append("{\n");
            for (int i = 0; i < j.Count; i++)
            {
                var key = j.Keys[i];
                sb.Append(pad).Append(Json.Of(key)).Append(": ");
                Pretty(j[key], sb, depth + 1);
                sb.Append(i + 1 < j.Count ? ",\n" : "\n");
            }
            sb.Append(new string(' ', 2 * depth)).Append('}');
        }
    }
}
