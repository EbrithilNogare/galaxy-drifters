using System;
using System.Collections.Generic;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using GD.DevTools.Scenarios;
using UnityEngine;
using UnityEngine.Scripting;

namespace GD.DevTools.Bridge
{
    /// <summary>The TestBridge's scenario part (docs/testing.md → TestBridge API): runScenario, exportReplay, perf.
    /// The game's Sim is replaced once, when the bridge is ready, by a new one of the same seed with a <see cref="CommandRecorder"/> as its last
    /// system (a replay needs every command; the clock has run only a few ticks by then). A scenario replaces it again with the scenario's own
    /// Sim and stops the clock; the views follow the driver's Sim, so each snapshot is drawn from the scenario's state.</summary>
    public sealed partial class TestBridge
    {
        const int PerfFrames = 120;

        DataSet data;
        string dataHash;
        CommandRecorder recorder;
        ulong seed;
        ScenarioRun run;
        readonly float[] frameMs = new float[PerfFrames];
        int frames;

        /// <summary>The Sim of a new game with every feature and the recorder (the factory for the game and for scenarios).</summary>
        Simulation NewSim(ulong newSeed) => NewSim(newSeed, null);

        /// <param name="system">The system to start in (a scenario's <c>start.system</c>), null: the start kit's.</param>
        Simulation NewSim(ulong newSeed, string system)
        {
            if (data == null)
            {
                data = GD.App.View.GameData.Load(out var text, false); // the game's own loader (its missing-bake error included)
                dataHash = DataHash.Of(text);
            }
            seed = newSeed;
            recorder = new CommandRecorder();
            return system == null ? NewGame.Create(newSeed, data, out _, recorder) : NewGame.In(system, newSeed, data, out _, recorder);
        }

        /// <summary>The game starts again from its seed with the recorder in it (and the data is loaded, so a scenario knows its hash).</summary>
        void Restart(ulong newSeed) => driver.Run(NewSim(newSeed));

        void Timed(float seconds) => frameMs[frames++ % PerfFrames] = seconds * 1000f;

        /// <summary>Starts a scenario in the game: its Sim replaces the game's and the clock stops (time moves only by the scenario).</summary>
        [Preserve] public void OnScenarioStart(string json) => Answer(() =>
        {
            run = ScenarioRun.Start(Scenario.Parse(json), (Func<ulong, string, Simulation>)NewSim, dataHash);
            driver.Run(run.Sim);
            driver.Freeze();
            return Json.Obj().Add("started", Json.Of(true)).ToString();
        });

        /// <summary>Runs to the next snapshot and answers it (name, tick, state); at the end answers the summary instead.</summary>
        [Preserve] public void OnScenarioNext(string _) => Answer(() =>
        {
            if (run == null) throw new InvalidOperationException("no scenario is running: call gd.runScenario(json)");
            if (run.Advance(out var snap))
            {
                if (snap.Screen != null) GD.Core.View.ScreenRemote.Open?.Invoke(snap.Screen, snap.ScreenAt, snap.ScreenTab);   // the snapshot shows a menu screen (the tool draws two frames, then takes the picture)
                var o = Json.Obj().Add("name", Json.Of(snap.Name)).Add("tick", Json.Of(snap.Tick)).Add("state", snap.State);
                return Json.Obj().Add("done", Json.Of(false)).Add("snapshot", o).ToString();
            }
            var result = run.Result(new List<Snapshot>());
            run = null;
            var failures = Json.Arr();
            foreach (var f in result.Failures) failures.Add(Json.Obj().Add("step", Json.Of(f.Step)).Add("tick", Json.Of(f.Tick)).Add("message", Json.Of(f.Message)));
            var summary = Json.Obj().Add("name", Json.Of(result.Name ?? "")).Add("ticks", Json.Of(result.Ticks)).Add("hash", Json.Of(result.Hash))
                .Add("checked", Json.Of(result.Checked)).Add("failures", failures).Add("events", Json.Of(result.Events.Count));
            return Json.Obj().Add("done", Json.Of(true)).Add("result", summary).ToString();
        });

        /// <summary>The run so far (seed, data hash, every command with its tick) as a scenario, ending in a snapshot "end".</summary>
        [Preserve] public void OnExportReplay(string _) => Answer(() => recorder.Export(seed, dataHash, driver.Sim.Tick));

        /// <summary>Milliseconds of the last frames (at most 120): count, average, longest.</summary>
        [Preserve] public void OnPerf(string _) => Answer(() =>
        {
            int n = Math.Min(frames, PerfFrames);
            float sum = 0f, max = 0f;
            for (int i = 0; i < n; i++) { sum += frameMs[i]; max = Math.Max(max, frameMs[i]); }
            return Json.Obj().Add("frames", Json.Of(n)).Add("avgMs", Json.Of(n == 0 ? 0f : (float)Math.Round(sum / n, 2))).Add("maxMs", Json.Of((float)Math.Round(max, 2))).ToString();
        });
    }
}
