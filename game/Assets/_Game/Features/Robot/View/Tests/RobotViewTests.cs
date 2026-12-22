using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Robot.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Robot.View.Tests
{
    /// <summary>The robot on the real game: drawn only while it is out, its key there only with the skill and the module, switching it off and on, and standing beside another module's key.</summary>
    public class RobotViewTests
    {
        GameRoot root;
        RobotView view;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [SetUp]
        public void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            view = Object.FindAnyObjectByType<RobotView>();
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        World World => root.Driver.Sim.World;

        void Equip()
        {
            World.Perks.Set(1, new Perks { Percent = new int[Perks.Ids().Length], Big = 1 << (int)BigPerk.Robot });
            Locker.Of(World, 1).Items.Add("robot", 1, 1);
            root.Driver.Sim.Send(new Command("fit.place:robot:1", 1, new Vec2(2, 0)));
            root.Driver.Step(1);
            Assert.IsTrue(RobotFeature.Has(World, 1), "fitted");
            var rock = Enumerable.Range(1, World.NextId - 1).First(i => World.Pickups.Has(i) && !World.Pickups.Get(i).IsWreck);
            World.Bodies.Set(1, Body.At(World.Bodies.Get(rock).Pos + new Vec2(25f, 0f)));
            view.Draw(0f);
        }

        bool Until(RobotDoes does)
        {
            for (int i = 0; i < 600; i++) { if (World.Find<MiningBot>().Get(1).Does == does) return true; root.Driver.Step(1); }
            return false;
        }

        [Test]
        public void ItIsDrawnOnlyWhileItIsOut()
        {
            view.Draw(0f);
            Assert.IsTrue(view.Key == null && view.Flying == null, "no robot: no key");
            Equip();
            Assert.IsTrue(Until(RobotDoes.FliesOut));
            root.Driver.Step(10);
            view.Draw(.1f);
            Assert.IsNotNull(view.Flying);
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Draw(.1f);
            StringAssert.AreEqualIgnoringCase("Off", view.Key.Label);
            Assert.IsTrue(Until(RobotDoes.Docked));
            view.Draw(.1f);
            Assert.IsNull(view.Flying);
        }

        [Test]
        public void ItsKeyStandsLeftOfAnotherOneAndClearOfThePageCorner()
        {
            Equip();
            float Left() => ((RectTransform)view.Key.transform).anchoredPosition.x;
            var alone = Left();
            var spot = CornerOf("cloak", 100f);
            Assert.AreEqual(1, spot);
            view.Draw(0f);
            var rt = (RectTransform)view.Key.transform;
            Assert.Less(Left() + rt.sizeDelta.x, alone + 1f);
            Assert.LessOrEqual(-rt.anchoredPosition.y + rt.sizeDelta.y, view.Root.Height - 44);
        }

        /// <summary>Another module's key appears; how many keys now stand right of the robot's.</summary>
        int CornerOf(string id, float top) { var slots = Object.FindAnyObjectByType<GD.Features.Hud.View.HudView>().Slots; slots.Corner(id, top); return slots.CornerPlace("robot"); }
    }
}
