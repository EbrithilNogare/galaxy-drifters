using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>The four marker colours (decisions 2026-12-13; the user's round 3 pick "Corner brackets" with HP and the shield on top) for <c>node tools/unity.js shot</c>, over the game with its HUD: the ally marker
    /// (green, drawn round your own ship: no company ship flies yet, out/unity/mark-ally.png), Earth traffic clicked (grey brackets, no bars: it cannot be fought, mark-neutral.png), an angry crew ship focused
    /// (orange, its name and bars above, mark-hostile.png) and the same ship under your fire (red, mark-attack.png, and on a phone mark-attack-phone.png). Clicks go through CombatView.Claim, as the pointer's do; everything is calm again after.</summary>
    public static class MarkShot
    {
        [SnapshotShot(18)]
        public static void Marks(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            var view = Object.FindAnyObjectByType<CombatView>();
            var hud = Object.FindAnyObjectByType<HudView>();
            int crew = 0, traffic = 0;
            for (int id = 2; id < sim.World.NextId; id++)
            {
                if (!sim.World.Npcs.Has(id) || !sim.World.Bodies.Has(id)) continue;
                if (fighters.Has(id) && crew == 0) crew = id;
                else if (!fighters.Has(id) && traffic == 0) traffic = id;
            }
            if (crew == 0 || traffic == 0 || !view || !hud) { Debug.LogError("Snapshot: no crew ship, Earth traffic or HUD to mark"); return; }
            var crewWas = sim.World.Bodies.Get(crew).Pos;
            var trafficWas = sim.World.Bodies.Get(traffic).Pos;
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            HudShot.Crisp(() =>
            {
                Hold(sim, crew, traffic);
                root.Driver.Step(1);
                // no ship of your company flies yet and your own ship is never picked (a tap on it is a move): the ally marker is drawn round your ship by hand, in the colour Mark gives an ally
                Shot(root, cam, hud, view, sim, crew, traffic, "mark-ally", null, () => view.Hud.Show(root.Bodies.Of(1).position, 4.5f, view.Mark(sim, 1, fighters), cam));
                Shot(root, cam, hud, view, sim, crew, traffic, "mark-neutral", () => view.Claim(Vector2.zero, At(traffic, sim), 1));
                Shot(root, cam, hud, view, sim, crew, traffic, "mark-hostile", () =>   // a fighter: the Sim is told to focus it
                {
                    view.Claim(Vector2.zero, At(crew, sim), 1);
                    root.Driver.Step(1);
                    fighters.Get(crew).Angry = true;   // angry, but not with you
                    fighters.Get(crew).Target = 0;
                    fighters.Get(crew).Firing = false;
                    fighters.Get(crew).Shield = fighters.Get(crew).ShieldMax * .6f;
                });
                Shot(root, cam, hud, view, sim, crew, traffic, "mark-attack", () => { view.Claim(Vector2.zero, At(crew, sim), 2); root.Driver.Step(2); fighters.Get(crew).Hp = fighters.Get(crew).HpMax * .45f; });
                Shot(root, cam, hud, view, sim, crew, traffic, "mark-attack-phone", null, null, true);
            });
            view.Claim(Vector2.zero, At(crew, sim), 2);   // stop firing
            root.Driver.Step(1);
            fighters.Get(crew).Angry = false; fighters.Get(crew).Target = 0; fighters.Get(crew).Firing = false;
            fighters.Get(crew).Shield = fighters.Get(crew).ShieldMax; fighters.Get(crew).Hp = fighters.Get(crew).HpMax;
            view.Claim(Vector2.zero, new Vec2(400f, 400f), 1);   // a click in empty space drops the marker
            sim.World.Bodies.Get(crew) = Body.At(crewWas);   // both back where they flew, out of the later pictures
            sim.World.Bodies.Get(traffic) = Body.At(trafficWas);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
        }

        static Vec2 At(int id, Simulation sim) => sim.World.Bodies.Get(id).Pos;

        static void Hold(Simulation sim, int crew, int traffic)
        {
            sim.World.Bodies.Get(crew) = Body.At(new Vec2(14f, 6f));
            sim.World.Bodies.Get(traffic) = Body.At(new Vec2(-14f, 6f));
        }

        static void Shot(GameRoot root, Camera cam, HudView hud, CombatView view, Simulation sim, int crew, int traffic, string name, System.Action click, System.Action draw = null, bool phone = false)
        {
            Hold(sim, crew, traffic);
            click?.Invoke();
            Hold(sim, crew, traffic);
            root.Driver.Step(1);
            Hold(sim, crew, traffic);
            int w = phone ? 2532 : 1920, tall = phone ? 1170 : 1080;
            HudShot.Take(root, cam, hud, w, tall, phone, name, h =>
            {
                view.Hud.DrawThrough(h.Root.Canvas.worldCamera, w, tall, phone);
                view.Draw();   // the camera has moved onto the ship and the picture's size is set: the marker follows
                draw?.Invoke();
            });
        }
    }
}
