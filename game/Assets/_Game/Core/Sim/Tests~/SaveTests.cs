using System;
using GD.Core.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    public class SaveTests
    {
        [Test]
        public void SaveLoadAndPlayOnIsTheSameAsNeverSaving()
        {
            var straight = SimTests.Make(77);
            SimTests.Play(straight, 400);

            var first = SimTests.Make(77);
            SimTests.Play(first, 250);   // entity 3 died at tick 200
            var json = Save.Write(first);
            var loaded = new Simulation(0, new Drift(), new Motion());
            Save.Read(json, loaded);
            Assert.That(loaded.Hash(), Is.EqualTo(first.Hash()), "the loaded state differs");
            Assert.That(loaded.World.Alive(3), Is.False);

            SimTests.Play(loaded, 150);
            Assert.That(loaded.Hash(), Is.EqualTo(straight.Hash()), "the run after loading went another way");
            Assert.That(Save.Write(loaded), Is.EqualTo(Save.Write(straight)));
        }

        [Test]
        public void AnUpgradeStepBringsAnOldSaveToToday()
        {
            // A made-up history for the mechanism: version 1 called the tick "ticks", version 2 renamed it.
            var upgrades = new SaveUpgrades(save =>
            {
                save["tick"] = save["ticks"];
                save.Remove("ticks");
            });
            Assert.That(upgrades.Current, Is.EqualTo(2));
            const string v1 = "{\"version\":1,\"ticks\":90,\"rng\":\"00000000000000ff\",\"nextId\":3,"
                + "\"entities\":[{\"id\":2,\"body\":{\"pos\":[1.5,-2],\"prev\":[1,-2],\"vel\":[15,0]}}]}";
            var sim = new Simulation(0, new Motion());
            Save.Read(v1, sim, upgrades);
            Assert.That(sim.Tick, Is.EqualTo(90));
            Assert.That(sim.Rng.State, Is.EqualTo(255UL));
            Assert.That(sim.World.Bodies.Get(2).Pos, Is.EqualTo(new Vec2(1.5f, -2f)));
            Assert.That(sim.World.Alive(1), Is.False);
            Assert.That(sim.World.Create(), Is.EqualTo(3));

            var upgraded = upgrades.Upgrade(JObject.Parse(v1));
            Assert.That(upgraded.Value<int>("version"), Is.EqualTo(2));
            Assert.That(upgraded.ContainsKey("ticks"), Is.False);
        }

        [Test]
        public void TodaysSaveHasTodaysVersion()
        {
            var json = JObject.Parse(Save.Write(SimTests.Make(1)));
            Assert.That(json.Value<int>("version"), Is.EqualTo(Save.Upgrades.Current));
        }

        // Single quotes stand for double quotes. Hostile numbers must fail fast, never allocate or loop by them.
        [TestCase("{'version':99,'tick':0,'rng':'0','nextId':1,'entities':[]}", "unknown")]
        [TestCase("{'tick':0}", "no version")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':1}", "entities is missing")]
        [TestCase("{'version':1,'tick':'soon','rng':'0','nextId':1,'entities':[]}", "tick has the wrong type")]
        [TestCase("{'version':1,'tick':-5,'rng':'0','nextId':1,'entities':[]}", "negative")]
        [TestCase("{'version':1,'tick':0,'rng':'zz','nextId':1,'entities':[]}", "rng is not a hex number")]
        [TestCase("{'version':1,'tick':0,'rng':'1ffffffffffffffff','nextId':1,'entities':[]}", "rng is not a hex number")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':0,'entities':[]}", "nextId 0 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':2000000000,'entities':[]}", "nextId 2000000000 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':{}}", "wrong type")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[5]}", "not an entity")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':-1}]}", "id -1 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':0}]}", "id 0 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':5}]}", "id 5 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':2000000000}]}", "id 2000000000 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':2},{'id':2}]}", "appears twice")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':2,'body':{'pos':['a',1],'prev':[0,0],'vel':[0,0]}}]}", "needs two numbers")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':2,'body':{'pos':[1,2,3],'prev':[0,0],'vel':[0,0]}}]}", "needs two numbers")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':2,'body':{'pos':[{},1],'prev':[0,0],'vel':[0,0]}}]}", "needs two numbers")]
        [TestCase("not json", "broken")]
        public void ABrokenFutureOrHostileSaveIsRefused(string json, string says)
        {
            var e = Assert.Throws<FormatException>(() => Save.Read(json.Replace('\'', '"'), new Simulation(0)));
            Assert.That(e.Message, Does.Contain(says));
        }

        [Test]
        public void ANextIdAboveTheEntitiesIsKeptAndSafe()
        {
            var sim = new Simulation(0, new Motion());
            Save.Read("{\"version\":1,\"tick\":3,\"rng\":\"0\",\"nextId\":500,\"entities\":[{\"id\":7}]}", sim);
            Assert.That(sim.World.Alive(400), Is.False);
            sim.Step();
            sim.Hash();
            Assert.That(sim.World.Create(), Is.EqualTo(500));
        }

        [Test]
        public void LoadsOnlyIntoANewSimulation()
        {
            var sim = SimTests.Make(1);
            Assert.Throws<InvalidOperationException>(() => Save.Read(Save.Write(sim), sim));
        }
    }
}
