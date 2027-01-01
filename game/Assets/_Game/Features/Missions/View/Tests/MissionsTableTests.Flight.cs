using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace GD.Features.Missions.View.Tests
{
    public partial class MissionsTableTests
    {
        /// <summary>A screen that is remade loses its lists' place and the finger on them: nothing may ask for that while the ship flies, the table neither (its steps have fixed places round the circle).</summary>
        [Test]
        public void AFlyingShipRemakesNothingOnNoTab()
        {
            Orders(1);
            root.Driver.Sim.World.Bodies.Get(1).Pos = new Vec2(900f, 900f);   // away from every dock
            var desktop = Open();
            foreach (var tab in new[] { MissionsScreen.TabActive, MissionsScreen.TabContracts, MissionsScreen.TabDone })
            {
                desktop.Show(tab);
                Assert.IsFalse(Remade(desktop), "desktop, tab " + tab);
            }
            hud.Close();
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, 2340, 1080, true);
            hud.Open(MissionsView.Screen);
            var phone = hud.FrameRoot.GetComponentInChildren<MissionsScreen>();
            foreach (var tab in new[] { MissionsScreen.TabActive, MissionsScreen.TabContracts, MissionsScreen.TabDone })
            {
                phone.Show(tab);
                var you = tab == MissionsScreen.TabActive ? phone.ThingRect(phone.Table.Player).center : default;
                Assert.IsFalse(Remade(phone), "phone, tab " + tab);
                if (tab == MissionsScreen.TabActive) Assert.AreEqual(you, phone.ThingRect(phone.Table.Player).center, "you keep your place on the circle");
            }

            bool Remade(MissionsScreen screen)
            {
                screen.Refresh();
                var before = screen.GetComponentsInChildren<UiText>(true)[0];
                root.Driver.Sim.World.Bodies.Get(1).Pos += new Vec2(130f, 0f);
                screen.Refresh();
                return !before;
            }
        }
    }
}
