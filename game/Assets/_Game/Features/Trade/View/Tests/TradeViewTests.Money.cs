using System.Linq;
using GD.Core.Sim;
using GD.Features.Hud.View;
using GD.Features.Trade.Sim;
using GD.UI;
using NUnit.Framework;

namespace GD.Features.Trade.View.Tests
{
    /// <summary>The user, 2027-01-01: buying a laser for 300 took 300 in Trade, while the HUD said -320 and -256. Every place that shows money shows the same, whole number, however rich the pilot is.</summary>
    public partial class TradeViewTests
    {
        [TestCase(1000)]
        [TestCase(16_777_217)]   // the first number a float cannot hold
        [TestCase(987_654_321)]
        public void EveryPlaceThatShowsMoneyShowsTheSameAfterBuyingAndSelling(int lode)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            PurseOf(root).Lode = lode;
            var antimatter = root.Driver.Sim.World.Find<Antimatter>();
            if (antimatter != null) antimatter.Set(1, new Antimatter { Amount = lode });
            hud.PoseTime = 10f; hud.Draw();
            hud.PoseTime = 20f; hud.Draw();   // what floated is gone, the count has ended
            var screen = Open(hud, "Buy");
            Same("before");

            screen.Pick(Enumerable.Range(0, 8).First(s => screen.ModuleAt(s) == "laser"));
            screen.PopupBuy.Button.onClick.Invoke();
            root.Driver.Step(2);
            Assert.AreEqual(lode - 300, PurseOf(root).Lode, "the price");
            Change(30f, "-300");

            var hold = root.Driver.Sim.World.Find<Hold>().Get(1).Items;
            hold.Add("iron", 210);
            root.Driver.Sim.Send(new Command(TradeFeature.SellOf("iron"), 1));
            root.Driver.Step(2);
            Change(40f, "+" + UiWords.Spaced(PurseOf(root).Lode - (lode - 300)));
            hud.PoseTime = null;
            hud.Close();

            void Change(float at, string floats)   // the HUD sees it, says it once, counts to it and stands on it
            {
                hud.PoseTime = at; hud.Draw();
                hud.PoseTime = at + .3f; hud.Draw();
                Assert.AreEqual(floats, hud.StatFloater(4), "what floats beside the Lode");
                hud.PoseTime = at + 5f; hud.Draw();
                Same(floats);
            }

            void Same(string when)
            {
                screen.Refresh();
                var right = UiWords.Spaced(PurseOf(root).Lode);
                Assert.AreEqual(right, hud.Money.lode, when + ": the HUD");
                CollectionAssert.Contains(Words(screen.transform), right, when + ": Trade");
                if (antimatter == null) return;
                Assert.AreEqual(UiWords.Spaced(antimatter.Get(1).Amount), hud.Money.antimatter, when + ": the HUD's Antimatter");
                CollectionAssert.Contains(Words(screen.transform), UiWords.Spaced(antimatter.Get(1).Amount), when + ": Trade's Antimatter");
            }
        }
    }
}
