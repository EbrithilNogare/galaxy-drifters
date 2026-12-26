using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>The Scar in pictures (out/unity/scar-*.png): the arrival from the Leaving under the pulsar at two moments of its turn, the arc to Tessar with its toll, old hulks with a wreck of each side, a front at war and the warships' front, and the map; the pulsar and both fronts on a phone too.</summary>
    public static class ScarShot
    {
        [SnapshotShot(234)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            var (root, cam, hud, view) = TessarShot.Game("scar", "leaving", 8240);
            if (!hud || !view) { Debug.LogError("Snapshot: no HudView or JumpView in the Scar"); return; }
            var system = SolFeature.Of(root.Driver.Sim);
            Vec2 Front(string name) => (system.Homes.Single(h => h.Id == "oolm-" + name).At + system.Homes.Single(h => h.Id == "tesk-" + name).At) * .5f;
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "scar-arrival");
                System.Threading.Thread.Sleep(1500);   // the beams turn on
                HudShot.Take(root, cam, hud, 1920, 1080, false, "scar-arrival-later");
                HudShot.Take(root, cam, hud, 844, 390, true, "scar-arrival-phone");
                Stay(root, system.Start, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "scar-start");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "scar-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                Stay(root, new Vec2(214f, 184f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "scar-hulks");
                foreach (var name in new[] { "north", "east" })
                {
                    var front = Front(name);
                    Stay(root, front * (1f - 90f / front.Length), 330);   // watched from afar until they fight
                    Stay(root, front * (1f - 14f / front.Length), 2);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "scar-front-" + name);
                    HudShot.Take(root, cam, hud, 844, 390, true, "scar-front-" + name + "-phone");
                }
            });
            (root, cam, hud, view) = TessarShot.Game("scar", "tessar", 8240);
            HudShot.Crisp(() =>
            {
                TessarShot.Panel(root, cam, hud, view, 1920, 1080, false, "scar-toll");
                TessarShot.Panel(root, cam, hud, view, 844, 390, true, "scar-toll-phone");
            });
        }

        /// <summary>Steps with the ship held in its place, whole.</summary>
        static void Stay(GameRoot root, Vec2 at, int ticks)
        {
            void Hold(int n)
            {
                for (var i = 0; i < n; i++)
                {
                    root.Driver.Sim.World.Bodies.Set(1, Body.At(at));
                    ref var me = ref root.Driver.Sim.World.Find<GD.Features.Combat.Sim.Fighter>().Get(1); me.Hp = me.HpMax;
                    root.Driver.Step(1);
                }
                Snapshot.DrawAll(root);
            }
            Hold(ticks);
            Hold(8);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }
    }
}
