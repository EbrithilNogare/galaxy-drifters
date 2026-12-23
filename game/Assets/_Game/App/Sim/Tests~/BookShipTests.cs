using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>What Krett ships leave (docs/design/09-world.md → Languages, 10-lab.md): two pieces of their books for each one destroyed, and a tooth that starts its topic in the lab.</summary>
    public class BookShipTests
    {
        const long Now = 1_765_432_100;
        static readonly DataSet Data = AppSimTests.RepoData();

        static Simulation Game(out int player, SaveData save = null)
        {
            var sim = NewGame.Create(1, Data, out player, save ?? new SaveData { System = "swallow", X = 70, Y = 0, Level = 14 }, Now);
            sim.Step(6);
            return sim;
        }

        [Test]
        public void EveryPlaceLiesInsideItsSystemClearOfStationsAndTheHole()
        {
            var systems = Data.Get(GD.Features.Sol.Sim.StarSystem.Topic());
            foreach (var p in Data.Get(GD.Features.Books.Sim.BookRace.Topic()).SelectMany(r => r.Places))
            {
                var s = systems.Single(x => x.Id == p.System);
                Assert.That((p.At - s.Middle).Length, Is.LessThan(GD.Features.Sol.Sim.Chart.Radius(Data, s) - 20f), p.Id);
                foreach (var st in s.Stations) Assert.That((st.At - p.At).Length, Is.GreaterThan(st.Cells), p.Id);
                Assert.That((p.At - s.Middle).Length, Is.GreaterThan(40f), p.Id + ": the hole or the start is in the middle");
            }
        }

        [Test]
        public void AShipOfTheRaceGivesTwoToWhoDestroyedItAndAnotherShipNone()
        {
            var sim = NewGame.In("swallow", 1, Data, out var player);   // the start kit's ship: it has a laser
            sim.Step(6);
            var world = sim.World;
            var scout = Enumerable.Range(1, world.NextId - 1).First(id => world.Npcs.Has(id) && world.Npcs.Get(id).FoeId == "krett_scout");
            var fighters = world.Find<Fighter>();
            void Kill(int id)
            {
                fighters.Get(id).Hp = .01f; fighters.Get(id).Shield = 0f;
                world.Bodies.Get(player) = Body.At(world.Bodies.Get(id).Pos + new Vec2(10, 0));
                sim.Send(new Command(Combat.Fire, id));
                for (int i = 0; i < 60 && world.Alive(id); i++) { ref var me = ref fighters.Get(player); me.Hp = me.HpMax; sim.Step(); }
                Assert.That(world.Alive(id), Is.False);
            }
            Kill(scout);
            Assert.That(BookPieces.Of(sim.World, player, "krett").Have, Is.EqualTo(2));
            var other = Enumerable.Range(1, world.NextId - 1).First(id => world.Alive(id) && world.Npcs.Has(id) && world.Npcs.Get(id).FoeId == "krett_scout");
            world.Npcs.Get(other).Foe = "kiter";
            sim.Step(1);
            Kill(other);
            Assert.That(BookPieces.Of(sim.World, player, "krett").Have, Is.EqualTo(2), "no Krett, no pieces");
        }

        [Test]
        public void AToothFromAKrettWreckStartsItsTopicAndIsUsedUp()
        {
            var sim = Game(out var player);
            var salvage = sim.World.Find<Salvage>();
            string[] Waiting() => GameSave.Capture(sim, player, null, Now).Lab.Drops.ToArray();
            Assert.That(Waiting(), Is.Empty);
            salvage.Get(player).Items.Add("teeth", 3);
            sim.Step(1);
            Assert.That(Waiting(), Is.EqualTo(new[] { "teeth" }));
            sim.Send(new Command("lab.study:teeth", player));
            sim.Step(3);
            var save = GameSave.Capture(sim, player, null, Now);
            Assert.That((save.Lab.Research, save.Lab.Drops.Count, salvage.Get(player).Items.Of("teeth")), Is.EqualTo(("teeth", 0, 2)));
            Assert.That(Game(out var again, save).World.Find<Salvage>().Get(again).Items.Of("teeth"), Is.EqualTo(2), "the save keeps them");
            Assert.That(Data.Get(LootTable.Topic()).Single(l => l.Id == "krett_scout").Drops.Any(d => d.Resource == "teeth" && d.Min > 0), Is.True);
        }
    }
}
