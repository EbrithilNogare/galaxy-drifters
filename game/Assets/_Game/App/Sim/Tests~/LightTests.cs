using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>data/light.json: the baked shade block (ao: the Blender bake's numbers and the game's power) and the finishes of the metals.</summary>
    public class LightTests
    {
        [Test]
        public void TheRepoLightHasItsShadeAndItsFinishes()
        {
            var look = LightTuning.Of(AppSimTests.RepoData());
            Assert.That(look.Ao.Power, Is.InRange(1f, 6f), "the game's power on the baked shade");
            Assert.That(look.Ao.Min, Is.InRange(0.05f, 0.9f));
            Assert.That(look.Ao.Samples, Is.GreaterThan(0));
            Assert.That(look.Of("metal").Metal, Is.GreaterThan(0.8f), "metal shines in its own colour");
            Assert.That(look.Of("rock").Metal, Is.EqualTo(0f), "rock stays matte");
            Assert.That(look.Of("paint_1"), Is.Null, "paint is not listed: it keeps the default finish");
        }

        /// <summary>The user, 2026-12-27: only Earth has air; every other planet, moon and gas giant is bare ground without a rim.</summary>
        [Test]
        public void OnlyEarthsGroundHasAir()
        {
            var paint = LightTuning.Of(AppSimTests.RepoData()).Paint;
            foreach (var earth in new[] { "ocean", "ocean_deep", "land", "land_high", "ice" }) Assert.That(paint.Of(earth), Is.EqualTo(PaintKind.Air), earth);
            foreach (var bare in new[] { "sand_1", "sand_4", "ring_1", "moon_1", "mars_1", "mars_ice" }) Assert.That(paint.Of(bare), Is.EqualTo(PaintKind.Planet), bare);
        }

        /// <summary>The user's pick (living sky): every planet of every system has a look, and only Earth has air and clouds.</summary>
        [Test]
        public void EveryPlanetHasALookAndOnlyEarthHasAirAndClouds()
        {
            var data = AppSimTests.RepoData();
            var planets = LightTuning.Of(data).Paint.Planets;
            var models = data.Get(GD.Features.Sol.Sim.StarSystem.Topic()).SelectMany(s => s.Backdrop).Select(b => b.Model).Where(m => m != null && (m.StartsWith("planet_") || m.StartsWith("ringed_"))).Distinct().ToArray();
            Assert.That(models, Has.Length.GreaterThan(3));
            foreach (var model in models)
            {
                var look = PlanetTuning.Of(planets, model);
                Assert.That(look, Is.Not.Null, model);
                Assert.That(look.Air > 0f, Is.EqualTo(model == "planet_terran"), model + ": air");
                Assert.That(look.Clouds != null, Is.EqualTo(model == "planet_terran"), model + ": clouds");
            }
        }

        [Test]
        public void ABrokenPlanetLookIsRefused()
        {
            foreach (var (from, to) in new[] { ("\"ground\": \"gas\"", "\"ground\": \"jelly\""), ("\"craters\": 6", "\"craters\": 13"), ("\"haze\": 1,", "\"haze\": 2,"), ("\"at\": 0.35, \"colour\": \"#8a6a5c\"", "\"at\": 0.01, \"colour\": \"#8a6a5c\""), ("[\"planet_moon\"]", "[\"planet_rocky\"]") })
            {
                var files = AppSimTests.RepoFiles();
                Assert.That(files["light"], Does.Contain(from), "the test changes this part of data/light.json");
                files["light"] = files["light"].Replace(from, to);
                Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), to);
            }
        }

        [Test]
        public void EachMaterialCarriesAtMostOnePictureAndPlainOnesNone()
        {
            var paint = LightTuning.Of(AppSimTests.RepoData()).Paint;
            Assert.That(paint.PictureOf("paint_1"), Is.EqualTo(1), "the first picture of the data");
            Assert.That(paint.PictureOf("solar"), Is.EqualTo(paint.Pictures.Length), "the last one");
            Assert.That(paint.PictureOf("lamp"), Is.EqualTo(0));
            var files = AppSimTests.RepoFiles();
            files["light"] = files["light"].Replace("\"materials\": [\"solar\", ", "\"materials\": [\"paint_1\", ");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), "a material with two pictures");
            Assert.That(paint.Pictures.Single(p => p.Lines > 0).Id, Is.EqualTo("deck"), "the one picture with plates: only faces where they fit carry it (art/edges.py lay)");
            files["light"] = AppSimTests.RepoFiles()["light"].Replace("\"lines\": 4", "\"lines\": 0");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), "plates without a number");
        }

        [Test]
        public void TheGarageHasTubesAndTheLabLitSeamsAndABrokenRoomIsRefused()
        {
            var stage = LightTuning.Of(AppSimTests.RepoData()).Paint.Stage;
            Assert.That(stage.Room("garage").Tubes.Across, Has.Length.InRange(1, StageTubes.Most));
            Assert.That(stage.Room("garage").Seams, Is.Null);
            Assert.That(stage.Room("lab").Seams.Colours, Has.Length.EqualTo(3), "a colour for each third of the room");
            Assert.That(stage.Room("lab").Tubes, Is.Null);
            foreach (var (from, to) in new[] { ("\"id\": \"lab\"", "\"id\": \"bar\""), ("\"across\": [-0.291, ", "\"across\": [-0.4, -0.291, "), ("\"from\": -0.069", "\"from\": 0.9"), ("\"#6fddff\", ", "") })
            {
                var files = AppSimTests.RepoFiles();
                Assert.That(files["light"], Does.Contain(from), "the test changes this part of data/light.json");
                files["light"] = files["light"].Replace(from, to);
                Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), to);
            }
        }

        [Test]
        public void EverySystemHasItsOwnSkyAndNoSkyIsWithoutASystem()
        {
            var data = AppSimTests.RepoData();
            var systems = System.Linq.Enumerable.Select(data.Get(GD.Features.Sol.Sim.StarSystem.Topic()), x => x.Id);
            var skies = System.Linq.Enumerable.Select(data.Get(NebulaTuning.Topic()), x => x.Id);
            Assert.That(skies, Is.EquivalentTo(systems), "data/skies.json has one entry for each system of data/systems.json");
        }

        [Test]
        public void AShadePowerOutOfRangeOrAMissingAoBlockIsRefused()
        {
            var files = AppSimTests.RepoFiles();
            var text = files["light"];
            Assert.That(text, Does.Contain("\"power\": "), "the test changes this field of data/light.json");
            files["light"] = System.Text.RegularExpressions.Regex.Replace(text, "\"power\": [0-9.]+", "\"power\": 9");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()));
            files["light"] = System.Text.RegularExpressions.Regex.Replace(text, "\"ao\": \\{[^}]*\\},", "");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()));
        }
    }
}
