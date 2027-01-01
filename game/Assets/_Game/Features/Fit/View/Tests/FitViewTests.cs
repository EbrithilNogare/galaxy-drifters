using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Fit.Sim;
using GD.Features.Hud.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Fit.View.Tests
{
    /// <summary>The 3D Fit screen on the real models (decisions 2026-12-14): for every ship class, each deck shows exactly the Sim's grid of that deck (no more, no less) on the deck's own floor inside the deck's model,
    /// one cell apart, the engine tiles under the engine anchors and the laser slots on the laser anchors. The guns in flight are a test of the whole game (Editor/Tests/GunsTests), as they need Combat too.
    /// Pictures are not what is checked here (a batch run without graphics cannot draw them).</summary>
    public class FitViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static HudView Game(out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        static void Board(GameRoot root, string cls)
        {
            root.Driver.Sim.World.Ships.Get(1).Class = cls;
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
        }

        [Test]
        public void EveryThrusterMarkHasItsOwnModelAndOnlyItsNozzleShows()
        {
            var thruster = GameData.Load().Get(ModuleKind.Topic()).First(k => k.Id == "thruster");
            CollectionAssert.AreEqual(new[] { "thruster", "thruster_m2", "thruster_m3", "thruster_m4" },
                Enumerable.Range(1, ModuleKind.TopModelMark).Select(m => thruster.ModelOf(1, 1, m)).ToArray());
            var anchor = new GameObject("engine_0").transform;
            var nozzles = new[] { "part:thruster", "part:thruster_m2", "part:thruster_m3", "part:thruster_m4" }
                .Select(n => { var go = new GameObject(n); go.transform.SetParent(anchor, false); return go; }).ToArray();
            ModelParts.SetNozzle(anchor, 3);
            CollectionAssert.AreEqual(new[] { false, false, true, false }, nozzles.Select(n => n.activeSelf).ToArray());
            ModelParts.SetNozzle(anchor, 0);
            Assert.IsFalse(nozzles.Any(n => n.activeSelf), "an empty slot shows no nozzle");
        }

        /// <summary>The user, 2027-01-01: after fitting a module the list stands where it stood.</summary>
        [Test]
        public void TheListStaysScrolledWhenAModuleGoesIn()
        {
            var hud = Game(out var root);
            var stock = root.Driver.Sim.World.Lockers.Get(1).Items;
            foreach (var m in GameData.Load().Get(ModuleKind.Topic())) for (var mark = 1; mark <= 4; mark++) stock.Add(m.Id, mark, 2);
            root.Driver.Step(2);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ScrollList(120f);
            Assert.AreEqual(120f, screen.ListAt, .5f);
            root.Driver.Sim.Send(new Command(FitFeature.Take, 1, new Vec2(0, 0)));
            root.Driver.Step(2);
            screen.Refresh();
            Assert.AreEqual(120f, screen.ListAt, .5f, "after a module came out");
            root.Driver.Sim.Send(new Command(FitFeature.PlaceOf("shield", 1), 1, new Vec2(0, 0)));
            root.Driver.Step(2);
            screen.Refresh();
            Assert.AreEqual(120f, screen.ListAt, .5f, "after a module went in");
            hud.Close();
        }

        [Test]
        public void EveryClassShowsTheSimsGridOnItsModelAndNothingElse()
        {
            var hud = Game(out var root);
            var data = GameData.Load();
            foreach (var cls in data.Get(Ships.Topic()))
            {
                Board(root, cls.Id);
                hud.Open(FitView.Screen);
                var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
                Assert.IsNotNull(screen.ShipCopy, cls.Id + ": the screen has its 3D picture");
                var shape = cls.Shape;
                var copy = screen.ShipCopy;
                var engines = new HashSet<int>();
                for (var deck = 0; deck < shape.Floors; deck++)
                {
                    screen.ShowLayer(deck);
                    var places = screen.Places();
                    var inner = places.Where(p => p.cell < shape.Inner).ToList();
                    CollectionAssert.AreEquivalent(Enumerable.Range(deck * shape.W * shape.H, shape.W * shape.H), inner.Select(p => p.cell), $"{cls.Id} deck {deck + 1}: the Sim's cells of the deck, no stray ones");
                    var floor = screen.FloorOf(deck);
                    var box = DeckBox(copy, deck);
                    foreach (var (cell, at) in inner)
                    {
                        var (_, x, y) = FitRules.Where(shape, cell);
                        Assert.AreEqual(floor, at.y, .06f, $"{cls.Id} cell {cell} lies on its deck's floor");
                        Assert.IsTrue(at.x > box.min.x && at.x < box.max.x && at.z > box.min.z && at.z < box.max.z, $"{cls.Id} cell {cell} is inside the deck's model");
                        var local = copy.InverseTransformPoint(at);
                        Assert.AreEqual(shape.W / 2f - x - .5f, local.x, .01f, $"{cls.Id} cell {cell}: column {x} of the kit's grid");
                        Assert.AreEqual(y + .5f - shape.H / 2f, local.z, .01f, $"{cls.Id} cell {cell}: row {y} of the kit's grid");
                    }
                    foreach (var (cell, at) in places.Where(p => p.cell >= shape.Inner))
                    {
                        Assert.Less(cell, shape.Inner + shape.Engines, $"{cls.Id} deck {deck + 1}: only engine tiles besides the grid");
                        Assert.IsTrue(engines.Add(cell), $"{cls.Id}: engine slot {cell - shape.Inner} shows on one deck only");
                        if (Anchor(copy, "engine_", cell - shape.Inner) is { } node)
                            Assert.AreEqual(copy.InverseTransformPoint(node.position).x, copy.InverseTransformPoint(at).x, .01f, $"{cls.Id}: engine tile {cell - shape.Inner} lies under its thruster");
                    }
                }
                Assert.AreEqual(shape.Engines, engines.Count, cls.Id + ": every engine slot has its tile");
                screen.ShowLayer(shape.Floors);
                var hull = screen.Places();
                CollectionAssert.AreEquivalent(Enumerable.Range(shape.Inner + shape.Engines, shape.Outer), hull.Select(p => p.cell), cls.Id + ": the hull shows the laser slots");
                foreach (var (cell, at) in hull)
                {
                    var node = Anchor(copy, "laser_", cell - shape.Inner - shape.Engines);
                    Assert.IsNotNull(node, $"{cls.Id}: laser slot {cell - shape.Inner - shape.Engines} has its anchor");
                    Assert.AreEqual(node.position.x, at.x, .01f); Assert.AreEqual(node.position.z, at.z, .01f);
                }
                hud.Close();
            }
        }

        /// <summary>The user's pick "Lights off" (card #489): the ship is dark, the grid and every engine have a frame, an empty place has a plus.</summary>
        [Test]
        public void WhatThePlayerCannotChangeIsDarkAndTheirPlacesAreFramed()
        {
            var hud = Game(out var root);
            Board(root, "nano");
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(0);
            var id = Shader.PropertyToID("_Rest");
            var tuning = new FitRules(GameData.Load()).Tuning;
            var seen = 0;
            foreach (var r in screen.ShipCopy.GetComponentsInChildren<Renderer>(true))
            {
                var thruster = false;
                for (var t = r.transform; t && t != screen.ShipCopy; t = t.parent) thruster |= t.name.StartsWith("part:thruster", System.StringComparison.Ordinal);
                foreach (var m in r.sharedMaterials)
                    if (m && m.HasProperty(id)) { Assert.AreEqual(thruster ? 1f : tuning.RestLight, m.GetVector(id).x, .001f, r.name + ": " + m.name); seen++; }
            }
            Assert.Greater(seen, 20);
            Transform Marks() => GameObject.Find("Fit marks").transform;   // another ship brings new ones
            int Count(string name) => Marks().Cast<Transform>().Count(t => t.name == name && t.gameObject.activeSelf);
            Assert.AreEqual(2, Count("Frame"), "the Nano's grid and its one engine");
            screen.ShowLayer(1);
            Assert.AreEqual(screen.Places().Count(), Count("Frame"), "a frame on every laser place");
            Board(root, "mids");
            screen.Refresh();
            screen.ShowLayer(0);
            Assert.AreEqual(screen.Places().Count(), Count("Plus"), "a new Mid Speed is empty: a plus on every place");
            foreach (var m in Marks().GetComponentsInChildren<Renderer>(true)) Assert.AreEqual(1f, m.sharedMaterial.HasProperty(id) ? m.sharedMaterial.GetVector(id).x : 1f, "the player's own things keep their light");
            hud.Close();
        }

        [Test]
        public void OnlyTheDeckShownIsLitByItsLampsAndTheHullByNone()
        {
            var hud = Game(out var root);
            Board(root, "nano");
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(0);
            var lamps = screen.LampsOf(0);
            Assert.That(lamps, Is.Not.Null, "the Nano's floor 1 has lamps");
            Assert.That(lamps.Count, Is.EqualTo(23), "a light at every light_<kind>_<n> anchor of nano_floor_0");
            Assert.That(lamps.Lit, Is.EqualTo(23), "all on while the deck shows");
            var warm = lamps.At("light_warm_0_nano_floor_0");
            var tuning = LampTuning.Of(GameData.Load());
            var range = tuning.Range(tuning.Of("warm"), screen.ShipCopy.lossyScale.y);
            Assert.That((warm.range, warm.intensity, warm.shadows), Is.EqualTo((range, tuning.Intensity(range), LightShadows.None)));
            screen.ShowLayer(1);   // the Nano has one floor: layer 1 is its hull
            Assert.That(screen.LampsOf(0).Lit, Is.EqualTo(0), "the hull shows no inside: no lamps");
        }

        static Bounds DeckBox(Transform copy, int deck)
        {
            var layer = copy.Cast<Transform>().First(t => ModelParts.DeckOf(t.name) == deck);
            var renderers = layer.GetComponentsInChildren<Renderer>(true);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static Transform Anchor(Transform model, string kind, int index) =>
            model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => ModelParts.IsAnchor(t.name, kind) && t.name.Substring(kind.Length).Split('_')[0] == index.ToString());
    }
}
