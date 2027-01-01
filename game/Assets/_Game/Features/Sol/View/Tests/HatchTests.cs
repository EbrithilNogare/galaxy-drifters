using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Sol.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Sol.View.Tests
{
    /// <summary>The field over the opening of Earth Station's deck and the ships that use it (docs/design/03-universe-zones.md → Earth Station), on the real model and the real data.</summary>
    public class HatchTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            HatchView.Rises = false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static GameRoot Game(int ticks = 2)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(ticks);
            Snapshot.DrawAll(root);
            return root;
        }

        static SolView Sol => Object.FindAnyObjectByType<SolView>();
        static HatchField Field => Sol.Hatch.FieldOf(2);
        static HatchTuning Tuning => HatchTuning.Of(GameData.Load());

        [Test]
        public void TheTilesFillTheOpeningExactlyAndNoneLiesOutside()
        {
            const float R = 11.3f;
            var tiles = HatchTiles.Fill(R);
            var hole = HatchTiles.AreaOf(HatchTiles.Hexagon(Vector2.zero, R));
            Assert.AreEqual(91, tiles.Count, "as in the clip the user chose");
            Assert.AreEqual(hole, tiles.Sum(t => t.Area), hole * 1e-4f, "no gap and no overlap");
            foreach (var t in tiles)
            {
                Assert.Greater(t.Area, 0f);
                foreach (var c in t.Corners)
                    for (var k = 0; k < 6; k++)
                    {
                        var a = Mathf.PI / 6f + Mathf.PI / 3f * k;
                        Assert.LessOrEqual(c.x * Mathf.Cos(a) + c.y * Mathf.Sin(a), R * Mathf.Sqrt(3f) / 2f + 1e-3f, "a corner outside the opening");
                    }
            }
        }

        [Test]
        public void ItOpensFromTheMiddleAndClosesFromTheEdge()
        {
            for (var u = 0f; u <= 1f; u += .05f)
                for (var rank = .1f; rank <= 1f; rank += .1f)
                {
                    Assert.LessOrEqual(HatchRipple.At(rank, u, 0f), HatchRipple.At(rank - .1f, u, 0f) + 1e-5f, "opening: never ahead of a tile farther in");
                    Assert.LessOrEqual(HatchRipple.At(rank, 1f, u), HatchRipple.At(rank - .1f, 1f, u) + 1e-5f, "closing: never behind a tile farther in");
                }
            foreach (var rank in new[] { 0f, .5f, 1f })
            {
                Assert.AreEqual(0f, HatchRipple.At(rank, 0f, 0f), 1e-5f);
                Assert.AreEqual(1f, HatchRipple.At(rank, 1f, 0f), 1e-5f);
                Assert.AreEqual(0f, HatchRipple.At(rank, 1f, 1f), 1e-5f);
            }
            Assert.Greater(HatchRipple.At(0f, .4f, 0f), .9f); Assert.AreEqual(0f, HatchRipple.At(1f, .4f, 0f));
            Assert.AreEqual(1f, HatchRipple.At(0f, 1f, .4f)); Assert.Less(HatchRipple.At(1f, 1f, .4f), .1f);
        }

        [Test]
        public void ExactlyTheStationsWhoseModelHasTheAnchorAreInTheData()
        {
            var t = Tuning;
            var models = Resources.Load<SolModels>(SolModels.Resource);
            foreach (var m in models.models)
                Assert.AreEqual(t.Has(m.id), m.model.GetComponentsInChildren<Transform>(true).Any(n => ModelParts.IsAnchor(n.name, "hatch_")), $"{m.id}: data/hatch.json \"stations\" against its anchor \"hatch\"");
            Assert.IsTrue(t.Has("station_hoop"));
        }

        [Test]
        public void EarthStationsFieldRestsClosedInTheDecksOwnColourAsOneDraw()
        {
            Game();
            var f = Field;
            Assert.NotNull(f);
            Assert.AreEqual(91, f.Tiles.Count);
            for (var i = 0; i < f.Tiles.Count; i++) Assert.AreEqual(0f, f.Open(i), "closed at rest");
            Assert.AreEqual(1, f.Renderer.sharedMaterials.Length);
            Assert.AreEqual(1, f.Renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount);
            Assert.AreEqual("GD/Hatch", f.Renderer.sharedMaterial.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(f.Renderer.sharedMaterial.shader));
            var deck = f.Renderer.transform.parent.GetComponent<MeshRenderer>().sharedMaterials.Single(m => m.name == "runway");
            Assert.IsTrue(deck.GetColor("baseColorFactor") == f.Renderer.sharedMaterial.GetColor("baseColorFactor"));
            foreach (var m in f.Renderer.transform.parent.GetComponent<MeshRenderer>().sharedMaterials) StringAssert.StartsWith("GD/", m.shader.name, $"{m.name} (the floor of the shaft was nearly black without its finish): run ProjectSetup");
            var box = f.Renderer.bounds;
            Assert.AreEqual(f.Middle.y, box.center.y, 1e-3f, "flush with the deck");
            Assert.Less(box.size.y, 1e-2f);
            Assert.AreEqual(2f * f.Radius, Mathf.Max(box.size.x, box.size.z), .3f, "as large as the opening");
            Assert.AreEqual(105f / 120.45f * 11.3f, f.Radius, .05f);
        }

        [Test]
        public void AModelWithoutTheAnchorChangesNothing()
        {
            var models = Resources.Load<SolModels>(SolModels.Resource);
            var body = Object.Instantiate(models.Find("station_sunflower"));
            var nodes = body.GetComponentsInChildren<Transform>(true).Length;
            Assert.IsNull(HatchField.Of(body));
            Assert.AreEqual(nodes, body.GetComponentsInChildren<Transform>(true).Length);
        }

        static void Finish(GameRoot root) { root.Driver.Step(Simulation.Ticks(Tuning.Use) + 1); Snapshot.DrawAll(root); }

        /// <summary>Puts one traffic ship of the class into the opening, so many seconds after its first tile began to open.</summary>
        static int Ride(GameRoot root, string cls, bool leaving, float seconds)
        {
            var world = root.Driver.Sim.World;
            var pilots = world.Find<Pilot>();
            var t = Tuning;
            var ship = 0;
            for (int id = 2; id < world.NextId; id++)
            {
                if (!pilots.Has(id) || pilots.Get(id).Kind != CastKind.Traffic) continue;
                ref var p = ref pilots.Get(id);
                if (ship == 0 && p.Class == cls)
                {
                    ship = id;
                    p.Mode = leaving ? Pilot.Leaving : Pilot.Arriving; p.Far = false;
                    var left = Simulation.Ticks((leaving ? t.Ride : t.Use) - seconds);
                    p.Wait = Mathf.Max(0, left); p.Leg = Mathf.Max(0, -left);
                    world.Bodies.Set(id, Body.At(new Vec2(89, 6)));
                }
                else { world.Bodies.Remove(id); p.Mode = Pilot.Away; p.Wait = 9999; }
            }
            Snapshot.DrawAll(root);
            return ship;
        }

        /// <summary>No part of a ship goes through a tile that is not open: for every moment, either the ship's box is clear of the deck or every tile under it is open.</summary>
        [TestCase("maxf", true), TestCase("maxf", false), TestCase("micro", true), TestCase("micro", false)]
        public void AShipGoesThroughOnlyWhereTheFieldIsOpen(string cls, bool leaving)
        {
            var root = Game();
            var t = Tuning;
            float lowest = 99f, through = 0f;
            for (var s = 0f; s < t.Use; s += Simulation.Dt)
            {
                var id = Ride(root, cls, leaving, s);
                var box = ModelParts.BoundsOf(root.Bodies.Of(id).gameObject);
                var f = Field;
                lowest = Mathf.Min(lowest, box.max.y - f.Middle.y);
                if (box.min.y > f.Middle.y || box.max.y < f.Middle.y) continue;
                through++;
                var half = Mathf.Max(box.extents.x, box.extents.z) / f.Radius;
                for (var i = 0; i < f.Tiles.Count; i++)
                    if (f.Tiles[i].Rank < half) Assert.Greater(f.Open(i), .74f, $"{s:0.00} s: the ship is in the deck and a tile under it is still there");
                var off = box.center - f.Middle;
                Assert.Less(new Vector2(off.x, off.z).magnitude, 1.5f, "in the middle of the opening");
            }
            Assert.Less(lowest, -2f, "all of it was under the deck");
            Assert.Greater(through, 0, "it was seen on its way");
        }

        [Test]
        public void TheFieldIsClosedWhenAShipAppearsUnderItAndWhenItIsGone()
        {
            var root = Game();
            var t = Tuning;
            foreach (var (leaving, seconds) in new[] { (true, 0f), (false, t.Use - Simulation.Dt) })
            {
                var id = Ride(root, "maxf", leaving, seconds);
                Assert.Less(ModelParts.BoundsOf(root.Bodies.Of(id).gameObject).max.y, Field.Middle.y, "under the deck");
                for (var i = 0; i < Field.Tiles.Count; i++) Assert.Less(Field.Open(i), .05f);
                Assert.IsNull(Sol.Tags.LabelOf(id), "no name over a ship inside the station");
            }
            var up = Ride(root, "maxf", true, t.Ride);
            Assert.AreEqual(Vector3.zero, root.Bodies.ShiftOf(up), "at its height and place, then it flies");
        }

        [TestCase(3f, 3f), TestCase(6f, 30f)]
        public void TheWayIsStraightUpUntilTheHullIsClearAndThenOneSoftMove(float height, float away)
        {
            Vector3 hole = new Vector3(0f, -1.66f, 0f), place = new Vector3(away, height, 0f);
            Assert.AreEqual(hole + Vector3.down * 7f, HatchPath.At(hole, place, 7f, 0f));
            Assert.Less((place - HatchPath.At(hole, place, 7f, 1f)).magnitude, 1e-4f);
            var last = HatchPath.At(hole, place, 7f, 0f);
            for (var u = .01f; u <= 1f; u += .01f)
            {
                var at = HatchPath.At(hole, place, 7f, u);
                Assert.GreaterOrEqual(at.y, last.y - 1e-4f); Assert.GreaterOrEqual(at.x, last.x - 1e-4f);
                if (at.y < hole.y + 1f) Assert.Less(at.x, .05f, "in the middle while it is in the deck");
                Assert.Less((at - last).magnitude, Mathf.Max(1f, away * .035f), "never in a jump");
                last = at;
            }
        }

        [Test]
        public void ANewShipOfThePlayersRisesOnceAndEndsWhereTheSimHasIt()
        {
            var t = Tuning;
            Assert.LessOrEqual(t.Ride, 1.5f, "the user's limit");
            var root = Game();
            var world = root.Driver.Sim.World;
            HatchView.Rises = true;
            Snapshot.DrawAll(root);
            Assert.IsFalse(Sol.Hatch.Rising, "not away from the station");
            world.Bodies.Get(1) = Body.At(new Vec2(78, 1));
            Snapshot.DrawAll(root);
            Assert.IsFalse(Sol.Hatch.Rising, "flying over the station is no reason");
            world.Ships.Get(1).Class = "mids";
            Snapshot.DrawAll(root);
            Assert.IsTrue(Sol.Hatch.Rising);
            Finish(root);
            Assert.AreEqual(Vector3.zero, root.Bodies.ShiftOf(1));
            world.Ships.Get(1).Class = "nano";   // it has an engine
            Snapshot.DrawAll(root);
            Assert.IsTrue(Sol.Hatch.Rising, "each new ship");
            Assert.Less(ModelParts.BoundsOf(root.Bodies.Of(1).gameObject).max.y, Field.Middle.y, "it starts under the closed field");
            root.Driver.Sim.Send(new Command(Commands.MoveTo, 1, new Vec2(40, 1)));   // a press while it rises: the Sim flies at once
            var flight = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "FlightView");
            var last = root.Bodies.Of(1).position;
            var turned = Quaternion.identity;
            for (var i = 0; i < Simulation.Ticks(t.Ride) + 1; i++)
            {
                root.Driver.Step(1);
                root.Bodies.Draw(); flight.GetType().GetMethod("Draw").Invoke(flight, null);   // in the order of a frame
                turned = root.Bodies.Of(1).rotation;
                Sol.Draw();
                var now = root.Bodies.Of(1).position;
                Assert.Less((now - last).magnitude, 2f, "no jump");
                last = now;
                var eye = Object.FindAnyObjectByType<GameCamera>().Focus;
                var sim = SimSpace.ToWorld(world.Bodies.Get(1).Pos);
                Assert.Less((eye - sim).magnitude, .05f, "the camera stays where the Sim has the ship");
            }
            Assert.Less(world.Bodies.Get(1).Pos.X, 78f, "the press was not lost");
            Assert.AreEqual(Vector3.zero, root.Bodies.ShiftOf(1));
            Assert.Less(Quaternion.Angle(turned, root.Bodies.Of(1).rotation), .1f, "turned as the Sim says");
            Assert.AreEqual(HeightTuning.Of(GameData.Load()).Player, root.Bodies.Of(1).position.y, 1e-3f);
            root.Driver.Step(Simulation.Ticks(t.Close) + 2);
            Snapshot.DrawAll(root);
            Assert.IsFalse(Sol.Hatch.Rising, "once");
            for (var i = 0; i < Field.Tiles.Count; i++) Assert.AreEqual(0f, Field.Open(i), "closed again");
        }

        [Test]
        public void ItWaitsUnderTheDeckWhileAScreenIsOpen()
        {
            var root = Game();
            var world = root.Driver.Sim.World;
            HatchView.Rises = true;
            world.Bodies.Get(1) = Body.At(new Vec2(89, 6));
            Snapshot.DrawAll(root);
            ScreenRemote.Open("Garage", -1f, null);
            world.Ships.Get(1).Class = "mids";
            for (var i = 0; i < 5; i++) { root.Driver.Step(20); Snapshot.DrawAll(root); }
            Assert.Less(root.Bodies.Of(1).position.y, Field.Middle.y);
            ScreenRemote.Open("", -1f, null);
            Snapshot.DrawAll(root);
            root.Driver.Step(Simulation.Ticks(Tuning.Ride) + 1);
            Snapshot.DrawAll(root);
            Assert.AreEqual(Vector3.zero, root.Bodies.ShiftOf(1), "then it rose");
        }

        [Test]
        public void AGameThatStartsAtTheStationShowsTheRiseAndNeverTheShipBefore()
        {
            HatchView.Rises = true;
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Run(GD.App.Sim.NewGame.Create(1, GameData.Load(), out _, new SaveData { X = 89, Y = 6 }, 0));
            Snapshot.DrawAll(root);
            Assert.Less(root.Bodies.Of(1).position.y, -100f, "out of sight until the station is there");
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            Assert.Less(root.Bodies.Of(1).position.y, Field.Middle.y);
            root.Driver.Step(Simulation.Ticks(Tuning.Ride) + 1);
            Snapshot.DrawAll(root);
            Assert.AreEqual(Vector3.zero, root.Bodies.ShiftOf(1));
        }
    }
}
