using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.DevTools.Scenarios
{
    /// <summary>A picture-worth of state a scenario asked for.</summary>
    public sealed class Snapshot
    {
        public string Name { get; init; }
        public int Tick { get; init; }
        public Json State { get; init; }
        /// <summary>What the step asked the real build to show (see <see cref="Step.Screen"/>); null when it asked nothing.</summary>
        public string Screen { get; init; }
        public float ScreenAt { get; init; } = -1f;
        public string ScreenTab { get; init; }
    }

    /// <summary>An expectation that did not hold.</summary>
    public sealed class Failure
    {
        public int Step { get; init; }
        public int Tick { get; init; }
        public string Message { get; init; }
        public override string ToString() => $"steps[{Step}] (tick {Tick}): {Message}";
    }

    public sealed class ScenarioResult
    {
        public string Name { get; init; }
        public int Ticks { get; init; }
        public string Hash { get; init; }
        public int Checked { get; init; }
        public IReadOnlyList<Failure> Failures { get; init; }
        public IReadOnlyList<Snapshot> Snapshots { get; init; }
        public IReadOnlyList<EventRecord> Events { get; init; }
        public bool Ok => Failures.Count == 0;
    }

    /// <summary>The scenario interpreter, written once for the Sim runner, the dev build's TestBridge and the tests: steps the Sim to each
    /// step's tick and runs it. A command is queued for the tick after; an expectation reads the state at that tick; a snapshot ends
    /// <see cref="Advance"/> so the caller can look (the build draws a picture) before it goes on. Deterministic: the same scenario
    /// gives the same <see cref="ScenarioResult.Hash"/>. Failed expectations are collected, the run goes on.</summary>
    public sealed class ScenarioRun
    {
        public const int MaxEvents = 200000;

        readonly Scenario scenario;
        readonly List<EventRecord> events = new List<EventRecord>();
        readonly List<Failure> failures = new List<Failure>();
        int next, checkedCount;

        public Simulation Sim { get; }

        ScenarioRun(Scenario scenario, Simulation sim) { this.scenario = scenario; Sim = sim; }

        /// <param name="create">Makes the Sim of a new game from the seed, every feature on.</param>
        /// <param name="dataHash">The hash of the data this host runs with; a scenario recorded with other data is refused.</param>
        public static ScenarioRun Start(Scenario scenario, Func<ulong, Simulation> create, string dataHash = null) =>
            Start(scenario, (seed, system) => system == null ? create(seed) : throw new ScenarioException("start.system: this host starts a new game in the start system only"), dataHash);

        /// <param name="create">Makes the Sim of a new game from the seed and the system it starts in (null: the start kit's), every feature on.</param>
        public static ScenarioRun Start(Scenario scenario, Func<ulong, string, Simulation> create, string dataHash = null)
        {
            if (scenario.DataHash != null && dataHash != null && scenario.DataHash != dataHash)
                throw new ScenarioException($"start.dataHash: the scenario was made with data {scenario.DataHash}, this is {dataHash}: record it again, or delete start.dataHash");
            var sim = create((ulong)scenario.Seed, scenario.System) ?? throw new ScenarioException("the game made no Sim");
            if (sim.Tick != 0) throw new ScenarioException("a scenario starts from a Sim at tick 0");
            foreach (var b in scenario.Bodies) sim.World.Bodies.Set(sim.World.Create(), Body.At(b.Pos, b.Vel));
            return new ScenarioRun(scenario, sim);
        }

        public IReadOnlyList<Failure> Failures => failures;
        public IReadOnlyList<EventRecord> Events => events;

        /// <summary>Runs steps until the next snapshot (returned) or the end (false).</summary>
        public bool Advance(out Snapshot snapshot)
        {
            snapshot = null;
            while (next < scenario.Steps.Count)
            {
                var step = scenario.Steps[next++];
                RunTo(step.At);
                switch (step.Kind)
                {
                    case StepKind.Command:
                        if (step.CommandEntity == null) { Sim.Send(step.Command); break; }
                        if (step.CommandEntity.TryGet(StateJson.Of(Sim), out var target, out var why) && target["id"] != null)
                            Sim.Send(new Command(step.Command.Type, target["id"].AsInt(), step.Command.Point));
                        else failures.Add(new Failure { Step = step.Index, Tick = Sim.Tick, Message = $"command {step.Command.Type}: no entity at that path ({why ?? "it has no id"})" });
                        break;
                    case StepKind.Expect:
                        checkedCount++;
                        var problem = Check(step.Expect);
                        if (problem != null) failures.Add(new Failure { Step = step.Index, Tick = Sim.Tick, Message = problem });
                        break;
                    default:
                        snapshot = new Snapshot { Name = step.Snapshot, Tick = Sim.Tick, State = StateJson.Of(Sim), Screen = step.Screen, ScreenAt = step.ScreenAt, ScreenTab = step.ScreenTab };
                        return true;
                }
            }
            return false;
        }

        /// <summary>Runs to the end.</summary>
        public ScenarioResult Run()
        {
            var snapshots = new List<Snapshot>();
            while (Advance(out var s)) snapshots.Add(s);
            return Result(snapshots);
        }

        public ScenarioResult Result(IReadOnlyList<Snapshot> snapshots) => new ScenarioResult
        {
            Name = scenario.Name, Ticks = Sim.Tick, Hash = Sim.Hash().ToString("x16", System.Globalization.CultureInfo.InvariantCulture),
            Checked = checkedCount, Failures = failures, Snapshots = snapshots, Events = events,
        };

        void RunTo(int tick)
        {
            while (Sim.Tick < tick)
            {
                Sim.Step();
                foreach (var e in Sim.Events.Items)
                {
                    if (events.Count >= MaxEvents) throw new ScenarioException($"more than {MaxEvents} events by tick {Sim.Tick}: the scenario is too long, or something emits every tick");
                    events.Add(new EventRecord(Sim.Tick, e));
                }
            }
        }

        string Check(Expectation x)
        {
            if (x.Event == null) return Expectations.Check(x, StateJson.Of(Sim));
            int seen = 0;
            foreach (var e in events)
                if (e.Type == x.Event && (x.Entity == 0 || e.Entity == x.Entity)) seen++;
            if (seen >= x.MinCount && (x.MaxCount < 0 || seen <= x.MaxCount)) return null;
            var wanted = x.MaxCount < 0 ? $"at least {x.MinCount}" : x.MinCount == x.MaxCount ? $"{x.MinCount}" : $"{x.MinCount} to {x.MaxCount}";
            return $"event {x.Event}{(x.Entity == 0 ? "" : " of entity " + x.Entity)}: seen {seen} time(s) so far, expected {wanted}";
        }
    }
}
