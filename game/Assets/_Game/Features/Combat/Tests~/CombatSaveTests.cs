using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>Combat's part of the save (docs/design/12-save.md → Loading): the HP of the ship flown (0 = a whole hull), the shield (brought down to what is fitted on the first tick), the salvage.</summary>
    public class CombatSaveTests
    {
        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Loaded(int hp, int shield, out int player)
        {
            var save = new SaveData { Shield = shield };
            save.Ships[0].Hp = hp;
            return NewGame.Create(1, Repo(), out player, save, 0);
        }

        [Test]
        public void SavedHpComesBackAndNoHpIsAWholeHull()
        {
            var hull = Ships.Find(Repo(), "nano").Hull;
            Assert.That(Loaded(40, 0, out var p).World.Find<Fighter>().Get(p).Hp, Is.EqualTo(40f));
            Assert.That(Loaded(0, 0, out p).World.Find<Fighter>().Get(p).Hp, Is.EqualTo((float)hull));
            Assert.That(Loaded(hull * 10, 0, out p).World.Find<Fighter>().Get(p).Hp, Is.EqualTo((float)hull));
        }

        [Test]
        public void AShieldOverWhatIsFittedComesDownOnTheFirstTick()
        {
            var sim = Loaded(40, 5000, out var player);
            Assert.That(GameSave.Capture(sim, player, null, 0).Shield, Is.EqualTo(5000), "nothing changes before the first tick");
            sim.Step();
            ref var f = ref sim.World.Find<Fighter>().Get(player);
            Assert.That(f.Shield, Is.EqualTo(f.ShieldMax));
        }

        [Test]
        public void SalvageAtTheLimitThatLootsMoreStillSaves()
        {
            var data = Repo();
            var save = new SaveData();
            var resources = data.Get(Resource.Topic());
            for (int i = 0; i < resources.Count; i++) save.Cargo.Add(resources[i].Src == Resource.Salvage ? Save.MaxCount : 0);
            var sim = NewGame.Create(1, data, out var player, save, 0);
            sim.Step(2);
            sim.World.Find<Salvage>().Get(player).Items.Add("scrap", 4);   // a loot
            var saved = GameSave.Capture(sim, player, save, 0);
            Assert.That(Save.Write(saved, GameSave.Rules(data)), Does.Contain(Save.MaxCount.ToString()));
        }
    }
}
