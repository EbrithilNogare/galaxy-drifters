using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.Features.Trade.Editor;
using GD.Features.Trade.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Trade.View.Tests
{
    public partial class TradeViewTests
    {
        [Test]
        public void TheBuyPageSellsFuelCellsBesideItsTabs()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var sim = root.Driver.Sim;
            sim.World.Find<Purse>().Get(1).Lode = 1000;
            sim.World.Find<Cells>().Get(1).Count = 2;
            var max = sim.World.Find<Cells>().Get(1).Max;
            var screen = Open(hud, "Buy");
            Assert.IsTrue(Words(screen.transform).Any(x => x.ToUpperInvariant() == "FUEL CELLS 2/" + max));
            Assert.IsTrue(screen.CellKey.Interactable);
            screen.CellKey.Button.onClick.Invoke();
            root.Driver.Step(1);
            screen.Refresh();
            Assert.AreEqual(3, sim.World.Find<Cells>().Get(1).Count);
            sim.World.Find<Cells>().Get(1).Count = max;
            screen.Refresh();
            Assert.IsFalse(screen.CellKey.Interactable, "full");
            screen = Open(hud, "Sell");
            Assert.IsNull(screen.CellKey);
        }
    }
}
