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
        /// <summary>Card #394: the Cells tab is two pedestals of the hall, not a list.</summary>
        [Test]
        public void CellsStandInTheLabsRackAndThePartsBesideItAndTheShopComesBack()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var sim = root.Driver.Sim;
            sim.World.Find<Purse>().Get(1).Lode = 1000;
            sim.World.Find<Cells>().Get(1).Count = 2;
            sim.World.Find<ModuleParts>().Get(1).Count = 5;
            var max = sim.World.Find<Cells>().Get(1).Max;
            var screen = Open(hud, "Cells");
            var hall = Hall();
            int Cradles(bool all) => Node(hall, "Cell rack").Cast<Transform>().Count(t => t.name.StartsWith("part:lab_cell", System.StringComparison.Ordinal) && (all || t.gameObject.activeSelf));
            int Standing() => Cradles(false);
            int Parts() => hall.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Module part ", System.StringComparison.Ordinal));
            Assert.AreEqual((2, 5), (Standing(), Parts()));
            Assert.AreEqual(max, Cradles(true), "a cradle for every cell it takes");
            for (var slot = 0; slot < 8; slot++) Assert.IsNull(ItemOn(hall, slot), "the shop is cleared away");
            Assert.IsTrue(screen.CellKey.Interactable);
            screen.CellKey.Button.onClick.Invoke();
            root.Driver.Step(1);
            screen.Refresh();
            Assert.AreEqual(3, Standing(), "the bought cell stands in the rack");
            sim.World.Find<Cells>().Get(1).Count = max;
            screen.Refresh();
            Assert.AreEqual(max, Standing());
            Assert.IsFalse(screen.CellKey.Interactable, "full");
            screen = Open(hud, "Buy");
            Assert.IsNull(Node(Hall(), "Cell rack"));
            for (var slot = 0; slot < 8; slot++) Assert.IsNotNull(ItemOn(Hall(), slot), "the shop is back");
        }
    }
}
