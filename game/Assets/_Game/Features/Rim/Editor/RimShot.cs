using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Rim.Sim;
using GD.Features.Rim.View;
using UnityEngine;

namespace GD.Features.Rim.Editor
{
    /// <summary>The Rim's pictures for <c>node tools/unity.js shot</c> (out/unity/rim-*.png): the warning near the rim, the drifting field seen from inside, the storm outside (a rock falling, then bursting on the shield, then on the
    /// hull) and the system map with the ship outside the circle, on a desktop and on a phone.</summary>
    public static class RimShot
    {
        /// <summary>How far south of the star's east axis the pictures are taken: a spot where no bright ore rock sits behind the pill at the top (the pill is glass, and a bright rock shows through it).</summary>
        const float South = 35f;

        [SnapshotShot(40)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var rim = Object.FindAnyObjectByType<RimView>();
            if (!hud || !rim) { Debug.LogError("Snapshot: no HudView or RimView in the game"); return; }
            var sim = root.Driver.Sim;
            var place = sim.World.Find<Place>().Get(1);
            rim.PoseTime = 7.405f;   // the storm pill pulses with sin(7 t): this is the top of the pulse, so the pill is as solid as it gets
            HudShot.Crisp(() =>
            {
                Sweep(root);
                Put(root, place, 0.93f, South);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "rim-near");
                Put(root, place, 0.985f, South);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "rim-field");
                Put(root, place, 1.12f, South);
                for (int i = 0; i < 120 && !Falling(sim, 8); i++) root.Driver.Step(1);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "rim-fall");
                Land(root, sim);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "rim-hit-shield");
                for (int i = 0; i < 60 * 30 && ShieldOf(hud, sim) > 0.5f; i++) root.Driver.Step(1);
                Land(root, sim);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "rim-hit-hull");
                HudShot.Take(root, cam, hud, 2340, 1080, true, "rim-storm-phone");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "rim-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "rim-map-phone", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                sim.Send(new Command("debug.heal", 1));
                HudShot.Go(root, hud, false);
            });
            rim.PoseTime = null;
        }

        /// <summary>The earlier pictures ran many ticks in edit mode, where BodyViews cannot Destroy the objects of ships that are gone: they stay where they were (a pile of old traffic at the rim). Takes them out.</summary>
        static void Sweep(GameRoot root)
        {
            var live = new System.Collections.Generic.HashSet<Transform>();
            foreach (var id in root.Bodies.Entities) live.Add(root.Bodies.Of(id));
            for (int i = root.Bodies.transform.childCount - 1; i >= 0; i--)
            {
                var child = root.Bodies.transform.GetChild(i);
                if (!live.Contains(child)) Object.DestroyImmediate(child.gameObject);
            }
        }

        /// <summary>The ship <paramref name="share"/> of the radius from the star, east of it (the camera follows it), standing still.</summary>
        static void Put(GameRoot root, Place place, float share, float south = 0f)
        {
            var sim = root.Driver.Sim;
            sim.World.Bodies.Set(1, Body.At(place.Middle + new Vec2(place.Radius * share, -south)));
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
        }

        static bool Falling(Simulation sim, int leftAtMost)
        {
            var storms = sim.World.Find<Storm>();
            if (storms == null || !storms.Has(1)) return false;
            foreach (var r in storms.Get(1).Rocks) if (r.Left > 0 && r.Left <= leftAtMost) return true;
            return false;
        }

        /// <summary>Steps until the next rock has landed, then three ticks more (the burst is young).</summary>
        static void Land(GameRoot root, Simulation sim)
        {
            var storms = sim.World.Find<Storm>();
            var landed = storms.Get(1).Landed;
            for (int i = 0; i < 120 && storms.Get(1).Landed == landed; i++) root.Driver.Step(1);
            root.Driver.Step(3);
        }

        static float ShieldOf(HudView hud, Simulation sim) => hud.Slots.ReadStat(HudSlots.Shield, sim, 1)?.value ?? 0f;
    }
}
