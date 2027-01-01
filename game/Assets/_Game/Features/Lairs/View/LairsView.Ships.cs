using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lairs.Sim;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>The ships of the lairs: each as its member's model in its member's paint (data/lairs.json: the boss may have an accent of its own), with thrusters where the model has engine slots, turned to its heading. A silent boss glows faintly and
    /// lights up when it is hit; a drone on its way home shrinks into its boss's dark before the Sim takes it in.</summary>
    public sealed partial class LairsView
    {
        const string HushGlow = "hush_glow", SpireGlow = "krett_glow", Growth = "_growth";   // a laser anchor in growth, not on a mount
        const float AsleepGlow = 0.1f, SpireBeat = 1.5f, DroneBurst = 2.5f, SpireBurst = 6f, DroneHome = 10f;
        static readonly int GlowId = Shader.PropertyToID("emissiveFactor"), SkinId = Shader.PropertyToID("baseColorFactor");

        sealed class ShipLook { public int Lair; public LairRole Role; public string Foe, Class; public Transform Model; public Exhaust Fire; public Material Glow; public Color Awake, Skin; public float Lit = -1f; public Transform Mouth; }

        readonly Dictionary<int, ShipLook> looks = new Dictionary<int, ShipLook>();
        readonly List<int> lost = new List<int>();

        /// <summary>Ships of lairs drawn now (the tests).</summary>
        public int Ships => looks.Count;

        void DrawShips(Simulation sim, Store<Lair> lairs, float now)
        {
            var world = sim.World;
            var store = world.Find<LairShip>();
            foreach (var pair in looks) if (!world.Alive(pair.Key) || !pair.Value.Model) lost.Add(pair.Key);
            foreach (var id in lost) { ModelTint.Remove(looks[id].Glow); looks.Remove(id); }
            lost.Clear();
            for (int id = 1; id < world.NextId; id++)
            {
                if (!store.Has(id) || !world.Bodies.Has(id) || !world.Npcs.Has(id)) continue;
                ref var s = ref store.Get(id);
                if (!lairs.Has(s.Lair)) continue;
                ref var l = ref lairs.Get(s.Lair);
                if (!looks.TryGetValue(id, out var ship) && (ship = Make(id, s, l)) == null) continue;
                Lean.Turn(ship.Model, s.PrevHeading, s.Heading, view.Driver.Alpha, view.Driver.Sim.Tick + view.Driver.Alpha);
                var speed = world.Bodies.Get(id).Vel.Length;
                if (ship.Fire) ship.Fire.Toward(Exhaust.ThrustFor(speed, Mathf.Max(1f, speeds.Cells(ship.Class))), Exhaust.NpcRate);
                if (s.Role == LairRole.Drone) ship.Model.localScale = Vector3.one * Coming(world, id, l, s);
                if (ship.Mouth && ship.Mouth.childCount > 0) Bare(ship);
                if (ship.Glow && s.Role == LairRole.Spire) Light(ship, SpireLight(l));
                else if (ship.Glow && s.Role == LairRole.Boss && plans[l.Id].Maw != null) MouthLight(ship, l, plans[l.Id]);
                else if (ship.Glow) Wake(ship, world.Npcs.Get(id).Silent);
            }
        }

        /// <summary>How much of a drone is seen: all of it, but less and less over the last <see cref="DroneHome"/> cells of its way home.</summary>
        float Coming(World world, int id, in Lair l, in LairShip s)
        {
            if (s.Fresh || l.Boss == 0 || !world.Bodies.Has(l.Boss) || world.Npcs.Get(id).Follow != 0) return 1f;
            return Mathf.Clamp(((world.Bodies.Get(id).Pos - world.Bodies.Get(l.Boss).Pos).Length - taken) / DroneHome, 0.05f, 1f);
        }

        /// <summary>The Hush carries no gun: its beam comes out of the growth itself, so the gun the fighting feature put there (it aims and burns from it) is not drawn.</summary>
        static void Bare(ShipLook ship)
        {
            foreach (var r in ship.Mouth.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            ship.Mouth = null;
        }

        /// <summary>How bright a spire is: it burns while it can call, beats faster and brighter as the next call comes, and is nearly out when nobody is left to come.</summary>
        float SpireLight(in Lair l)
        {
            if (!plans.TryGetValue(l.Id, out var plan) || plan.Spires == null) return 1f;
            if (l.Stock < plan.Spires.Pack && l.DronesOut == 0) return AsleepGlow;
            if (!l.Alarmed || l.DronesOut > 0) return 1f;
            var near = 1f - Mathf.Clamp01(l.NextDrone / (float)LairShips.CallTicks(plan, l.SpiresUp));
            return 1f + near * SpireBeat * (.5f + .5f * Mathf.Sin(near * near * 40f));
        }

        static void Light(ShipLook ship, float lit)
        {
            if (lit == ship.Lit) return;
            ship.Lit = lit;
            ship.Glow.SetColor(GlowId, ship.Awake * lit);
            ModelTint.Surface(ship.Glow, ship.Skin * Mathf.Min(1f, lit));
        }

        void Wake(ShipLook ship, bool silent)
        {
            var want = silent ? AsleepGlow : 1f;
            var lit = ship.Lit < 0f || view.Driver.Frozen ? want : Mathf.MoveTowards(ship.Lit, want, Time.deltaTime / Mathf.Max(look.WakeSeconds, 1e-3f));
            if (lit == ship.Lit) return;
            ship.Lit = lit;
            ship.Glow.SetColor(GlowId, ship.Awake * lit);
            ModelTint.Surface(ship.Glow, ship.Skin * lit);
        }

        ShipLook Make(int id, in LairShip s, in Lair l)
        {
            if (!plans.TryGetValue(l.Id, out var plan)) return null;
            var member = s.Role == LairRole.Boss ? plan.Boss : s.Role == LairRole.Escort ? plan.Escort : s.Role == LairRole.Spire ? plan.Spires?.Ship : plan.Drones?.Ship;
            var model = member == null ? null : set.Find(member.Model);
            if (!model) { Debug.LogError($"Lairs: no model \"{member?.Model}\" in {Models}: run LairsSetup"); return null; }
            var body = Instantiate(model);
            body.name = model.name;
            ModelParts.Fill(body, set.parts, decks: false);   // only ever drawn from outside
            if (!member.Model.StartsWith("krett_", System.StringComparison.Ordinal) && !member.Model.StartsWith("wenna_", System.StringComparison.Ordinal)) ModelParts.Mount(body, set.parts, "engine_", "part:thruster");   // the Krett and the Wenna have no engine of ours
            var ship = new ShipLook { Lair = s.Lair, Role = s.Role, Foe = member.Foe, Class = member.Class, Model = body.transform, Fire = Exhaust.Fit(body) };
            ModelParts.Show(body, Side.Outside);
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) if (ModelParts.IsAnchor(t.name, "laser_") && t.name.EndsWith(Growth, System.StringComparison.Ordinal)) ship.Mouth = t;
            var glow = s.Role == LairRole.Spire ? SpireGlow : (plan.Silent || plan.Maw != null) && s.Role == LairRole.Boss ? HushGlow : null;
            if (glow != null && ModelTint.Own(body, glow).TryGetValue(glow, out ship.Glow)) { ship.Awake = ship.Glow.GetColor(GlowId); ship.Skin = ship.Glow.GetColor(SkinId); }
            view.Bodies.Add(id, body, heights.Npc);
            if (member.Color != null) ShipPaint.Apply(body, new PaintColours(LairPlace.Hex(member.Color), LairPlace.Hex(member.Accent)));
            if (member.Light > 0f) ModelTint.Lift(body, member.Light, LairPlace.Hex(member.Edge), glow);
            looks[id] = ship;
            return ship;
        }

        void ClearShips()
        {
            foreach (var s in looks.Values) ModelTint.Remove(s.Glow);
            looks.Clear();
            Untie();
        }
    }
}
