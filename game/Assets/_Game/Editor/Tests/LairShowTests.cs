using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using GD.Features.Hud.View;
using GD.Features.Lairs.Sim;
using GD.Features.Lairs.View;
using GD.Features.Map.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.EditorTools.Tests
{
    /// <summary>A boss's lair where the features meet (docs/design/03-universe-zones.md → Lairs): a silent boss has no label, no dot on the HUD's map and none on the Map screen until she is hit, a mine's blast is drawn by Combat, and a boss the player destroys comes apart and
    /// is named with its pay.</summary>
    public class LairShowTests
    {
        GameRoot root;

        World World => root.Driver.Sim.World;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        /// <summary>The game in the Fence, a Nano with an engine and a laser.</summary>
        void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "fence" };
            save.Stock.Add(new Stocked("laser", 1, 1)); save.Stock.Add(new Stocked("thruster", 1, 1));
            save.Setups.Add(new GD.Core.Sim.ShipSetup { Ship = "nano", Fitting = { new Placed("thruster", 1, 3), new Placed("laser", 1, 4) } });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            Snapshot.DrawAll(root);
        }

        ref Lair Of(string id)
        {
            var lairs = World.Find<Lair>();
            for (int e = 1; e < World.NextId; e++) if (lairs.Has(e) && lairs.Get(e).Id == id) return ref lairs.Get(e);
            throw new System.InvalidOperationException("no lair " + id);
        }

        /// <summary>The player there, drawn (twice: the camera follows in the first frame).</summary>
        void Put(Vec2 at, int ticks = 1)
        {
            World.Bodies.Set(1, Body.At(at));
            root.Driver.Step(ticks);
            Snapshot.DrawAll(root); Snapshot.DrawAll(root);
        }

        [Test]
        public void ASilentBossIsMarkedNowhereUntilSheIsHit()
        {
            Game();
            var boss = Of("quiet").Boss;
            Put(World.Bodies.Get(boss).Pos + new Vec2(0f, 16f));
            var fights = Object.FindAnyObjectByType<CombatView>();
            var hud = Object.FindAnyObjectByType<HudView>();
            int Dots() => hud.GetComponentsInChildren<Image>(true).Count(i => i.name == "Dot" && i.enabled && i.transform.parent.name == "Inside");
            hud.Draw();
            var dots = Dots();
            Assert.IsFalse(fights.Marks.LabelOf(boss)?.Active ?? false, "no name over her");
            hud.Open(MapView.Screen);
            var map = hud.FrameRoot.GetComponentInChildren<MapScreen>();
            map.Tick(.3f);
            var ships = map.ShipsHere;

            World.Npcs.Get(boss).Silent = false;   // as a hit does it
            Snapshot.DrawAll(root);
            map.Tick(.3f);
            Assert.AreEqual(ships + 1, map.ShipsHere, "the Map screen");
            hud.Close();
            hud.Draw();
            Assert.AreEqual(dots + 1, Dots(), "the HUD's map");
            Assert.IsTrue(fights.Marks.LabelOf(boss).Active, "her name");
        }

        [Test]
        public void AMinesBlastIsAnExplosionOfCombats()
        {
            Game();
            ref var l = ref Of("oru");
            Put(l.Mines[0] + new Vec2(6f, 0f));
            while (l.Fuse[0] != Lair.Gone) root.Driver.Step(1);
            Snapshot.DrawAll(root);
            Assert.Greater(Object.FindAnyObjectByType<CombatView>().Fx.Bits, 20);
        }

        [Test]
        public void ABossThePlayerDestroysComesApartAndIsNamedWithItsPay()
        {
            Game();
            ref var l = ref Of("oru");
            var boss = l.Boss;
            Put(World.Bodies.Get(boss).Pos + new Vec2(0f, 10f), 2);
            for (int i = 0; i < 300 && World.Alive(boss); i++)
            {
                var fighters = World.Find<Fighter>();
                if (!fighters.Get(1).Firing) root.Driver.Sim.Send(new Command("combat.fire", boss));
                World.Bodies.Set(1, Body.At(World.Bodies.Get(boss).Pos + new Vec2(0f, 10f)));   // it keeps up with him
                fighters.Get(1).Hp = fighters.Get(1).HpMax;
                fighters.Get(boss).Shield = 0f; fighters.Get(boss).Hp = 0.1f;
                root.Driver.Step(1);
                if (World.Alive(boss)) Snapshot.DrawAll(root);
            }
            Assert.IsFalse(World.Alive(boss));
            Snapshot.DrawAll(root);
            Assert.AreEqual("Oru down: +5 000 Lode, +10 Antimatter", Object.FindAnyObjectByType<LairsView>().Line.Text);
            Assert.NotNull(Object.FindAnyObjectByType<CombatView>().Felled);
            Assert.IsNull(root.Bodies.Of(boss), "the model itself is gone");
        }
    }
}
