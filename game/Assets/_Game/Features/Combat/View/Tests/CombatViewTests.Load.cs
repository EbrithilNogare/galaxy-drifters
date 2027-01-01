using System.Linq;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>What a fight key does to the picture: the shield that is filled shows, light comes back from the shield that is leeched, and only as long as it lasts.</summary>
    public partial class CombatViewTests
    {
        [Test]
        public void AFilledShieldShowsAndLeechedLightComesOnlyFromAShield()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            var loads = sim.World.Find<GunLoad>();
            Assert.AreEqual(0, view.Fx.Bubbles, "nothing was pressed");
            loads.Set(1, new GunLoad { Next = 1f, Now = 1f, Fill = 2, Each = .001f });
            view.Draw();
            Assert.AreEqual(2, view.Fx.Bubbles, "two bands of cells");
            root.Driver.Step(3);
            view.Draw();
            Assert.AreEqual(0, view.Fx.Bubbles, "it is full");
            var foe = Enumerable.Range(2, sim.World.NextId - 2).First(id => fighters.Has(id) && !sim.World.Ships.Has(id));
            var at = new Vec2(-60f, -60f);
            loads.Set(1, new GunLoad { Next = 3f, Now = 1f, Leech = 1000, Share = .5f });
            sim.Send(new Command(Sim.Combat.Focus, foe));
            sim.Send(new Command(Sim.Combat.Fire, foe));
            foreach (var shield in new[] { true, false })
            {
                for (var i = 0; i < 12 || !fighters.Get(1).Beaming && i < 60; i++)
                {
                    sim.World.Bodies.Get(1) = Body.At(at); sim.World.Bodies.Get(foe) = Body.At(at + new Vec2(12f, 0f));
                    fighters.Get(foe).Hp = fighters.Get(foe).HpMax; fighters.Get(foe).Shield = shield ? fighters.Get(foe).ShieldMax : 0f; fighters.Get(foe).ShieldDown = 1000;
                    root.Driver.Step(1);
                }
                Assert.IsTrue(fighters.Get(1).Beaming);
                view.Draw();
                Assert.AreEqual(shield ? 1 : 0, view.Fx.Bubbles, shield ? "the ship's shield drinks" : "bare hull gives nothing");
            }
            Assert.AreEqual(3f, loads.Get(1).Now, "the burst is the strong one");
            var beam = view.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Beam").transform;
            Assert.Greater(beam.localScale.x, 2f * BeamLook.Of(GD.App.View.GameData.Load()).GlowWidth, "and its beam is more than twice as wide");
        }
    }
}
