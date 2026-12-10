using System;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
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
                save.Set("tick", save.Remove("ticks"));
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

            var upgraded = upgrades.Upgrade(Json.Parse(v1));
            Assert.That(upgraded.Need("version").AsInt(), Is.EqualTo(2));
            Assert.That(upgraded.Has("ticks"), Is.False);
        }

        [Test]
        public void TodaysSaveHasTodaysVersion()
        {
            var json = Json.Parse(Save.Write(SimTests.Make(1)));
            Assert.That(json.Need("version").AsInt(), Is.EqualTo(Save.Upgrades.Current));
        }

        [Test]
        public void TheSaveIsTheSameTextEveryTimeAndFloatsKeepTheirDecimalPoint()
        {
            var sim = new Simulation(0, new Motion());
            sim.World.Bodies.Set(sim.World.Create(), new Body { Pos = new Vec2(2f, -0.5f), Prev = Vec2.Zero, Vel = new Vec2(1e-5f, 3f) });
            const string expected = "{\"version\":1,\"tick\":0,\"rng\":\"0000000000000000\",\"nextId\":2,\"entities\":[{\"id\":1,"
                + "\"body\":{\"pos\":[2.0,-0.5],\"prev\":[0.0,0.0],\"vel\":[1E-05,3.0]}}]}";
            var text = Save.Write(sim);
            Assert.That(text.Replace(sim.Rng.State.ToString("x16"), "0000000000000000"), Is.EqualTo(expected));
            Assert.That(Save.Write(sim), Is.EqualTo(text));
        }

        [Test]
        public void ASaveOverTheServersLimitIsRefusedBeforeItIsParsed()
        {
            var good = Save.Write(SimTests.Make(1));
            Save.Read(good + new string(' ', Save.MaxChars - good.Length), new Simulation(0, new Motion()));   // exactly the limit: fine
            var e = Assert.Throws<FormatException>(() => Save.Read(good + new string(' ', Save.MaxChars - good.Length + 1), new Simulation(0, new Motion())));
            Assert.That(e.Message, Does.Contain("save is broken").And.Contain("the limit is " + Save.MaxChars));
            Assert.Throws<FormatException>(() => Save.Read("[" + string.Join(",", Enumerable.Repeat("1", 200_000)) + "]", new Simulation(0, new Motion())));
        }

        [Test]
        public void ASaveWithAByteOrderMarkLoads()
        {
            var sim = new Simulation(0, new Motion());
            Save.Read("﻿" + Save.Write(SimTests.Make(1)), sim);
            Assert.That(sim.Tick, Is.EqualTo(0));
        }

        [Test]
        public void NoMutationOfASaveEscapesAsAnythingButAFormatException()
        {
            // Every one-character change, cut and duplicated piece of a real save is read, and the only way to fail is FormatException.
            var good = Save.Write(SimTests.Make(3));
            var junk = new[] { '"', '\\', '{', '}', '[', ']', ',', ':', '-', '9', 'e', '.', 'N', '\u0000', '﻿' };
            int refused = 0;
            void Try(string text)
            {
                try { Save.Read(text, new Simulation(0, new Motion())); }
                catch (FormatException) { refused++; }
            }
            for (int i = 0; i < good.Length; i++)
            {
                Try(good.Substring(0, i));
                Try(good.Remove(i, 1));
                foreach (var c in junk) Try(good.Remove(i, 1).Insert(i, c.ToString()));
            }
            Assert.That(refused, Is.GreaterThan(good.Length * 2));
        }

        // Single quotes stand for double quotes. Hostile numbers must fail fast, never allocate or loop by them.
        [TestCase("{'version':99,'tick':0,'rng':'0','nextId':1,'entities':[]}", "unknown")]
        [TestCase("{'tick':0}", "no version")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':1}", "entities is missing")]
        [TestCase("{'version':'one','tick':0,'rng':'0','nextId':1,'entities':[]}", "version: expected a number")]
        [TestCase("{'version':1.5,'tick':0,'rng':'0','nextId':1,'entities':[]}", "not a whole number")]
        [TestCase("{'version':1,'tick':'soon','rng':'0','nextId':1,'entities':[]}", "tick: expected a number, found a string")]
        [TestCase("{'version':1,'tick':1e999,'rng':'0','nextId':1,'entities':[]}", "not a whole number")]
        [TestCase("{'version':1,'tick':99999999999999999999,'rng':'0','nextId':1,'entities':[]}", "not a whole number")]
        [TestCase("{'version':1,'tick':NaN,'rng':'0','nextId':1,'entities':[]}", "unexpected 'N'")]
        [TestCase("{'version':1,'tick':Infinity,'rng':'0','nextId':1,'entities':[]}", "unexpected 'I'")]
        [TestCase("{'version':1,'version':1,'tick':0,'rng':'0','nextId':1,'entities':[]}", "twice in one object")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':1,'entities':[],}", "a name in quotes")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':1,'entities':[]", "ends too soon")]
        [TestCase("{'version':1,'tick':0,'rng':'\\u00zz','nextId':1,'entities':[]}", "four hex digits")]
        [TestCase("{'version':1,'tick':0,'rng':'\\q','nextId':1,'entities':[]}", "not an escape")]
        [TestCase("{'version':1,'tick':0,'rng':'abc,'nextId':1,'entities':[]}", "broken")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':2,'body':{'pos':[1e999,1],'prev':[0,0],'vel':[0,0]}}]}", "too big")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[{'id':2,'body':{'prev':[0,0],'vel':[0,0]}}]}", "body.pos is missing")]
        [TestCase("[]", "expected an object")]
        [TestCase("null", "expected an object")]
        [TestCase("", "ends too soon")]
        [TestCase("{'version':1,'tick':-5,'rng':'0','nextId':1,'entities':[]}", "negative")]
        [TestCase("{'version':1,'tick':0,'rng':'zz','nextId':1,'entities':[]}", "rng is not a hex number")]
        [TestCase("{'version':1,'tick':0,'rng':'1ffffffffffffffff','nextId':1,'entities':[]}", "rng is not a hex number")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':0,'entities':[]}", "nextId 0 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':2000000000,'entities':[]}", "nextId 2000000000 is outside")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':{}}", "entities: expected an array, found an object")]
        [TestCase("{'version':1,'tick':0,'rng':'0','nextId':5,'entities':[5]}", "entities[0]: expected an object, found a number")]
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
