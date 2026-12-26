using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Enemy states and zone rules (task enemy-states, zones-in-systems; docs/design/03-universe-zones.md → Enemy states, Zone rules, Stations): Combat's one state machine (Patrol, Alert, Attack, Patrol) follows
    /// the zone Sol writes on Core's Place, and every station's safe zone stops the fight. Cross-feature (Sol lays the system out, Combat fights), so here and not in a feature's Tests~.
    /// The badlands system is a made-up entry added in memory (as SecondSystemTests does), never to data/.</summary>
    public class EnemyStatesTests
    {
        const string Id = "badtest";

        const string Entry = @"{
            ""id"": ""badtest"", ""name"": ""Badtest"", ""star"": ""red"", ""zone"": ""badlands"",
            ""bodies"": [ { ""name"": ""Ash b"", ""type"": ""rocky"", ""au"": 1.0, ""station"": ""disc"" } ],
            ""startX"": 0, ""startY"": 0, ""starX"": 0, ""starY"": 0, ""crossSeconds"": 600, ""orbitsTo"": 0.9,
            ""stations"": [ { ""name"": ""Ash Dock"", ""body"": ""Ash b"", ""model"": ""station_disc"", ""x"": -300, ""y"": 0, ""cells"": 30 } ],
            ""backdrop"": [ { ""id"": ""ash-b"", ""body"": ""Ash b"", ""model"": ""planet_rocky"", ""layer"": ""planets"", ""x"": 20, ""y"": 60, ""depth"": 150, ""size"": 8, ""tint"": ""#b0602c"", ""mute"": 0.3 } ],
            ""homes"": [ { ""id"": ""pit"", ""x"": 200, ""y"": 0, ""radius"": 40 } ],
            ""cast"": [ { ""class"": ""midt"", ""kind"": ""crew"", ""home"": ""pit"" } ],
            ""trafficFrom"": 400
        }";

        const string Field = @"{ ""id"": ""badtest"", ""system"": ""badtest"", ""size"": 1, ""rimGap"": 30, ""count"": 20, ""beltRadius"": 300, ""beltShare"": 0.8, ""ores"": [""copper""], ""weights"": [1], ""richMin"": 1.0, ""richMax"": 1.5, ""respawnSeconds"": 20, ""clearStation"": 8, ""clearShip"": 14, ""rockGap"": 9 }";

        /// <param name="zone">The made-up system's zone (Badlands, or Haven for the weapons lock).</param>
        /// <param name="sensors">The Mining crew's own sensors key (pixels), 0: none (combat.json's sensorRange).</param>
        static DataSet Badlands(string zone = "badlands", int sensors = 0)
        {
            var files = AppSimTests.RepoFiles();
            files["systems"] = Append(files["systems"], Entry.Replace("\"zone\": \"badlands\"", $"\"zone\": \"{zone}\""));
            if (sensors > 0) files["foes"] = files["foes"].Replace("\"id\": \"midt\",", $"\"id\": \"midt\", \"sensors\": {sensors},");
            files["orefield"] = Append(files["orefield"], Field);
            return DataSet.Load(files, FeatureList.Topics());
        }

        static string Append(string array, string entry)
        {
            var end = array.LastIndexOf(']');
            return array.Substring(0, end).TrimEnd() + ",\n" + entry + "\n]";
        }

        static int Crew(Simulation sim) => Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Class == "midt" && sim.World.Bodies.Has(id));

        static Fighter F(Simulation sim, int id) => sim.World.Find<Fighter>().Get(id);

        static void Put(Simulation sim, int ship, Vec2 at) => sim.World.Bodies.Get(ship) = Body.At(at);

        static float Px(float pixels) => pixels / Ships.PixelsPerCell;

        [Test]
        public void ABadlandsEnemySeesThePlayerGoesAlertThenAttacksAndForgetsHimFarAway()
        {
            var data = Badlands();
            var t = CombatTuning.Of(data);
            var sim = NewGame.Create(1, data, out var player, new SaveData { System = Id }, 0);
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Zone, place.Hostile, place.Locked), Is.EqualTo(("badlands", true, false)), "Sol writes the zone's rule on the player's place");
            sim.Step(60);
            var crew = Crew(sim);
            Put(sim, player, sim.World.Bodies.Get(crew).Pos + new Vec2(Px(t.SensorRange) + 5f, 0f));
            sim.Step(30);
            Assert.That((F(sim, crew).Alert, F(sim, crew).Angry), Is.EqualTo((0, false)), "Patrol: the player is just outside its sensors");

            Put(sim, player, sim.World.Bodies.Get(crew).Pos + new Vec2(Px(t.SensorRange) - 3f, 0f));
            sim.Step(1);
            Assert.That(F(sim, crew).Alert, Is.EqualTo(1), "Alert: it sees the player");
            Assert.That(F(sim, crew).Angry, Is.False);
            var alertTicks = (int)(t.AlertSeconds * Simulation.TickRate + 0.5f);
            sim.Step(alertTicks - 1);
            Assert.That((F(sim, crew).Alert > 0, F(sim, crew).Angry), Is.EqualTo((true, false)), "still Alert for alertSeconds");
            sim.Step(1);
            Assert.That((F(sim, crew).Angry, F(sim, crew).Target, F(sim, crew).Firing, F(sim, crew).Alert), Is.EqualTo((true, player, true, 0)), "Attack");
            Assert.That(sim.World.Npcs.Get(crew).Follow, Is.EqualTo(player), "it follows the player");
            var hp = F(sim, player).Hp + F(sim, player).Shield;
            sim.Step(150);   // it closes in from its sensors to its reach first
            Assert.That(F(sim, player).Hp + F(sim, player).Shield, Is.LessThan(hp), "and fires at him");

            var far = new Vec2(-200f, 600f);   // well beyond enemyForgets, inside the circle, away from the station
            Assert.That((far - sim.World.Bodies.Get(crew).Pos).Length, Is.GreaterThan(Px(t.EnemyForgets) + 60f));
            var forgetTicks = (int)(t.ForgetSeconds * Simulation.TickRate + 0.5f);
            for (int i = 0; i < forgetTicks - 2; i++) { Put(sim, player, far); sim.Step(1); }
            Assert.That(F(sim, crew).Angry, Is.True, "not yet: forgetSeconds in a row");
            for (int i = 0; i < 4; i++) { Put(sim, player, far); sim.Step(1); }
            Assert.That((F(sim, crew).Angry, F(sim, crew).Alert, F(sim, crew).Target), Is.EqualTo((false, 0, 0)), "Patrol again");
            Assert.That(sim.World.Npcs.Get(crew).Follow, Is.EqualTo(0));
            for (int i = 0; i < 60; i++) { Put(sim, player, far); sim.Step(1); }
            Assert.That((F(sim, crew).Angry, F(sim, crew).Alert), Is.EqualTo((false, 0)), "it stays on patrol while the player is out of sight");
        }

        [Test]
        public void TheAlertEndsWhenThePlayerLeavesTheSensorsBeforeTheAttack()
        {
            var data = Badlands();
            var t = CombatTuning.Of(data);
            var sim = NewGame.Create(1, data, out var player, new SaveData { System = Id }, 0);
            sim.Step(60);
            var crew = Crew(sim);
            Put(sim, player, sim.World.Bodies.Get(crew).Pos + new Vec2(Px(t.SensorRange) - 3f, 0f));
            sim.Step(5);
            Assert.That(F(sim, crew).Alert, Is.GreaterThan(0));
            Put(sim, player, sim.World.Bodies.Get(crew).Pos + new Vec2(Px(t.SensorRange) + 20f, 0f));
            sim.Step(1);
            Assert.That((F(sim, crew).Alert, F(sim, crew).Angry), Is.EqualTo((0, false)));
        }

        [Test]
        public void ABadlandsEnemyDoesNotSeeAShipInsideAStationsSafeZone()
        {
            var data = Badlands();
            var t = CombatTuning.Of(data);
            var sim = NewGame.Create(1, data, out var player, new SaveData { System = Id }, 0);
            sim.Step(60);
            var crew = Crew(sim);
            var dock = new Vec2(-300f, 0f);
            Put(sim, crew, dock + new Vec2(15f + Px(t.SafeMargin) + 8f, 0f));   // a crew just outside the safe zone, the player just inside it
            Put(sim, player, dock + new Vec2(15f + Px(t.SafeMargin) - 3f, 0f));
            sim.Step(1);
            Assert.That((F(sim, crew).Alert, F(sim, crew).Angry), Is.EqualTo((0, false)), "nobody attacks you there");
        }

        [Test]
        public void AFoesOwnSensorsKeyIsItsSight()
        {
            var data = Badlands(sensors: 200);   // 10 cells, a third of combat.json's sensorRange
            var t = CombatTuning.Of(data);
            Assert.That(Px(t.SensorRange), Is.GreaterThan(20f));
            var sim = NewGame.Create(1, data, out var player, new SaveData { System = Id }, 0);
            sim.Step(60);
            var crew = Crew(sim);
            for (int i = 0; i < 10; i++) { Put(sim, player, sim.World.Bodies.Get(crew).Pos + new Vec2(15f, 0f)); sim.Step(1); }
            Assert.That(F(sim, crew).Alert, Is.EqualTo(0), "15 cells: inside the default, outside its own sensors");
            Put(sim, player, sim.World.Bodies.Get(crew).Pos + new Vec2(8f, 0f));
            sim.Step(1);
            Assert.That(F(sim, crew).Alert, Is.EqualTo(1), "8 cells: it sees him");
        }

        [Test]
        public void AZoneWithoutWeaponsLocksFireEverywhere()
        {
            var data = Badlands("haven");
            var sim = NewGame.Create(1, data, out var player, new SaveData { System = Id }, 0);
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Zone, place.Hostile, place.Locked), Is.EqualTo(("haven", false, true)), "zones.json haven: weapons false");
            sim.Step(60);
            var crew = Crew(sim);
            for (int i = 0; i < 5; i++) { Put(sim, player, new Vec2(100f, 100f)); Put(sim, crew, new Vec2(110f, 100f)); sim.Step(1); }   // far from Ash Dock's safe zone
            sim.Send(new Command(Combat.Fire, crew));
            for (int i = 0; i < 60; i++) { Put(sim, player, new Vec2(100f, 100f)); Put(sim, crew, new Vec2(110f, 100f)); sim.Step(1); }
            var me = F(sim, player);
            Assert.That((me.Target, me.Firing, me.Refused, me.Shots), Is.EqualTo((crew, false, 1, 0)), "refused, no beam");
            Assert.That((F(sim, crew).Shield, F(sim, crew).Angry, F(sim, crew).Alert), Is.EqualTo((F(sim, crew).ShieldMax, false, 0)), "nobody hit, nobody hunts");
        }

        [Test]
        public void InSolAFrontierCrewIgnoresThePlayerInSight()
        {
            var data = AppSimTests.RepoData();
            var t = CombatTuning.Of(data);
            var sim = NewGame.Create(1, data, out var player);
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Zone, place.Hostile, place.Locked), Is.EqualTo(("frontier", false, false)));
            sim.Step(60);
            var crew = Crew(sim);
            for (int i = 0; i < 300; i++) { Put(sim, player, sim.World.Bodies.Get(crew).Pos + new Vec2(Px(t.SensorRange) * 0.5f, 0f)); sim.Step(1); }
            Assert.That((F(sim, crew).Alert, F(sim, crew).Angry), Is.EqualTo((0, false)), "Frontier: passive until hit");
        }

        [Test]
        public void APlayerDockedAtEarthStationCannotFire()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(60);
            var station = SolFeature.Home(data).Stations[0].At;
            var crew = Crew(sim);
            Put(sim, player, station);
            Put(sim, crew, station + new Vec2(-30f, 0f));
            sim.Send(new Command(Combat.Fire, crew));
            sim.Step(30);
            var me = F(sim, player);
            Assert.That((me.Target, me.Firing, me.Refused, me.Shots), Is.EqualTo((crew, false, 1, 0)), "focused, refused, no beam");
            Assert.That(F(sim, crew).Angry, Is.False);
            Assert.That(sim.World.Ships.Get(player).CombatUntil, Is.LessThanOrEqualTo(sim.Tick), "not in a fight");
        }

        [Test]
        public void AnAngryCrewStopsAtTheSafeZoneAndGoesBackToPatrol()
        {
            var data = AppSimTests.RepoData();
            var t = CombatTuning.Of(data);
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(60);
            var crew = Crew(sim);
            Put(sim, player, new Vec2(-20f, 0f));   // west of the start, far from Earth Station's safe zone
            sim.Send(new Command(Combat.Fire, crew));
            for (int i = 0; i < 40; i++) { Put(sim, crew, new Vec2(-30f, 0f)); sim.Step(1); }
            Assert.That((F(sim, crew).Angry, sim.World.Npcs.Get(crew).Follow), Is.EqualTo((true, player)), "hit: it attacks");

            var station = SolFeature.Home(data).Stations[0].At;
            Put(sim, player, station);
            sim.Step(1);
            Assert.That((F(sim, crew).Angry, F(sim, crew).Firing, sim.World.Npcs.Get(crew).Follow), Is.EqualTo((false, false, 0)), "it stops at the rim of the safe zone");
            Assert.That((F(sim, player).Beaming, F(sim, player).Firing), Is.EqualTo((false, false)), "the player's guns stop as he crosses into the safe zone (a press on Fire starts them again outside)");
            var hp = F(sim, player).Hp;
            var shots = F(sim, crew).Shots;
            sim.Step(300);
            Assert.That(F(sim, crew).Shots, Is.EqualTo(shots), "no beam into the safe zone");
            Assert.That(F(sim, player).Hp, Is.GreaterThanOrEqualTo(hp));
            var safe = SolFeature.Home(data).Stations[0].Cells / 2f + Px(t.SafeMargin);
            Assert.That((sim.World.Bodies.Get(crew).Pos - station).Length, Is.GreaterThan(safe - 1f), "it did not follow inside");
        }
    }
}
