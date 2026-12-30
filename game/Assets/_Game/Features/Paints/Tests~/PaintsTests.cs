using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Paints.Sim;
using NUnit.Framework;

namespace GD.Features.Paints.Tests
{
    /// <summary>The paints (data/paints.json): bought at a station for lode, owned for all ships, put on the ship flown outside a fight; saved in version 8; a game without the feature carries them through.</summary>
    public class PaintsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, Data, out player);
            sim.Step(2);
            return sim;
        }

        static void Dock(Simulation sim, int player, bool docked) => sim.World.Bodies.Get(player) = Body.At(docked ? sim.World.Bodies.Get(2).Pos : new Vec2(0, 300));

        static void Do(Simulation sim, string type, int player)
        {
            sim.Send(new Command(type, player));
            sim.Step(2);
        }

        static void Rich(Simulation sim, int player, int lode)
        {
            sim.Send(new Command("debug.lode", player, new Vec2(lode, 0)));
            sim.Step(2);
        }

        static Wardrobe Wardrobe(Simulation sim, int player) => sim.World.Find<Wardrobe>().Get(player);
        static int Lode(Simulation sim, int player) => sim.World.Find<Wallet>().Get(player).Free;
        static string Wears(Simulation sim, int player) => PaintsFeature.WornBy(Data, sim.World, player, sim.World.Ships.Get(player).Class);

        [Test]
        public void TheDataHasEighteenPaintsWithExactlyOneFreeAndTheEarnedOnesNameTheirThreadOrAchievement()
        {
            var all = Paint.All(Data);
            Assert.That(all.Select(p => p.Id), Is.EqualTo(new[] { "steel", "yellow", "blue", "ice", "green", "sand", "pearl", "gold", "red", "night", "copper", "bone", "ember", "war", "admiral", "lagoon", "mint", "ivory" }));
            Assert.That(Paint.FreeId(Data), Is.EqualTo("steel"));
            Assert.That(all.Where(p => p.Price > 0).Select(p => p.Name + p.Price), Is.EqualTo(new[] { "Work Yellow10000", "Royal Blue20000", "Black Ice35000", "Fern50000", "Cocoa Cream100000", "Pearl Violet150000", "Black Gold300000" }));
            Assert.That(all.Where(p => p.From.Length > 0).Select(p => p.Id + "<" + p.From), Is.EqualTo(new[] { "red<wakeful", "night<hush", "copper<achievement:rock1k", "bone<achievement:kill1k", "ember<achievement:all-mining", "war<achievement:all-fight", "admiral<achievement:all-fleet", "lagoon<achievement:all-travel", "mint<achievement:all-missions", "ivory<achievement:all-history" }));
            Assert.That(Paint.Find(Data, "blue").Color + Paint.Find(Data, "blue").Accent, Is.EqualTo("#234a9c#dfe5ec"));
            Assert.That(Paint.Find(Data, "steel").Color + Paint.Find(Data, "steel").Accent, Is.EqualTo("#a4adb0#2c6b48"), "the old ids keep their saves' paint in the new colours");
            Assert.That(all.Count, Is.LessThanOrEqualTo(Save.MaxPaints));
        }

        static string Refused(string paints)
        {
            var files = new Dictionary<string, string> { ["paints"] = paints };
            return Assert.Throws<DataException>(() => Paint.FreeId(DataSet.Load(files, new Topic[] { Paint.Topic() }))).Message;
        }

        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":1,\"from\":\"\"}]", "no paint is free")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":0,\"from\":\"\"},{\"id\":\"b\",\"name\":\"B\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":0,\"from\":\"\"}]", "two paints are free")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"4a4f57\",\"accent\":\"#b0602c\",\"price\":0,\"from\":\"\"}]", "must be #rrggbb")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4A4F57\",\"accent\":\"#b0602c\",\"price\":0,\"from\":\"\"}]", "must be #rrggbb")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602\",\"price\":0,\"from\":\"\"}]", "must be #rrggbb")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":-1,\"from\":\"\"}]", "price")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":5,\"from\":\"hush\"}]", "bought or earned")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":0}]", "from")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":0,\"from\":\"\",\"only\":{\"station\":\"S\",\"where\":\"W\"}}]", "no station sells it")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":5,\"from\":\"\",\"only\":{\"station\":\"\",\"where\":\"W\"}}]", "needs a station")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":5,\"from\":\"\",\"only\":{\"galaxy\":\"\",\"where\":\"W\"}}]", "needs a station or a galaxy")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":5,\"from\":\"\",\"only\":{\"where\":\"W\"}}]", "needs a station or a galaxy")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":5,\"from\":\"\",\"only\":{\"station\":\"S\",\"galaxy\":\"g\",\"where\":\"W\"}}]", "one of the two")]
        [TestCase("[{\"id\":\"a\",\"name\":\"A\",\"color\":\"#4a4f57\",\"accent\":\"#b0602c\",\"price\":5,\"from\":\"\",\"only\":{\"galaxi\":\"g\",\"where\":\"W\"}}]", "galaxi")]
        public void ABadPaintFileIsRefusedWithAReason(string file, string says) => Assert.That(Refused(file), Does.Contain(says));

        [Test]
        public void ANewGameOwnsAndWearsSteelAndHasNoWardrobeYet()
        {
            var sim = Game(out var player);
            Assert.That(sim.World.Find<Wardrobe>().Has(player), Is.False);
            Assert.That(Wears(sim, player), Is.EqualTo("steel"));
            Assert.That(PaintsFeature.Owns(Data, sim.World, player, "steel"), Is.True);
            Assert.That(PaintsFeature.Owns(Data, sim.World, player, "blue"), Is.False);
        }

        [Test]
        public void BuyingNeedsAStationTheLodeAndAPaintForSaleThatIsNotOwned()
        {
            var sim = Game(out var player);
            Dock(sim, player, false);
            Do(sim, PaintsFeature.BuyOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("Only at a station."));
            Dock(sim, player, true);
            Do(sim, PaintsFeature.BuyOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("Not enough lode."), "Ocean is 20000, the start is 500");
            Rich(sim, player, 100000);
            Do(sim, PaintsFeature.BuyOf("red"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("This paint is not for sale."), "a paint a side thread gives");
            Do(sim, PaintsFeature.BuyOf("nothing"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("There is no such paint."));
            Do(sim, PaintsFeature.BuyOf("steel"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("You own this paint already."));
            var before = Lode(sim, player);
            Do(sim, PaintsFeature.BuyOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.Null);
            Assert.That(Wardrobe(sim, player).Owned, Is.EqualTo(new[] { "steel", "blue" }));
            Assert.That(before - Lode(sim, player), Is.EqualTo(20000), "paid through the wallet, settled by Trade");
            Do(sim, PaintsFeature.BuyOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("You own this paint already."));
            Assert.That(before - Lode(sim, player), Is.EqualTo(20000), "never paid twice");
            Assert.That(Wears(sim, player), Is.EqualTo("steel"), "buying does not paint");
        }

        [Test]
        public void SettingNeedsAStationAnOwnedPaintAndNoFightAndIsPerShip()
        {
            var sim = Game(out var player);
            Dock(sim, player, false);
            Do(sim, PaintsFeature.SetOf("steel"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("Only at a station."), "painting needs the dock, like buying");
            Dock(sim, player, true);
            Do(sim, PaintsFeature.SetOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("Buy this paint first."));
            Do(sim, PaintsFeature.SetOf("night"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("You earn this paint with a side mission."));
            Do(sim, PaintsFeature.SetOf("nothing"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("There is no such paint."));
            Rich(sim, player, 100000);
            Do(sim, PaintsFeature.BuyOf("blue"), player);
            Dock(sim, player, false);
            Do(sim, PaintsFeature.SetOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("Only at a station."));
            Assert.That(Wears(sim, player), Is.EqualTo("steel"), "owned, but the ship is away from the dock");
            Dock(sim, player, true);
            sim.World.Ships.Get(player).CombatUntil = (int)sim.Tick + 100;
            Do(sim, PaintsFeature.SetOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.EqualTo("Not during combat."));
            Assert.That(Wears(sim, player), Is.EqualTo("steel"));
            sim.World.Ships.Get(player).CombatUntil = 0;
            Do(sim, PaintsFeature.SetOf("blue"), player);
            Assert.That(Wardrobe(sim, player).Message, Is.Null);
            Assert.That(Wears(sim, player), Is.EqualTo("blue"));
            Assert.That(PaintsFeature.WornBy(Data, sim.World, player, "micro"), Is.EqualTo("steel"), "a paint is put on the ship flown, another class keeps its own");
            Do(sim, PaintsFeature.SetOf("steel"), player);
            Assert.That(Wears(sim, player), Is.EqualTo("steel"));
            Assert.That(Wardrobe(sim, player).Worn, Is.Empty, "steel is the absence of an entry");
        }

        [Test]
        public void ThePaintsAndEachShipsPaintAreSavedAndComeBack()
        {
            var sim = Game(out var player);
            Dock(sim, player, true);
            Rich(sim, player, 500000);
            Do(sim, PaintsFeature.BuyOf("blue"), player);
            var moss = GameSave.Capture(sim, player, null, 0);   // Moss is sold only in Ember Reach: it comes with the save
            moss.Paints.Add("green");
            sim = NewGame.Create(1, Data, out player, moss, 0);
            sim.Step(2);
            Dock(sim, player, true);
            Do(sim, PaintsFeature.SetOf("green"), player);
            var save = GameSave.Capture(sim, player, null, 0);
            Assert.That(save.Paints, Is.EqualTo(new[] { "steel", "blue", "green" }));
            Assert.That(save.Ships.Single(s => s.Id == "nano").Paint, Is.EqualTo("green"));
            var rules = GameSave.Rules(Data);
            var text = Save.Write(save, rules);
            Assert.That(Json.Parse(text).Need("paints").AsString(), Is.EqualTo("steel blue green"));
            var again = NewGame.Create(1, Data, out var p2, Save.Read(text, rules), 0);
            again.Step(2);
            Assert.That(Wardrobe(again, p2).Owned, Is.EqualTo(new[] { "steel", "blue", "green" }));
            Assert.That(Wears(again, p2), Is.EqualTo("green"));
            Assert.That(Save.Write(GameSave.Capture(again, p2, Save.Read(text, rules), 0), rules).Contains("\"paint\":\"green\""), Is.True);
        }

        [Test]
        public void AParkedShipKeepsItsPaintWhileAnotherIsFlown()
        {
            var save = new SaveData { Flying = "micro", Paints = new List<string> { "steel", "blue", "green" } };
            save.Ships.Clear();
            save.Ships.Add(new OwnedShip { Id = "nano", Paint = "green", Hp = 100 });
            save.Ships.Add(new OwnedShip { Id = "micro", Paint = "blue", Hp = 160 });
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(2);
            Assert.That(Wears(sim, player), Is.EqualTo("blue"));
            Assert.That(PaintsFeature.WornBy(Data, sim.World, player, "nano"), Is.EqualTo("green"));
            var back = GameSave.Capture(sim, player, save, 0);
            Assert.That(back.Ships.Select(s => s.Id + "/" + s.Paint), Is.EqualTo(new[] { "nano/green", "micro/blue" }));
        }

        [Test]
        public void AnAchievementGivesItsPaintOnceAndCountsIt()
        {
            var save = new SaveData();
            save.Achievements.Counts.Add(new SavedCount("rocks", 10_000));   // the goal of rock1k: earned in the first tick
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            var says = 0;
            for (int i = 0; i < 6; i++) { sim.Step(1); foreach (var e in sim.Events.Items) if (e.Type == PaintsFeature.Earned) says++; }
            Assert.That(says, Is.EqualTo(1));
            Assert.That(Wardrobe(sim, player).Owned, Is.EqualTo(new[] { "steel", "copper" }));
        }

        [Test]
        public void ASaveWithTheAchievementGetsThePaintItDidNotHaveYet()
        {
            var save = new SaveData();
            save.Achievements.Got.Add("rock1k");
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(2);
            Assert.That(Wardrobe(sim, player).Owned, Is.EqualTo(new[] { "steel", "copper" }));
        }

        [Test]
        public void ALoadedSaveIsMadeToFitTheDataAnUnknownPaintIsOnlyCarriedOnAndAShipInAPaintNotOwnedWearsSteel()
        {
            var save = new SaveData { Paints = new List<string> { "blue", "gone-since", "blue-2" } };   // no steel listed, two ids the data has not
            save.Ships[0].Paint = "sand";   // worn but not owned
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(2);
            Assert.That(Wardrobe(sim, player).Owned, Is.EqualTo(new[] { "steel", "blue" }), "the free one is always owned, first; the game does not see unknown ids");
            Assert.That(Wears(sim, player), Is.EqualTo("steel"));
            var out1 = GameSave.Capture(sim, player, save, 0);
            Assert.That(out1.Paints, Is.EqualTo(new[] { "steel", "blue", "gone-since", "blue-2" }), "a newer version finds its paints again");
            Assert.That(out1.Ships[0].Paint, Is.EqualTo("steel"));
            Assert.DoesNotThrow(() => Save.Write(out1, GameSave.Rules(Data)));
        }

        [Test]
        public void ASaveWithTooManyPaintsIsRefusedByTheReaderNotTheFeature()
        {
            var save = new SaveData();
            for (var i = 0; i <= Save.MaxPaints; i++) save.Paints.Add("p" + i);
            Assert.Throws<System.FormatException>(() => Save.Write(save, GameSave.Rules(Data)));
        }

        [Test]
        public void AGameWithoutTheFeatureStillRunsAndCarriesTheSavesPaintsThrough()
        {
            var systems = FeatureList.Systems(Data).Where(s => !(s is PaintsSystem)).ToArray();
            Assert.That(systems.Length, Is.EqualTo(FeatureList.Systems(Data).Length - 1));
            var save = new SaveData { Paints = new List<string> { "steel", "sand" } };
            save.Ships[0].Paint = "sand";
            var sim = new Simulation(1, systems);
            var player = NewGame.Start(sim, Data, save, 0);
            sim.Step(3);
            sim.Send(new Command(PaintsFeature.BuyOf("blue"), player));
            sim.Step(2);
            var back = GameSave.Capture(sim, player, save, 0);
            Assert.That(back.Paints, Is.EqualTo(new[] { "steel", "sand" }), "nothing owns the paints: the save's copy is carried through");
            Assert.That(back.Ships[0].Paint, Is.EqualTo("sand"));
        }

        [Test]
        public void ANewGamesHashIsTheSameWithOrWithoutTheFeatureUntilAPaintIsTouched()
        {
            var with = Game(out _);
            var without = new Simulation(1, FeatureList.Systems(Data).Where(s => !(s is PaintsSystem)).ToArray());
            NewGame.Start(without, Data, null, 0);
            without.Step(2);
            Assert.That(with.Hash(), Is.EqualTo(without.Hash()), "a game that never touches paints keeps the hashes of replays recorded without them");
        }
    }
}
