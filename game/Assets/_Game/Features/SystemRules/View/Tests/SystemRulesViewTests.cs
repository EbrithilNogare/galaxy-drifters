using GD.Core.Sim;
using GD.Core.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.SystemRules.View.Tests
{
    /// <summary>The View of the system rules on a bare world: the words once in flight, the halted shield bar in a place that drains it.</summary>
    public class SystemRulesViewTests
    {
        const string Words = "Radiation eats your shield.";
        const int Player = 1;

        TickDriver driver;
        HudSlots hud;

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SystemRulesView Start(string words, float drain)
        {
            var sim = new Simulation(1);
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(Vec2.Zero));
            sim.World.Conditions.Set(id, new Conditions { Speed = 1f, ShieldDrain = drain, Sensors = 1f, Forgets = 1f });
            driver = new GameObject("Clock").AddComponent<TickDriver>();
            driver.Run(sim);
            driver.Freeze();
            hud = new HudSlots();
            var view = SystemRulesView.Start(new ViewContext(driver, null, null, null, Player, hud: hud), words);
            view.Draw();
            return view;
        }

        void Dock(Vec2 at)
        {
            var world = driver.Sim.World;
            var station = world.Create();
            world.Bodies.Set(station, Body.At(at));
            world.Docks.Set(station, new Dock { Radius = 5f });
        }

        [Test]
        public void TheWordsShowForAFewSecondsAndOnlyOnce()
        {
            var view = Start(Words, 0.02f);
            Assert.AreEqual(Words, view.Text);
            driver.Step(SystemRulesView.Seconds * Simulation.TickRate);
            view.Draw();
            Assert.IsNull(view.Text);
            driver.Step(Simulation.TickRate);
            view.Draw();
            Assert.IsNull(view.Text, "not again");
        }

        [Test]
        public void TheWordsWaitUntilTheShipHasLeftTheStation()
        {
            var view = Start("", 0f);   // nothing to say, so the dock can be put first
            Object.DestroyImmediate(view.gameObject);
            Dock(Vec2.Zero);
            view = SystemRulesView.Start(new ViewContext(driver, null, null, null, Player, hud: hud), Words);
            view.Draw();
            Assert.IsNull(view.Text, "docked");
            driver.Sim.World.Bodies.Set(Player, Body.At(new Vec2(50f, 0f)));
            view.Draw();
            Assert.AreEqual(Words, view.Text);
        }

        [TestCase(0.02f, true)]
        [TestCase(0f, false)]
        public void TheShieldBarIsHaltedWhereTheShieldDrains(float drain, bool halted)
        {
            var view = Start("", drain);
            Assert.AreEqual(halted, hud.IsHalted(HudSlots.Shield, driver.Sim, Player));
            Assert.IsFalse(hud.IsHalted(HudSlots.Hp, driver.Sim, Player));
            Assert.IsNull(view.Text, "no words without a text");
        }

        [Test]
        public void TheSightIsShortOnlyInADarkPlaceAndItsSizeIsTheScreens()
        {
            var view = Start("", 0f);
            var sight = view.GetComponentInChildren<DarkSight>();
            sight.Draw();
            Assert.IsFalse(sight.Shown);
            driver.Sim.World.Conditions.Set(Player, new Conditions { Speed = 1f, Sensors = 1f, Forgets = 1f, View = 600f, Clear = 120f });
            sight.Draw();
            Assert.IsTrue(sight.Shown);
            Assert.AreEqual(.25f, sight.Fog.GetFloat("_Dark") - sight.Fog.GetFloat("_Clear"), 1e-4f, "it fades over a quarter of the screen's width");
            Assert.AreEqual(600f / 1920f, sight.Fog.GetFloat("_Dark"), 1e-4f);
            Assert.IsTrue(sight.Fog.shader.isSupported);
            foreach (var g in sight.GetComponentsInChildren<UnityEngine.UI.Graphic>()) Assert.IsFalse(g.raycastTarget, "presses go through it");
            driver.Sim.World.Conditions.Set(Player, new Conditions { Speed = 1f, Sensors = 1f, Forgets = 1f });
            sight.Draw();
            Assert.IsFalse(sight.Shown, "light again");
        }
    }
}
