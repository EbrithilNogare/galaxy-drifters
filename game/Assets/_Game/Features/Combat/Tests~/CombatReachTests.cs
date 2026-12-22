using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>Who can be fought and how far (decisions 2026-12-14): a friendly pilot (Core's Npc.Friendly) is never a fighter; the beam reaches farther the higher the fitted lasers' level. Entity 3 is a Mining crew ship, 4 its mate.</summary>
    public class CombatReachTests
    {
        const int Crew = 3, Other = 4;

        static void Put(Simulation sim, int id, Vec2 at) => sim.World.Bodies.Get(id) = Body.At(at);

        static void Run(Simulation sim, int ticks, int hold, Vec2 at)
        {
            for (int i = 0; i < ticks; i++) { if (sim.World.Alive(hold)) Put(sim, hold, at); sim.Step(); }
        }

        static void Aim(Simulation sim, int target)
        {
            sim.Send(new Command(Combat.Sim.Combat.Focus, target));
            sim.Send(new Command(Combat.Sim.Combat.Fire, target));
        }

        [Test]
        public void AFriendlyPilotIsNeverAFighterEvenOfAClassThatCanBeFought()
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player);
            sim.Step(1);
            ref var npc = ref sim.World.Npcs.Get(Crew);
            npc.Friendly = true;   // a Mid Transporter flown by one of ours (Core's mark: Combat knows no feature that sets it)
            Put(sim, Crew, new Vec2(10, 0));
            Aim(sim, Crew);
            Run(sim, 2 * 30, Crew, new Vec2(10, 0));
            var fighters = sim.World.Find<Fighter>();
            Assert.That(fighters.Has(Crew), Is.False, "no fighter: nothing can aim at it or hit it");
            Assert.That(fighters.Get(player).Target, Is.EqualTo(0), "the player's guns took no aim");
            Assert.That(fighters.Has(Other), Is.True, "its mate still can be fought");
        }

        [TestCase(1f, 31f, true), TestCase(1f, 34f, false), TestCase(2.5f, 36f, true), TestCase(2.5f, 39f, false), TestCase(4f, 42f, true), TestCase(4f, 44f, false)]
        public void TheBeamReachesFartherTheHigherTheLaserLevel(float level, float cells, bool hits)
        {
            // data/combat.json: 645 px (32.25 cells) at level 1, 4/3 of that at level 4 (the top of data/marks.json), in a straight line between: 2.5 → 37.6 cells, 4 → 43
            var data = AppSimTests.RepoData();
            var systems = System.Array.FindAll(FeatureList.Systems(data), s => s.GetType().Name != "FitSystem");   // no fitting: the test writes the ship's numbers itself
            var sim = new Simulation(1, systems);
            var player = NewGame.Start(sim, data, null, 0);
            sim.World.Stats.Set(player, new ShipStats { Speed = 100, Dps = 20, GunLevel = level });
            sim.Step(2);
            var fighters = sim.World.Find<Fighter>();
            var at = new Vec2(-cells, 0);   // west of the start, away from Earth Station's safe zone
            Put(sim, Crew, at);
            Aim(sim, Crew);
            Run(sim, 5, Crew, at);
            Assert.That(fighters.Get(player).Beaming, Is.EqualTo(hits), $"level {level} at {cells} cells");
            Assert.That(fighters.Get(Crew).Shield < fighters.Get(Crew).ShieldMax, Is.EqualTo(hits), "the hit lands or nothing does");
        }

        /// <summary>The sounds hang on these events: every beam that starts ends with a Rest, and the ship hit is told what burns, a shield or the hull.</summary>
        [TestCase(true), TestCase(false)]
        public void ABeamSaysWhenItIsOverAndWhatItBurns(bool shield)
        {
            var data = AppSimTests.RepoData();
            var systems = System.Array.FindAll(FeatureList.Systems(data), s => s.GetType().Name != "FitSystem");
            var sim = new Simulation(1, systems);
            var player = NewGame.Start(sim, data, null, 0);
            sim.World.Stats.Set(player, new ShipStats { Speed = 100, Dps = 1, GunLevel = 1 });
            sim.Step(2);
            var fighters = sim.World.Find<Fighter>();
            var at = new Vec2(-10, 0);
            Aim(sim, Crew);
            int shots = 0, rests = 0, burns = 0;
            for (var i = 0; i < 5 * 36; i++)
            {
                Put(sim, Crew, at);
                if (!shield) fighters.Get(Crew).Shield = 0f;
                sim.Step();
                foreach (var e in sim.Events.Items)
                {
                    if (e.Type == Combat.Sim.Combat.Shot && e.Entity == player) shots++;
                    if (e.Type == Combat.Sim.Combat.Rest && e.Entity == player) { rests++; Assert.That(fighters.Get(player).Beaming, Is.False); }
                    if (e.Type == (shield ? Combat.Sim.Combat.OnShield : Combat.Sim.Combat.OnHull) && e.Entity == Crew && e.Other == player) burns++;
                }
            }
            Assert.That(shots, Is.InRange(4, 6), "a burst every 1.2 s");
            Assert.That(burns, Is.EqualTo(shots));
            Assert.That(rests, Is.InRange(shots - 1, shots));
        }
    }
}
