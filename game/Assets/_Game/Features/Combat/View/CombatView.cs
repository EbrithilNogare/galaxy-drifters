using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Combat's View (docs/design/07-ui-controls.md → Fighting, 04-combat-death.md): puts a gun on every laser anchor and turns it toward the ship aimed at (the ship
    /// keeps heading where it flies), draws a bolt when a ship fired and a patch on the shield where a hit stopped (both from the Sim's counters, <see cref="Fighter.Shots"/> and
    /// <see cref="Fighter.Hits"/>), the ring of dots and the name, shield and HP over the focused ship, and the wrecks. A click on a ship focuses it, a double click starts or stops the guns.
    /// Reads the Sim afresh every frame; runs after the other Views have drawn the ships.</summary>
    [DefaultExecutionOrder(130)]
    public sealed class CombatView : MonoBehaviour, IPointerClaim
    {
        public const string Models = "CombatModels";
        /// <summary>A click this far (cells) outside a ship still focuses it.</summary>
        const float ClickSlack = 1.5f;
        const float TurretDegreesPerSecond = 540f;
        static readonly Color Yours = new Color(0.30f, 0.78f, 1f), Theirs = new Color(1f, 0.30f, 0.10f), ShieldColor = new Color(0.35f, 0.80f, 1f);

        sealed class Ship
        {
            public Transform[] Guns = new Transform[0];
            public int Shots, Hits;
            public float Radius;
        }

        ViewContext view;
        ModelSet set;
        FightHud hud;
        FocusRing ring;
        Effects effects;
        System.Func<int, Transform> bodyOf;   // made once: a lambda that captures `this` would be allocated every frame
        PickupTuning pickup;
        readonly Dictionary<int, Ship> ships = new Dictionary<int, Ship>();
        readonly Dictionary<int, WreckView> wrecks = new Dictionary<int, WreckView>();
        readonly Dictionary<string, string> shipNames = new Dictionary<string, string>();

        public int Guns { get; private set; }
        public int Wrecks => wrecks.Count;
        public Effects Fx => effects;
        public FocusRing Ring => ring;
        public FightHud Hud => hud;

        public static CombatView Start(ViewContext view)
        {
            var self = new GameObject("Combat").AddComponent<CombatView>();
            self.view = view;
            self.pickup = PickupTuning.Of(view.Data);
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"Combat: Resources/{Models}.asset is missing: run ProjectSetup (Editor/CombatSetup)");
            self.hud = FightHud.Create(view);
            self.ring = new FocusRing(self.transform);
            self.effects = new Effects(self.transform, self.set ? self.set.Find("bolt_laser") : null);
            foreach (var s in view.Data.Get(Core.Sim.Ships.Topic())) self.shipNames[s.Id] = s.Name;
            view.Pointer?.AddClaim(self);
            self.PutOnHud(view.Hud);
            self.Draw();
            return self;
        }

        /// <summary>What the HUD shows of this feature: your HP and shield, who is angry (orange on the map) and your salvage.</summary>
        void PutOnHud(HudSlots hud)
        {
            hud.Stat(HudSlots.Hp, (sim, id) => { var f = sim.World.Find<Fighter>(); return f != null && f.Has(id) ? (f.Get(id).Hp, f.Get(id).HpMax) : ((float, float)?)null; });
            hud.Stat(HudSlots.Shield, (sim, id) => { var f = sim.World.Find<Fighter>(); return f != null && f.Has(id) ? (f.Get(id).Shield, f.Get(id).ShieldMax) : ((float, float)?)null; });
            hud.Angry((sim, id) => { var f = sim.World.Find<Fighter>(); return f != null && f.Has(id) && f.Get(id).Angry; });
            hud.Line((sim, id) => Salvage(sim.World.Find<Salvage>() is { } store && store.Has(id) ? store.Get(id).Items : null));
        }

        string salvageText = "";
        int salvageTotal = -1;

        /// <summary>"SALVAGE SCRAP 3": the loot kept apart from the cargo (docs/design/02-resources.md); built again only when the total changes.</summary>
        string Salvage(Stock s)
        {
            var total = s == null ? 0 : s.Total;
            if (total == salvageTotal) return salvageText;
            salvageTotal = total;
            if (total == 0) return salvageText = "";
            var sb = new System.Text.StringBuilder("SALVAGE");
            for (int i = 0; i < s.Count; i++) if (s.AmountAt(i) > 0) sb.Append("  ").Append(s.IdAt(i)).Append(' ').Append(s.AmountAt(i));
            return salvageText = sb.ToString();
        }

        void LateUpdate() => Draw();

        /// <summary>One frame of drawing (the editmode tests call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null || !set) return;
            var world = sim.World;
            var fighters = world.Find<Fighter>();
            if (fighters == null) return;
            var now = sim.Tick + view.Driver.Alpha;
            var wreckStore = world.Find<Wreck>();
            for (int id = 1; id < world.NextId; id++)
            {
                if (fighters.Has(id) && view.Bodies.Of(id)) Fight(sim, id, ref fighters.Get(id));
                else if (wreckStore != null && wreckStore.Has(id)) DrawWreck(sim, id, ref wreckStore.Get(id), now);
            }
            effects.Update(now, bodyOf ??= id => view.Bodies.Of(id));
            Focus(sim, fighters, now);
        }

        // ---- ships: guns, bolts, patches

        void Fight(Simulation sim, int id, ref Fighter f)
        {
            var model = view.Bodies.Of(id);
            if (!ships.TryGetValue(id, out var ship))
            {
                ship = new Ship { Radius = Mathf.Max(2f, Mathf.Max(ModelParts.BoundsOf(model.gameObject).extents.x, ModelParts.BoundsOf(model.gameObject).extents.z) * 1.1f), Shots = f.Shots, Hits = f.Hits };
                ModelParts.Mount(model.gameObject, set.parts, "laser_", "part:gun");
                var guns = new List<Transform>();
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                    if (ModelParts.IsAnchor(t.name, "laser_") && t.childCount > 0) guns.Add(t.GetChild(0));
                ship.Guns = guns.ToArray();
                ships[id] = ship;
                Guns += ship.Guns.Length;
            }
            var aimed = f.Target != 0 && view.Bodies.Of(f.Target) ? view.Bodies.Of(f.Target) : null;
            foreach (var gun in ship.Guns) Turn(gun, aimed ? aimed.position : (Vector3?)null, model);
            if (f.Shots != ship.Shots)
            {
                if (aimed && f.Shots > ship.Shots) Shoot(sim, id, ship, aimed, f.Target);
                ship.Shots = f.Shots;
            }
            if (f.Hits != ship.Hits)
            {
                if (f.HitShield) effects.Shield(id, new Vector3(f.HitDir.X, 0f, f.HitDir.Y), ship.Radius, ShieldColor, sim.Tick);
                ship.Hits = f.Hits;
            }
        }

        /// <summary>A turret turns to face where it shoots, on its own; with nothing aimed at it lies along the ship again.</summary>
        void Turn(Transform gun, Vector3? at, Transform ship)
        {
            var step = view.Driver.Frozen ? 360f : TurretDegreesPerSecond * Time.deltaTime;
            Quaternion want;
            if (at.HasValue)
            {
                var d = Vector3.ProjectOnPlane(at.Value - gun.position, Vector3.up);
                want = d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(-d.normalized, Vector3.up) : gun.rotation;   // the models' nose is -Z (SimSpace.ModelYaw)
            }
            else want = ship.rotation;
            gun.rotation = Quaternion.RotateTowards(gun.rotation, want, step);
        }

        void Shoot(Simulation sim, int shooter, Ship ship, Transform target, int targetId)
        {
            var from = ship.Guns.Length > 0 ? ship.Guns[0].position : view.Bodies.Of(shooter).position;
            var away = Vector3.ProjectOnPlane(from - target.position, Vector3.up).normalized;
            var radius = ships.TryGetValue(targetId, out var t) ? t.Radius : 2f;
            var to = target.position + away * radius + Vector3.up * 0.5f;
            var dir = (to - from).normalized;
            effects.Shoot(from + dir * 1.0f + Vector3.up * 0.4f, to, shooter == view.Player ? Yours : Theirs, sim.Tick);
        }

        // ---- the focused ship

        void Focus(Simulation sim, Store<Fighter> fighters, float now)
        {
            if (!fighters.Has(view.Player)) { ring.Hide(); hud.HideLabel(); return; }
            ref var me = ref fighters.Get(view.Player);
            var target = me.Target;
            var model = target != 0 && sim.World.Alive(target) && fighters.Has(target) ? view.Bodies.Of(target) : null;
            if (!model || !ships.TryGetValue(target, out var ship)) { ring.Hide(); hud.HideLabel(); return; }
            ref var f = ref fighters.Get(target);
            ring.Show(model.position, ship.Radius + 1.2f, me.Firing ? FocusRing.Firing : f.Angry ? FocusRing.Angry : FocusRing.Neutral, now);
            var cls = sim.World.Npcs.Has(target) ? sim.World.Npcs.Get(target).Class : null;
            hud.ShowLabel(cls != null && shipNames.TryGetValue(cls, out var name) ? name : "SHIP", f, model.position + new Vector3(0f, 0f, ship.Radius + 2.5f), view.Camera.Camera);
        }

        /// <summary>The fighter a click lands on, or 0: an NPC ship alive, the nearest whose edge is within <see cref="ClickSlack"/>.</summary>
        public int Hit(Vec2 plane)
        {
            var world = view.Driver.Sim.World;
            var fighters = world.Find<Fighter>();
            int best = 0;
            var bestDistance = float.MaxValue;
            for (int id = 1; fighters != null && id < world.NextId; id++)
            {
                if (!fighters.Has(id) || !world.Npcs.Has(id) || !world.Bodies.Has(id) || !ships.TryGetValue(id, out var ship)) continue;
                var d = (world.Bodies.Get(id).Pos - plane).Length - ship.Radius;
                if (d <= ClickSlack && d < bestDistance) { best = id; bestDistance = d; }
            }
            return best;
        }

        public bool Claim(Vector2 screen, Vec2 plane, int taps)
        {
            var sim = view.Driver.Sim;
            var id = sim == null ? 0 : Hit(plane);
            if (id == 0) return false;
            sim.Send(new Command(taps >= 2 ? Sim.Combat.Fire : Sim.Combat.Focus, id));
            return true;
        }

        // ---- wrecks

        void DrawWreck(Simulation sim, int id, ref Wreck data, float now)
        {
            if (!wrecks.TryGetValue(id, out var wreck) || !wreck.Alive)
            {
                var model = set.Find("wreck_fresh");
                if (!model) { Debug.LogError($"Combat: no model wreck_fresh in {Models}"); return; }
                var resource = data.Loot == null ? null : Resource.Find(view.Data, data.Loot);
                var band = Color.white;
                if (resource != null) ColorUtility.TryParseHtmlString(resource.Color, out band);
                wreck = WreckView.Create(id, model, data.Size, band, set.Find("salvage_crate"), data.Pieces);
                wrecks[id] = wreck;
                view.Bodies.Add(id, wreck.Root.gameObject, HeightTuning.Of(view.Data).Wreck);
            }
            var taken = sim.World.Pickups.Has(id) ? sim.World.Pickups.Get(id).Taken : 0;
            var ship = view.Bodies.Of(view.Player);
            wreck.Update(now, taken == 0 ? -1f : (now - taken) / pickup.BreakTicks, ship ? ship.position : wreck.Root.position);
        }
    }
}
