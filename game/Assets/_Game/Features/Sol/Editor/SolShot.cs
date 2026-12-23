using System.Collections.Generic;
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
    /// <summary>Sol's pictures for <c>node tools/unity.js shot</c> (decisions 2026-12-14): friendly pilots round you with their green name labels and ranks (out/unity/sol-friends.png, sol-friends-phone.png), and the sky
    /// zoomed out with the planets and the Moon where they are today (sol-sky.png), and a traveller met half way to a jump arc (sol-traveller.png). The pilots it brought close fly on from where they were after.</summary>
    public static class SolShot
    {
        [SnapshotShot(19)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var sol = Object.FindAnyObjectByType<SolView>();
            if (!hud || !sol) { Debug.LogError("Snapshot: no HUD or Sol view"); return; }
            var sim = root.Driver.Sim;
            root.Driver.Step(30 * 20);   // the traffic comes in and flies
            var friends = new List<int>();
            for (int id = 2; id < sim.World.NextId && friends.Count < 3; id++)
                if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Friendly && sim.World.Bodies.Has(id)) friends.Add(id);
            var was = new List<Vec2>();
            foreach (var id in friends) was.Add(sim.World.Bodies.Get(id).Pos);
            var spots = new[] { new Vec2(-16f, 7f), new Vec2(13f, 9f), new Vec2(6f, -9f) };
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            void Hold() { for (var i = 0; i < friends.Count; i++) sim.World.Bodies.Get(friends[i]) = Body.At(spots[i]); }
            HudShot.Crisp(() =>
            {
                Hold();
                root.Driver.Step(1);
                Hold();
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sol-friends");
                Hold();
                HudShot.Take(root, cam, hud, 2532, 1170, true, "sol-friends-phone");
                var zoom = Object.FindAnyObjectByType<GameCamera>();
                zoom.SetZoom(100f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sol-sky");
                zoom.SetZoom(1f);
            });
            for (var i = 0; i < friends.Count; i++) sim.World.Bodies.Get(friends[i]) = Body.At(was[i]);
            var pilots = sim.World.Find<Pilot>();   // half way to a jump arc: the player beside a traveller who flies its route
            for (int id = 2; id < sim.World.NextId; id++)
            {
                if (!pilots.Has(id) || pilots.Get(id).Kind != CastKind.Traveller || (sim.World.Bodies.Get(id).Pos).Length < 250f) continue;
                sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(id).Pos + new Vec2(-9f, -7f));
                root.Driver.Step(30);
                HudShot.Crisp(() => HudShot.Take(root, cam, hud, 1920, 1080, false, "sol-traveller"));
                break;
            }
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
        }
    }
}
