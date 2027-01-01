using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>Combat's View on the real models: the model list is current (every gun model too), the Nano shows the laser it starts with, a focus shows the ring and the label, a burning beam draws its ribbon
    /// and, on a shield, the ring of cells and sparks, on the hull sparks and chips, and a clicked ship is found (Earth's own ships are not).</summary>
    public partial class CombatViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static GameRoot Game(out CombatView view)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            view = Object.FindAnyObjectByType<CombatView>();
            view.Draw();
            return root;
        }

        /// <summary>How many ships show the alert mark on their labels.</summary>
        static int Alerted(CombatView view, Simulation sim)
        {
            var n = 0;
            for (int id = 1; id < sim.World.NextId; id++) if (view.Marks.LabelOf(id)?.AlertShown == true) n++;
            return n;
        }

        [Test]
        public void TheModelListHasEveryModelTheCodeNames()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(CombatSetup.Asset);
            Assert.NotNull(set, $"{CombatSetup.Asset} is missing: run ProjectSetup");
            CollectionAssert.AreEqual(CombatSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run ProjectSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
            Assert.NotNull(set.parts);
        }

        [Test]
        public void ALootedWreckWritesOneLineForEachThingItHeld()
        {
            var root = Game(out _);
            var sim = root.Driver.Sim;
            var foe = Enumerable.Range(2, sim.World.NextId - 2).First(id => sim.World.Find<Fighter>().Has(id) && !sim.World.Ships.Has(id));
            var at = new Vec2(-12f, -9f);
            sim.World.Bodies.Get(1) = Body.At(at);
            sim.World.Bodies.Get(foe) = Body.At(at + new Vec2(8f, 3f));
            var fighters = sim.World.Find<Fighter>();
            fighters.Get(foe).Hp = 1; fighters.Get(foe).Shield = 0;
            sim.Send(new Command(Sim.Combat.Focus, foe));
            sim.Send(new Command(Sim.Combat.Fire, foe));
            var wrecks = sim.World.Find<Wreck>();
            for (var i = 0; i < 200 && !wrecks.Has(foe); i++) root.Driver.Step(1);
            var wreck = Enumerable.Range(2, sim.World.NextId - 2).Last(id => wrecks.Has(id));
            wrecks.Get(wreck).Loot = new[] { "boards", "lens" };
            wrecks.Get(wreck).Pieces = new[] { 8, 5 };
            wrecks.Get(wreck).Lode = 450;
            sim.Send(new Command(Pickups.Take, wreck));
            root.Driver.Step(1);
            for (var i = 0; i < 300 && sim.World.Find<Errand>().Get(1).Count > 0; i++) root.Driver.Step(1);
            root.Driver.Step(40);
            var notes = Object.FindAnyObjectByType<PickupNotes>();
            notes.Use(1920, 1080, false);
            notes.Draw();
            Assert.AreEqual(3, notes.Shown);
            Assert.That(notes.TextAt(0), Is.EqualTo("+450 Lode").IgnoreCase);
            Assert.That(notes.TextAt(1), Is.EqualTo("+8 Circuit Boards").IgnoreCase);
            Assert.That(notes.TextAt(2), Is.EqualTo("+5 Pulse Lens").IgnoreCase);
        }

        [Test]
        public void AnAlertEnemyGetsItsMarkAndAFireRefusedOverTheStationShowsTheLockedLineForAWhile()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            sim.World.Bodies.Get(3) = Body.At(new Vec2(-10, 0));
            root.Driver.Step(1);
            fighters.Get(3).Alert = 5;   // staged: Sol is Frontier, where nobody goes Alert
            view.Draw();
            Assert.IsTrue(view.Marks.LabelOf(3).AlertShown, "the alert mark on the crew ship's label");
            Assert.AreEqual(1, Alerted(view, sim), "and on no other");
            fighters.Get(3).Alert = 0;
            view.Draw();
            Assert.AreEqual(0, Alerted(view, sim), "calm again: the mark is gone");
            Assert.IsFalse(view.Line.Shown);

            var dock = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Docks.Has(id) && sim.World.Bodies.Has(id));
            var station = sim.World.Bodies.Get(dock).Pos;
            void Hold() { sim.World.Bodies.Get(1) = Body.At(station); sim.World.Bodies.Get(3) = Body.At(station + new Vec2(-14, 6)); }
            Hold();
            sim.Send(new Command(Sim.Combat.Fire, 3));
            root.Driver.Step(1);
            view.Draw();
            Assert.AreEqual(1, fighters.Get(1).Refused, "the Sim refused it in the safe zone");
            Assert.AreEqual(LockedLine.Text, view.Line.Words, "and the line says why");
            var seconds = BeamLook.Of(GameData.Load()).LockedSeconds;
            for (int i = 0; i < seconds * Simulation.TickRate + 5; i++) { Hold(); root.Driver.Step(1); }
            view.Draw();
            var crew = GameData.Load().Get(Foe.Topic()).First(f => f.Id == sim.World.Npcs.Get(3).FoeId);
            Assert.AreEqual(crew.Tells, view.Line.Words, "gone after lockedSeconds; then what to know of the ship that was clicked");
            for (int i = 0; i < 7 * Simulation.TickRate; i++) { Hold(); root.Driver.Step(1); view.Draw(); }
            Assert.IsFalse(view.Line.Shown, "and that is gone too");
        }

        [Test]
        public void TheNanoStartsWithItsFittedLaserOnItsLaserMount()
        {
            var root = Game(out var view);
            Assert.Greater(view.Guns, 0);
            var nano = root.Bodies.Of(1);
            var mounts = nano.GetComponentsInChildren<Transform>(true).Where(t => ModelParts.IsAnchor(t.name, "laser_")).ToArray();
            Assert.AreEqual(1, mounts.Length, "the Nano has one laser slot");
            Assert.AreEqual(1, mounts[0].childCount, "with a gun on it");
        }

        [Test]
        public void FocusShowsTheBracketsAndTheLabelAndABeamDrawsItsRibbonAndOnTheShieldItsPatchAndSparks()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            sim.Send(new Command(Sim.Combat.Focus, 3));
            root.Driver.Step(1);
            view.Draw();
            Assert.IsTrue(view.Marks.MarkerShown, "the corner brackets");
            Assert.IsTrue(view.Marks.LabelOf(3).BarsShown, "name, shield and HP");
            sim.Send(new Command(Sim.Combat.Fire, 3));
            root.Driver.Step(2);
            view.Draw();
            Assert.Greater(view.Fx.BeamsLit, 0, "the beam");
            Assert.Greater(view.Fx.Patches, 0, "the shield still had points: a patch where the beam stopped");
            root.Driver.Step(3);
            view.Draw();
            Assert.Greater(view.Fx.Bits, 0, "sparks and a flare at the point");
            var fighters = sim.World.Find<Fighter>();
            fighters.Get(3).Shield = 0;
            fighters.Get(3).ShieldDown = 1000;
            root.Driver.Step(4);
            view.Draw();
            Assert.IsFalse(fighters.Get(3).HitShield, "the shield is gone: the hull burns");
            Assert.Greater(view.Fx.BeamsLit, 0, "the beam still burns");
        }

        [Test]
        public void TheEmptyPartOfAMarkersBarShowsOverSpace()
        {
            // the track over the dark of space, blended as the GUI does: it must stand out, or a bar half gone looks whole
            Color space = GD.UI.Palette.Space, track = ShipLabel.Track;
            var over = space * (1f - track.a) + track * track.a;
            Assert.Greater(over.grayscale - space.grayscale, .08f, "the empty part of the bar is visibly lighter than space");
        }

        [Test]
        public void ARestBetweenBurstsDrawsNoBeam()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            sim.Send(new Command(Sim.Combat.Focus, 3));
            sim.Send(new Command(Sim.Combat.Fire, 3));
            root.Driver.Step(32);   // a burst is 30 ticks, then 6 of rest
            sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            view.Draw();
            Assert.IsFalse(sim.World.Find<Fighter>().Get(1).Beaming, "resting");
            Assert.AreEqual(0, view.Fx.BeamsLit);
        }

        [Test]
        public void EarthTrafficIsNotClickableAndTheCrewIs()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(5) = Body.At(new Vec2(-30, 20));
            root.Driver.Step(1);
            root.Bodies.Draw();   // a click is tested against the ship as it is drawn
            view.Draw();
            Assert.AreEqual(0, view.Hit(new Vec2(-30f, 20f)), "own race: the click is not a fight");
            Assert.AreEqual(5, view.Pick(new Vec2(-30f, 20f)), "but every other ship can be clicked: it is marked");
            Assert.AreEqual(0, view.Pick(sim.World.Bodies.Get(1).Pos), "your own ship is never picked: a tap on or under it flies there");
            Assert.IsTrue(view.Claim(Vector2.zero, new Vec2(-30f, 20f), 1), "the click is the marker's, not a move");
            view.Draw();
            Assert.IsTrue(view.Marks.MarkerShown, "the marker shows");
            Assert.IsNull(view.Marks.LabelOf(5), "Earth traffic cannot be fought: no label of ours, its rank and name are on its own tag (Sol), not twice");
            var fighters = sim.World.Find<Fighter>();
            Assert.AreEqual(view.Mark(sim, 1, fighters), view.Mark(sim, 5, fighters), "Earth traffic is friendly: an ally (green) like your own ship");
            Assert.AreNotEqual(view.Mark(sim, 5, fighters), view.Mark(sim, 3, fighters), "a calm crew is neutral (grey)");
            fighters.Get(3).Angry = true;
            var hostile = view.Mark(sim, 3, fighters);
            fighters.Get(3).Target = 1;
            Assert.AreNotEqual(hostile, view.Mark(sim, 3, fighters), "an angry ship is hostile (orange); one fighting you is red");
            Assert.IsFalse(view.Claim(Vector2.zero, new Vec2(-200f, 200f), 1), "empty space: a move");
            Assert.AreEqual(0, view.Picked);
        }

        [Test]
        public void AClickOnAShipFindsItAndAClickInEmptySpaceDoesNot()
        {
            var root = Game(out var view);
            root.Driver.Sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            root.Driver.Step(1);
            root.Bodies.Draw();   // no LateUpdate in edit mode: the model moves to the staged body, and a click is tested against the model's own hull boxes
            view.Draw();
            Assert.AreEqual(3, view.Hit(new Vec2(10.5f, 0.5f)));
            var at = root.Driver.Sim.World.Bodies.Get(3).Pos;
            Assert.AreEqual(0, view.Hit(new Vec2(at.X + 5f, at.Y)), "inside the ship's circle (radius about 6) but beside its hull boxes: not a hit");
            Assert.AreEqual(0, view.Hit(new Vec2(-40, 30)));
        }

        [Test]
        public void ABeamStartsAtTheEndOfItsGunsBarrelNotAtTheMountOrTheShipsMiddle()
        {
            var root = Game(out _);
            var mount = root.Bodies.Of(1).GetComponentsInChildren<Transform>(true).First(t => ModelParts.IsAnchor(t.name, "laser_"));
            var gun = mount.GetChild(0);
            var end = Muzzle.Of(gun);
            Assert.That(end.z, Is.EqualTo(-1.2f).Within(0.05f), "the pulse gun's barrels end 1.2 cells ahead of its mount (the nose is -Z)");
            Assert.That(end.y, Is.InRange(0.05f, 0.3f), "at the height of the barrels");
            Assert.That(Mathf.Abs(end.x), Is.LessThan(0.05f), "between the two barrels");
        }

        [Test]
        public void OnlyTheBeamAskedForOnTopIgnoresTheHullsDepth()
        {
            var parent = new GameObject("beams").transform;
            try
            {
                var beams = new Beams(parent, Resources.Load<Shader>("BeamLine"), BeamLook.Of(GameData.Load()));
                beams.Begin();
                beams.Draw(Vector3.zero, Vector3.forward * 5f, Color.cyan, 0f, 1f, 0, onTop: true);
                beams.Draw(Vector3.right, Vector3.right + Vector3.forward * 5f, Color.red, 0f, 1f, 1);
                beams.End();
                var tests = parent.GetComponentsInChildren<MeshRenderer>().Select(r => r.sharedMaterial.GetFloat("_ZTest")).ToArray();
                CollectionAssert.AreEqual(new[] { (float)UnityEngine.Rendering.CompareFunction.Always, (float)UnityEngine.Rendering.CompareFunction.LessEqual }, tests, "yours over the ships, theirs depth tested");
                beams.Clear();
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        [Test]
        public void ABeamOnTheHullLandsOnTheModelNotOnACircleRoundIt()
        {
            var root = Game(out _);
            var model = root.Bodies.Of(3);
            var hull = HullHit.Of(model.gameObject);
            Assert.Greater(hull.Boxes, 0, "the crew ship's meshes");
            var box = ModelParts.BoundsOf(model.gameObject);
            var from = model.position + Vector3.right * 40f;
            Assert.IsTrue(hull.Cast(from, model.position, out var hit));
            Assert.That(hit.x, Is.LessThanOrEqualTo(box.max.x + 0.01f).And.GreaterThan(model.position.x), "on the side that faces the gun, inside the model's box");
            Assert.IsFalse(hull.Cast(from, from + Vector3.forward * 5f, out _), "a line beside the ship misses it");
        }
    }
}
