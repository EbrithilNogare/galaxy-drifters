using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine.Events;

namespace GD.Features.Missions.View
{
    /// <summary>What the Active tab says of one order: its name, the next step in one sentence, what it pays, Earth's own words, and its keys: one big key that is always the next thing to do
    /// (Take the order, Load, Hand in, Hand over, else the course there) and the small ones (On HUD, Skip lesson, Drop). MissionsScreen.Active.cs draws it.</summary>
    public sealed partial class MissionsScreen
    {
        /// <summary>What one order is, read once.</summary>
        sealed class Brief
        {
            public string Key, Station, Resource, Title;
            public bool IsMain, Story, Deliver, Counts, Carry, Aboard, Hunt;   // Story: a main or a side mission (Main); Deliver: one that flies somewhere; Carry: a Deliver contract; Hunt: a Hunt contract
            public MainMission Main;
            public int Progress;   // of the mission (MissionsFeature.ProgressOf)
            public ContractTuning Tuning;
            public DeliverRoute Route;   // where a Deliver contract goes
            public Bounty Bounty;        // a named bounty
            public int Index = -1, N, Lode, Antimatter, Left, Xp;
        }

        /// <summary>One key of an order.</summary>
        sealed class Act
        {
            public string Label;
            public UnityAction Click;
            public bool On;
        }

        Brief Read(in Orders o, string key)
        {
            var b = new Brief { Key = key, IsMain = key == MissionsFeature.Main, Main = MissionsFeature.Current(view.Data, o), Tuning = ContractTuning.Of(view.Data) };
            if (MissionsFeature.BountyId(key) is { } id)
            {
                foreach (var wanted in taken) if (wanted.Id == id) b.Bounty = wanted;
                b.Title = b.Bounty.Name; b.N = 1; b.Lode = b.Bounty.Lode; b.Antimatter = b.Bounty.Antimatter;
                return b;
            }
            if (MissionsFeature.Story(view.Data.Get(MainMission.Topic()), o, key) is { } story)
            {
                b.Story = true; b.Main = story; b.Progress = MissionsFeature.ProgressOf(o, story);
                if (b.IsMain || story.Kind == MainMission.Collect) MissionsView.Want(view, o, key, out b.Station, out b.Resource, out b.Left);
                b.Deliver = b.Main.Delivers; b.Counts = b.Main.Counts;
                b.N = b.Main.N; b.Lode = b.Main.Lode; b.Antimatter = b.Main.Antimatter; b.Xp = b.Main.Xp;
                b.Title = b.Main.Name;
                return b;
            }
            MissionsView.Want(view, o, key, out b.Station, out b.Resource, out b.Left);
            b.Index = int.Parse(key.Substring(1));
            var j = o.Active[b.Index];
            b.N = j.N; b.Lode = j.Pay; b.Xp = b.Tuning.Xp;   // contracts pay no Antimatter
            b.Carry = j.Delivers; b.Aboard = j.Aboard; b.Hunt = j.Hunts;
            b.Route = j.Delivers ? b.Tuning.Deliver?.Route(j.To) : null;
            b.Resource = j.Resource;   // Want says none for a delivery's goods (they are not in the hold); the words need it
            b.Title = MissionsFeature.JobName(view.Data, j);
            return b;
        }

        int InHold(string resource) => Held.Count(Sim.World, view.Player, resource);

        /// <summary>How much of a collect order is picked up: handed in or in the hold for it (<see cref="PickedUp"/>).</summary>
        int Picked(in Orders o, string key) => MissionsView.Picked(Sim, view.Player, view.Data.Get(MainMission.Topic()), MissionsFeature.Current(view.Data, o), o, key);

        /// <summary>What to do next, in one sentence.</summary>
        string NextStep(in Orders o, Brief b)
        {
            var main = b.Main;
            if (b.Bounty != null) return "Destroy " + b.Title + In(MissionsView.SystemCalled(view, b.Bounty.System));
            if (b.IsMain && MissionsFeature.OpenStep(view.Data, o) is { } lesson) return lesson.Do;
            if (b.Deliver)
            {
                if (main.Loads && b.Progress < 1) return "Load " + main.Cargo + " at " + b.Station;
                var way = MissionsView.InSystem(view, main) && Sim.World.Bodies.Has(view.Player) ? ", " + MissionsView.Away(Sim.World.Bodies.Get(view.Player).Pos, main.To(b.Progress)) : In(main.Goal.Where);
                return (main.Loads ? "Carry " + main.Cargo + " to " : "Fly to ") + main.Goal.Who + way;
            }
            if (b.Hunt)
            {
                var job = o.Active[b.Index];
                if (job.Left <= 0) return "Report to " + b.Tuning.From;
                return "Destroy " + UiWords.Spaced(job.Left) + (job.Done > 0 ? " more " : " ") + MissionsFeature.FoeName(b.Tuning, job) + In(MissionsFeature.FoePlace(b.Tuning, job));
            }
            if (b.Carry) return b.Aboard ? "Carry them to " + b.Route?.Station + In(b.Route?.Name) : "Load " + UiWords.Spaced(b.N) + " " + ResName(b.Resource) + " at " + b.Tuning.From;
            if (b.Counts)
            {
                var what = main.Objective(b.Resource == null ? null : ResName(b.Resource));
                what = char.ToUpperInvariant(what[0]) + what.Substring(1);
                return main.Kind == MainMission.Escape ? (o.Progress == 0 ? "Wake a pack, then " + main.Words : what) : main.Kind == MainMission.Sell ? what + " at any station" : what + In(main.Where);
            }
            if (!Way(o, b.Key, out var next)) return "";
            if (!next.Gather) return (Picked(o, b.Key) >= b.N ? "Hand in at " : "The hold is full: hand in at ") + b.Station;
            var lack = b.N - Picked(o, b.Key);
            var from = b.Story && main.Salvaged ? " from: " + Resource.Find(view.Data, main.Resource).Where : In(b.Story && main.Where != null ? main.Where : TableChart.Find(Chart(), next.System)?.Name);
            return "Pick up " + UiWords.Spaced(lack) + (lack < b.N ? " more " : " ") + ResName(b.Resource) + from;
        }

        /// <summary>A hunt for a lair's boss while the boss is away (the player beat it, before or after the mission opened): who, and when it is back; null otherwise.</summary>
        string Gone(Brief b)
        {
            var seconds = b.Story ? BossAway(b.Main) : 0;
            return seconds <= 0 ? null : char.ToUpperInvariant(b.Main.Quarry[0]) + b.Main.Quarry.Substring(1) + " is away. Back in " + MissionsFeature.Delay(seconds) + ".";
        }

        /// <summary>The seconds until the boss of the mission's lair is home again; 0: it is, or the mission hunts no lair.</summary>
        int BossAway(MainMission m)
        {
            var store = m?.Lair == null ? null : Sim.World.Find<Fallen>();
            if (store == null || !store.Has(view.Player)) return 0;
            var died = store.Get(view.Player).At(m.Lair);
            var lair = died < 0 ? null : TableChart.Find(Chart(), m.PlaceSystem)?.LairOf(m.Lair);
            if (lair == null) return 0;
            var now = WallClock.Second(Sim);
            return (int)System.Math.Max(0, System.Math.Min(died, now) + lair.BackSeconds - now);
        }

        /// <summary>Where the order leads now (<see cref="TableStops"/>); false when there is no such order.</summary>
        bool Way(in Orders o, string key, out TableStop next) => TableStops.Of(view.Data, Chart(), o, key, MissionsView.Ship(view, Sim, view.Player), out next, out _);

        static string In(string place) => string.IsNullOrEmpty(place) ? "" : " in " + place;

        /// <summary>How far an order is, for its card: a word or a count, and the bar's two halves (<paramref name="have"/>, and <paramref name="picked"/> behind it).</summary>
        string Short(in Orders o, Brief b, out int have, out int need, out int picked)
        {
            picked = 0;
            if (b.Bounty != null) { have = 0; need = 1; return "Wanted"; }
            if (b.Deliver && b.Main.Loads) { have = o.Progress; need = 2; return o.Progress < 1 ? "Load" : "Hand over"; }   // half: aboard, full: handed over
            if (b.Carry) { have = b.Aboard ? 1 : 0; need = 2; return b.Aboard ? "Hand over" : "Load"; }
            if (b.Hunt) { var job = o.Active[b.Index]; have = job.Done; need = job.N; return job.Left > 0 ? Of(have, need) : "Report"; }
            have = b.Progress; need = b.N;
            if (b.Deliver) return b.Main.Marks.Length > 0 ? Of(have, need) : "Find it";
            if (b.Counts) return b.Main.Kind == MainMission.Escape ? "Get away" : Of(have, need);
            have = b.N - b.Left;
            picked = Picked(o, b.Key);
            return picked >= b.N ? "Hand in" : Of(picked, b.N);
        }

        static string Of(int have, int need) => UiWords.Spaced(have) + " / " + UiWords.Spaced(need);

        /// <summary>What an order pays, in one line: "5 000 LD / 10 AM / 60 XP / Jump drive"; a technology is ??? while it is secret or the parts are not aboard.</summary>
        string PayLine(in Orders o, Brief b)
        {
            var s = new List<string>();
            if (b.Lode > 0) s.Add(UiWords.Spaced(b.Lode) + UiWords.LD);
            if (b.Antimatter > 0) s.Add(UiWords.Spaced(b.Antimatter) + UiWords.AM);
            if (b.Xp > 0) s.Add(b.Xp + " XP");
            if (b.Bounty != null) s.Add("Skill\u00A0point");
            if (b.Story && b.Main.Extra != null) s.Add(b.Main.Extra);
            if (b.Story && b.Main.GivesName != null) s.Add(b.Main.Secret || b.Deliver && b.Progress < 1 ? "Technology\u00A0???" : b.Main.GivesName);
            return string.Join("\u00A0/ ", s);   // a line never starts with the stroke
        }

        /// <summary>Earth's own words about an order; a bounty's are its race's.</summary>
        string Asked(in Orders o, Brief b) => "\"" + (b.Bounty != null ? b.Bounty.Words : b.Story ? b.Main.Ask : MissionsFeature.Line(view.Data, b.Tuning, o.Active[b.Index])) + "\"";

        /// <summary>The big key as it is shown (the tests read and press it); null without an order.</summary>
        public (string Label, UnityAction Click)? BigKey { get; private set; }

        /// <summary>The big key: the next thing to do. Handing in when the Sim would take it now, else the way there.</summary>
        Act NextKey(in Orders o, Brief b)
        {
            var key = b.Key;
            if (Taking(o, b)) return new Act { Label = "Take the order", Click = () => Send(MissionsFeature.TrackOf(key)), On = true };
            if (!Way(o, key, out var next)) return null;
            if (b.Bounty != null)
            {
                var there = next.System == (view.Hud.Here?.Id ?? MissionsView.Home(view));
                var at = there ? next.At : (Vec2?)null;
                var name = there ? next.Name : TableChart.Find(Chart(), next.System)?.Name ?? next.System;
                return new Act { Label = "Set course to " + name, Click = () => SetCourse(key, at, null), On = true };
            }
            var collects = !b.Counts && !b.Deliver && !b.Carry && !b.Hunt;
            var lesson = b.IsMain ? MissionsFeature.OpenStep(view.Data, o) : null;
            var docked = Sim.World.Bodies.Has(view.Player) && Dock.At(Sim.World, Sim.World.Bodies.Get(view.Player).Pos, out var dock) ? dock.Name : null;
            var trades = lesson is { Check: MissionStep.Event } && !next.Gather;   // sell, buy and fit: the hold is not Earth's now
            if (trades && docked == next.Name) return new Act { Label = "Open Trade", Click = () => ScreenRemote.Open?.Invoke("Trade", -1f, null), On = true };
            var gives = !b.Counts && !trades && lesson is not { Check: MissionStep.Hold } && (!collects || Picked(o, key) > b.N - b.Left);   // of the hold only what is for this order
            if (gives && MissionsView.Answers(view, Sim, view.Player, o, key))
                return new Act { Label = b.Deliver && b.Main.Loads || b.Carry && !b.Aboard ? "Load" : b.Carry ? "Hand over" : "Hand in", Click = () => Send(MissionsFeature.GiveOf(key)), On = true };
            var here = view.Hud.Here?.Id ?? MissionsView.Home(view);
            var flies = b.Deliver && (!b.Main.Loads || b.Progress >= 1) && next.System == here;   // the parts are aboard: the miners, else the station first
            var lone = b.Story && b.Main.Kill != null && next.System == here;   // the one ship of a side hunt lives at one place
            var place = flies ? b.Main.To(b.Progress).At : lone ? b.Main.Goal.At : (Vec2?)null;
            var station = next.Kind == TableKind.Station && !next.Gather && !b.Counts && docked != next.Name ? next.Name : null;
            var who = b.Story && b.Main.Side && (flies || lone) ? b.Main.Goal.Who : next.Name;   // "where they sleep", "the Wakeful ship"
            var label = next.System != here ? "Set course to " + (TableChart.Find(Chart(), next.System)?.Name ?? next.System) : flies || lone || station != null ? "Set course to " + who : "Show on the map";   // rocks and enemies are all over the system
            return new Act { Label = label, Click = () => SetCourse(key, place, station), On = true };
        }

        /// <summary>The chain's first step: the order is still to be taken.</summary>
        bool Taking(in Orders o, Brief b) => b.IsMain && MissionsFeature.OpenStep(view.Data, o)?.Check == MissionStep.Took;

        /// <summary>The small keys beside the big one.</summary>
        List<Act> SideKeys(in Orders o, Brief b)
        {
            var keys = new List<Act>();
            var key = b.Key; var index = b.Index;
            var tracked = o.Track == key;
            if (!Taking(o, b)) keys.Add(new Act { Label = tracked ? "On HUD" : "Track", Click = () => Send(MissionsFeature.TrackOf(tracked ? null : key)), On = tracked });
            if (b.IsMain && MissionsFeature.OpenStep(view.Data, o) != null) keys.Add(new Act { Label = "Skip lesson", Click = () => Send(MissionsFeature.Skip) });   // the comms card's Skip, kept here
            if (b.Bounty != null) { var id = b.Bounty.Id; keys.Add(new Act { Label = "Drop", Click = () => Send(MissionsFeature.DropBountyOf(id)) }); }
            else if (!b.Story) keys.Add(new Act { Label = "Drop", Click = () => Send(MissionsFeature.DropOf(index)) });
            return keys;
        }
    }
}
