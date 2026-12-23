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
    /// <summary>Packs and aliens in the fight's View (docs/design/04-combat-death.md → Packs).</summary>
    public partial class CombatViewTests
    {
        [Test]
        public void AnAliensGunsArePartOfItsHullAndTheLineSaysWhenItsPackCallsTheNext()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            var crews = Enumerable.Range(2, sim.World.NextId - 2).Where(id => sim.World.Npcs.Has(id) && !sim.World.Npcs.Get(id).Friendly && fighters.Has(id) && root.Bodies.Of(id)).Take(2).ToArray();
            Assert.AreEqual(2, crews.Length, "two enemies to turn into Krett");
            foreach (var id in crews) sim.World.Npcs.Get(id).Foe = "krett_scout";
            view.Draw();
            var mounts = root.Bodies.Of(crews[0]).GetComponentsInChildren<Transform>(true).Where(t => ModelParts.IsAnchor(t.name, "laser_") && t.childCount > 0).ToArray();
            Assert.AreEqual(1, mounts.Length, "one gun, as data/foes.json says");
            Assert.IsEmpty(mounts[0].GetComponentsInChildren<Renderer>(true), "with nothing to see on it");

            var scout = GameData.Load().Get(Foe.Topic()).Single(f => f.Id == "krett_scout");
            void Hold()
            {
                sim.World.Bodies.Get(1) = Body.At(new Vec2(300, 300)); sim.World.Bodies.Get(crews[0]) = Body.At(new Vec2(310, 300)); sim.World.Bodies.Get(crews[1]) = Body.At(new Vec2(300, 420));
                ref var me = ref fighters.Get(1); me.Hp = me.HpMax;
                ref var it = ref fighters.Get(crews[0]); it.Hp = it.HpMax;
                root.Driver.Step(1);
            }
            sim.World.Bodies.Get(crews[0]) = Body.At(new Vec2(12, 6)); sim.World.Bodies.Get(crews[1]) = Body.At(new Vec2(18, 6));
            fighters.Remove(crews[0]); fighters.Remove(crews[1]);   // made again as what they are now
            root.Driver.Step(1);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            view.Draw();
            Assert.AreEqual("KRETT SCOUT X2", view.Marks.LabelOf(crews[0])?.Name?.ToUpperInvariant(), "a pack has one name");
            Assert.IsNull(view.Marks.LabelOf(crews[1]), "written once");
            var (was, strong) = (fighters.Get(crews[1]).HpMax, 1000f);
            sim.World.Npcs.Get(crews[1]).Foe = "krett_warship"; fighters.Get(crews[1]).HpMax = strong;
            view.Draw();
            Assert.AreEqual("KRETT WARSHIP +1", view.Marks.LabelOf(crews[1])?.Name?.ToUpperInvariant(), "the strongest speaks for a mixed pack");
            Assert.IsNull(view.Marks.LabelOf(crews[0]));
            sim.World.Npcs.Get(crews[1]).Foe = "krett_scout"; fighters.Get(crews[1]).HpMax = was;
            view.Draw();
            Assert.AreEqual(CombatView.Passive.ToUpperInvariant(), view.Marks.LabelOf(crews[0]).Tag.ToUpperInvariant(), "Sol is Frontier: calm until you shoot");
            sim.World.Find<Place>().Get(1).Hostile = true;   // as in the Badlands, where they attack on sight
            view.Draw();
            Assert.AreEqual(CombatView.Hostile.ToUpperInvariant(), view.Marks.LabelOf(crews[0]).Tag.ToUpperInvariant());
            sim.World.Find<Place>().Get(1).Hostile = false;
            sim.Send(new Command(Sim.Combat.Focus, crews[1]));
            root.Driver.Step(1);
            view.Draw();
            Assert.IsNull(view.Marks.LabelOf(crews[0]), "the focused one carries it now");
            Assert.AreEqual((1f, -1f), (view.Marks.LabelOf(crews[1]).HpShare, view.Marks.LabelOf(crews[1]).ShieldShare), "HP, and no bar for the shield it does not have");
            sim.Send(new Command(Sim.Combat.Fire, crews[0]));
            for (int i = 0; i < scout.CallSeconds * Simulation.TickRate - 20; i++) Hold();
            view.Draw();
            Assert.IsFalse(view.Line.Shown);
            Assert.IsFalse(fighters.Get(crews[1]).Angry, "120 cells away: another pack");
            for (int i = 0; i < 60; i++) Hold();
            view.Draw();
            Assert.IsTrue(fighters.Get(crews[1]).Angry, "called");
            Assert.IsTrue(view.Line.Shown, "and the player is told");
            for (int i = 0; i < 2 * view.LockedTicks + 5; i++) Hold();
            view.Draw();
            Assert.IsFalse(view.Line.Shown);
        }
    }
}
