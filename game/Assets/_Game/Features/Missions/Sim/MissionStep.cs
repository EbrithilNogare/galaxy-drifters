using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>One step of the chain that teaches the first minutes (task teach-chain; decisions 2026-12-16 "The first hour is taught like an MMO"): an entry of a main mission's "steps" in data/missions.json.
    /// <see cref="Do"/> is the short line on the HUD while the step is open, <see cref="Say"/> what Earth Control says when it starts, <see cref="Check"/> what finishes it (one of the kinds below):
    /// <c>took</c> the main mission is the tracked order, <c>hold</c> + <c>n</c> the hold has n of a resource, <c>given</c> pieces were handed in for the main mission, <c>event</c> the ship got an event of
    /// that type (and, with <c>command</c>, the ship also sent a command that starts so: data names what other features say, as data/xp.json does, so this feature names none of them);
    /// <c>{}</c> none: the mission's own hand-in finishes the step. <c>took</c> and <c>given</c> are written as 1.</summary>
    public sealed class MissionStep
    {
        public const string Took = "took", Hold = "hold", Given = "given", Event = "event", None = "";

        public string Id { get; }
        public string Do { get; }
        public string Say { get; }
        /// <summary>The kind of the check (<see cref="Took"/> ... <see cref="None"/>), its resource and amount (only <see cref="Hold"/> has them).</summary>
        public string Check { get; }
        /// <summary>For <see cref="Event"/>, data "dock": the step is done at the station, so the way leads there whatever the hold has.</summary>
        public bool Dock { get; }
        public string Resource { get; }
        public int N { get; }
        /// <summary>For <see cref="Event"/>: the event type, and the start of a command type that must go with it (null: none).</summary>
        public string EventType { get; }
        public string Command { get; }

        public MissionStep(Fields f)
        {
            Id = f.String("id"); Do = f.String("do"); Say = f.String("say"); Dock = f.Has("dock") && f.Bool("dock");
            if (Id.Length == 0 || Id.Length > 32) throw f.Bad("id", $"is \"{Id}\", must be 1 to 32 characters");
            if (Do.Length == 0 || Do.Length > 120) throw f.Bad("do", $"is {Do.Length} characters, must be 1 to 120");
            if (Say.Length == 0 || Say.Length > 160) throw f.Bad("say", $"is {Say.Length} characters, must be 1 to 160");
            var check = f.Object("check", c =>
            {
                string kind = None, resource = null, eventType = null, command = null;
                int n = 0, kinds = 0;
                foreach (var k in new[] { Took, Hold, Given, Event })   // data is read once at start
                {
                    if (!c.Has(k)) continue;
                    kind = k; kinds++;
                }
                if (kinds > 1) throw c.Bad("check", $"has more than one check kind (one of took, hold, given, event, or none)");
                if (kind == Hold)
                {
                    resource = c.String("hold"); n = c.Int("n");
                    if (n < 1 || n > 100000) throw c.Bad("n", $"is {n}, must be 1 to 100000");
                }
                else if (kind == Event)
                {
                    eventType = c.String("event");
                    if (eventType.Length == 0 || eventType.Length > 64) throw c.Bad("event", $"is {eventType.Length} characters, must be 1 to 64");
                    if (c.Has("command"))
                    {
                        command = c.String("command");
                        if (command.Length == 0 || command.Length > 64) throw c.Bad("command", $"is {command.Length} characters, must be 1 to 64");
                    }
                }
                else if (kind != None && c.Int(kind) != 1) throw c.Bad(kind, $"is {c.Int(kind)}, must be 1");
                return (kind, resource, n, eventType, command);
            });
            Check = check.kind; Resource = check.resource; N = check.n; EventType = check.eventType; Command = check.command;
        }

        internal IEnumerable<(string Topic, string Id)> Links()
        {
            if (Resource != null) yield return ("resources", Resource);
        }
    }
}
