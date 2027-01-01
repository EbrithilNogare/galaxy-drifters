using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Sol.Sim;
using GD.Features.Sol.View;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>The opening in Earth Station's deck for <c>node tools/unity.js shot</c> (the user's pick of 2027-01-01; <c>GD_SHOTS=HatchShot</c> takes only these), out/unity/hatch-*.png: closed, half open, and open with a traffic ship half way up, each
    /// on a desktop, a phone and close by; closed and half open in the Low preset's look too (no glow); and the player's own new ship on its way up. <c>GD_HATCHSTRIP=1</c> takes the whole way in twelve pictures close by.</summary>
    public static class HatchShot
    {
        [SnapshotShot(242)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var sol = Object.FindAnyObjectByType<SolView>();
            var zoom = Object.FindAnyObjectByType<GameCamera>();
            if (!hud || !sol) { Debug.LogError("Snapshot: no HUD or Sol view"); return; }
            var sim = root.Driver.Sim;
            root.Driver.Step(2);   // the traffic comes in the second tick
            var t = HatchTuning.Of(GameData.Load());
            var dock = SolFeature.Of(sim).Stations[0].At;
            var pilots = sim.World.Find<Pilot>();
            var ship = 0;
            for (int id = 2; id < sim.World.NextId; id++)
            {
                if (!pilots.Has(id) || pilots.Get(id).Kind != CastKind.Traffic) continue;
                if (ship == 0 && pilots.Get(id).Class == "maxf") { ship = id; continue; }
                sim.World.Bodies.Remove(id);   // the others are away
                ref var other = ref pilots.Get(id);
                other.Mode = Pilot.Away; other.Wait = 30 * 600;
            }
            if (ship == 0) { Debug.LogError("Snapshot: no traffic ship"); return; }
            sim.World.Bodies.Get(1) = Body.At(dock + new Vec2(-27f, -9f));
            sim.World.Bodies.Set(ship, Body.At(dock));
            ref var p = ref pilots.Get(ship);
            p.Mode = Pilot.Leaving; p.Far = false; p.Leg = 0; p.Target = dock + new Vec2(60f, 200f); p.Heading = p.PrevHeading = Heading.Of(p.Target - dock);
            void At(float seconds)   // so long after its first tile opens; below 0: nobody is in it
            {
                ref var s = ref pilots.Get(ship);
                var ticks = seconds < 0f ? -Simulation.Ticks(t.Use) : Simulation.Ticks(t.Ride - seconds);
                s.Wait = Mathf.Max(0, ticks); s.Leg = Mathf.Max(0, -ticks);
                if (seconds < 0f) sim.World.Bodies.Remove(ship); else sim.World.Bodies.Set(ship, Body.At(dock));
                Snapshot.DrawAll(root);
            }
            var half = t.Open * .62f;
            var up = t.Lead + t.Climb * .42f;
            HudShot.Crisp(() =>
            {
                foreach (var (name, when) in new[] { ("closed", -1f), ("half", half), ("rising", up) })
                {
                    At(when);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "hatch-" + name);
                    HudShot.Take(root, cam, hud, 2340, 1080, true, "hatch-" + name + "-phone");
                    zoom.SetZoom(.5f);
                    HudShot.Focus = SimSpace.ToWorld(dock);
                    HudShot.Take(root, cam, hud, 1440, 1080, false, "hatch-" + name + "-close");
                    WorldLook.SetGlow(GlowLevel.Off);
                    if (when != up) HudShot.Take(root, cam, hud, 1440, 1080, false, "hatch-" + name + "-low");
                    WorldLook.SetGlow(GlowLevel.On);
                    HudShot.Focus = null;
                    zoom.SetZoom(100f);
                }
                if (System.Environment.GetEnvironmentVariable("GD_HATCHSTRIP") == "1")
                {
                    zoom.SetZoom(.5f);
                    HudShot.Focus = SimSpace.ToWorld(dock);
                    for (var i = 0; i < 12; i++) { At(t.Use * (i + .5f) / 12f); HudShot.Take(root, cam, hud, 960, 720, false, "hatch-strip-" + i.ToString("00")); }
                    HudShot.Focus = null;
                    zoom.SetZoom(100f);
                }
                At(-1f);
                Own(root, cam, hud, sim, t, dock, zoom);
            });
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
        }

        /// <summary>The player's own new ship: three moments of its rise (hatch-own-*.png), to a place a little away from the opening.</summary>
        static void Own(GameRoot root, Camera cam, HudView hud, Simulation sim, HatchTuning t, Vec2 dock, GameCamera zoom)
        {
            var was = sim.World.Ships.Get(1).Class;
            sim.World.Bodies.Get(1) = Body.At(dock + new Vec2(-14f, -5f));
            HatchView.Rises = true;
            HudShot.Focus = SimSpace.ToWorld(sim.World.Bodies.Get(1).Pos);   // the game's camera stays where the Sim has the ship
            Snapshot.DrawAll(root);
            sim.World.Ships.Get(1).Class = was == "mids" ? "mili" : "mids";
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            zoom.SetZoom(.7f);
            var ticks = 0;
            foreach (var at in new[] { .3f, .55f, .75f, 1f })
            {
                var to = Simulation.Ticks(t.Ride * at);
                root.Driver.Step(to - ticks);
                ticks = to;
                HudShot.Take(root, cam, hud, 1440, 1080, false, "hatch-own-" + Mathf.RoundToInt(at * 100f));
            }
            zoom.SetZoom(100f);
            HudShot.Focus = null;
            HatchView.Rises = false;
            sim.World.Ships.Get(1).Class = was;
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
        }
    }
}
