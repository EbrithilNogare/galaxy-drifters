using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Combat's View (docs/design/07-ui-controls.md → Fighting, 04-combat-death.md): puts the guns a ship has on its laser anchors (the fitted ones: <see cref="ShipGear"/>; an NPC's from data/foes.json; no laser, no gun) and turns them toward the ship aimed at (the ship
    /// keeps heading where it flies), draws a beam from every gun while the Sim says the ship is burning one (<see cref="Fighter.Beaming"/>) and what it does where it lands (<see cref="Effects"/>: the shield rings,
    /// or the hull sparks and burns, by <see cref="Fighter.HitShield"/> of the target), the name and tag over every NPC ship and, on the clicked one, its corner brackets and its shield and HP bars (all in the 3D scene: <see cref="ShipMarks"/>), and the wrecks. A click on a ship that can be fought
    /// focuses it (Earth's own ships are not fighters: the click goes through to a move), a double click starts or stops the guns. Reads the Sim afresh every frame; runs after the other Views have drawn the ships.</summary>
    [DefaultExecutionOrder(130)]
    public sealed partial class CombatView : MonoBehaviour, IPointerClaim
    {
        public const string Models = "CombatModels";
        const float TurretDegreesPerSecond = 540f;

        sealed class Ship
        {
            public Transform[] Guns = new Transform[0];
            /// <summary>The laser slot of each gun.</summary>
            public int[] Slots = new int[0];
            /// <summary>The soot and cracks on it, made when its hull first falls under a half.</summary>
            public Scorch Scorch;
            /// <summary>Where each gun's barrel ends, in that gun's own frame (<see cref="Muzzle"/>); a beam starts there.</summary>
            public Vector3[] Muzzles = new Vector3[0];
            /// <summary>Where gun <paramref name="i"/>'s barrel ends now, in the world (the gun turns, so this is asked every frame).</summary>
            public Vector3 Muzzle(int i) => Guns[i].TransformPoint(Muzzles[i]);
            /// <summary>The module on each laser slot the guns were made for (null: empty), so they are made again only when that changes.</summary>
            public string[] Mounted;
            /// <summary>The model the guns were mounted on: a new model (the player boarded another ship) gets its own.</summary>
            public Transform Model;
            /// <summary>The time (ticks) the burst now burning began; below 0: no beam.</summary>
            public float Since = -1f;
            public float Radius, Reach;   // Radius: the shield (the widest side); Reach: how far it reaches at any heading, for its label and brackets (ShipLabels.RadiusOf)
            /// <summary>Height of the model's middle above its own origin: the flat line a beam is cast along (ships fly at different heights only for the picture).</summary>
            public float MidY;
            /// <summary>The boxes of the model's meshes, where a beam meets the hull.</summary>
            public HullHit Hull;
            /// <summary>Where a press takes the ship.</summary>
            public TapShape Tap;
        }

        ViewContext view;
        ModelSet set;
        ShipMarks marks;
        LockedLine locked;
        Effects effects;
        Silk silk;
        Gel gel;
        Apart apart;
        System.Func<int, Transform> bodyOf;   // made once: a lambda that captures `this` would be allocated every frame
        System.Func<int, bool> shieldUp;
        PickupTuning pickup;
        readonly Dictionary<int, Ship> ships = new Dictionary<int, Ship>();
        readonly Dictionary<string, Foe> foes = new Dictionary<string, Foe>();
        Color yours, theirs;
        /// <summary>The marker colours by who a ship is (data/beam.json).</summary>
        Color ally, neutral, hostile, attack;
        /// <summary>A ship clicked that cannot be fought (Earth traffic, your own ship): it gets the marker too, the Sim is not told. 0: none.</summary>
        int picked;
        /// <summary>The player's refused presses on Fire seen so far, and the tick until which the "Weapons locked" line shows (data/beam.json lockedSeconds).</summary>
        int seenRefused;
        long lockedUntil;
        float alertHz, lockedTicks, baseReach;
        readonly Dictionary<int, (Transform model, float reach, TapShape tap)> sizes = new Dictionary<int, (Transform, float, TapShape)>();

        public int Guns { get; private set; }
        public int Wrecks => wrecks.Count;
        public Effects Fx => effects;
        public ShipMarks Marks => marks;
        public LockedLine Line => locked;
        /// <summary>How many ticks the "Weapons locked" line stays (data/beam.json lockedSeconds).</summary>
        public int LockedTicks => (int)lockedTicks;
        public int Picked => picked;

        public static CombatView Start(ViewContext view)
        {
            var self = new GameObject("Combat").AddComponent<CombatView>();
            self.view = view;
            self.pickup = PickupTuning.Of(view.Data);
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"Combat: Resources/{Models}.asset is missing: run ProjectSetup (Editor/CombatSetup)");
            self.marks = ShipMarks.Create(self.transform);
            var look = BeamLook.Of(view.Data);
            self.silk = new Silk(self.transform);
            self.gel = new Gel(self.transform);
            self.apart = new Apart();
            self.effects = new Effects(self.transform, look) { Cover = id => self.silk.Has(id) ? Silk.Torn : self.gel.Has(id) ? Gel.Torn : (Color?)null };
            ColorUtility.TryParseHtmlString(look.Yours, out self.yours);
            ColorUtility.TryParseHtmlString(look.Theirs, out self.theirs);
            self.ally = Palette.Ally; ColorUtility.TryParseHtmlString(look.MarkNeutral, out self.neutral);
            ColorUtility.TryParseHtmlString(look.MarkHostile, out self.hostile); ColorUtility.TryParseHtmlString(look.MarkAttack, out self.attack);
            self.locked = LockedLine.Create(view.Hud);
            self.surge = CombatTuning.Of(view.Data);
            self.baseReach = self.surge.Reach(1f, 1) / Ships.PixelsPerCell;
            self.alertHz = look.AlertBlinkHz; self.lockedTicks = look.LockedSeconds * Simulation.TickRate;
            foreach (var f in view.Data.Get(Foe.Topic())) self.foes[f.Id] = f;
            view.Pointer?.AddClaim(self);
            self.PutOnHud(view.Hud);
            self.StartBreakup();
            self.StartBlasts();
            view.Driver.Ticked += self.Looted;
            view.Driver.Ticked += self.PackCalled;
            view.Driver.Ticked += self.LanceBurnt;
            view.Driver.Ticked += self.Burst;
            self.Draw();
            return self;
        }

        /// <summary>What the HUD shows of this feature: your HP and shield, who is angry (orange on the map) and your salvage.</summary>
        void PutOnHud(HudSlots hud)
        {
            hud.Stat(HudSlots.Hp, (sim, id) => { var f = sim.World.Find<Fighter>(); return f != null && f.Has(id) ? (f.Get(id).Hp, f.Get(id).HpMax) : ((float, float)?)null; });
            hud.Stat(HudSlots.Shield, (sim, id) => { var f = sim.World.Find<Fighter>(); return f != null && f.Has(id) ? (f.Get(id).Shield, f.Get(id).ShieldMax) : ((float, float)?)null; });
            hud.Vitals = (sim, id) => { var f = sim.World.Find<Fighter>(); if (f == null || !f.Has(id)) return null; ref var x = ref f.Get(id); return new VitalsMark(x.Hp, x.HpMax, x.Shield, x.ShieldMax); };
            hud.Focused = () => focused;
            hud.FoeName = id => foes.TryGetValue(id, out var foe) ? foe.Name : null;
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
            loads = world.Find<GunLoad>();
            effects.BeginFrame();
            DrawBurns(now);
            circled = clouded = 0;
            marks.Begin(view.Camera.Camera);
            (threats ??= new ThreatArrows(transform)).Begin();
            ChooseFocus(sim, fighters);
            for (int id = 1; id < world.NextId; id++)
            {
                if (fighters.Has(id) && view.Bodies.Of(id)) Fight(sim, id, ref fighters.Get(id), now, fighters);
                else if (wreckStore != null && wreckStore.Has(id)) DrawWreck(sim, id, ref wreckStore.Get(id), now);
            }
            effects.EndFrame();
            for (int i = circled; i < circles.Count; i++) circles[i].Hide();
            for (int i = clouded; i < clouds.Count; i++) clouds[i].Hide();
            foreach (var s in ships.Values) s.Scorch?.EndFrame();
            silk.EndFrame();
            gel.EndFrame(now / Simulation.TickRate);
            apart.EndFrame();
            Unveil();
            Listen(sim, fighters, now);
            Warn(sim, fighters);
            Lines(sim, fighters);
            PlayBreakup(sim, now);
            PlayFelled(sim, now);
            TidyWrecks(now);
            effects.Update(now, bodyOf ??= id => view.Bodies.Of(id), shieldUp ??= id => view.Driver.Sim?.World.Find<Fighter>() is { } f && f.Has(id) && f.Get(id).Shield > 0f);
            Focus(sim, fighters);
            if (view.Bodies.Of(view.Player) is { } own && own) marks.Own(own.position, Reach(view.Player, own)); else marks.Own(Vector3.zero, 0f);
            marks.End();
            threats.End(view.Camera.Camera, marks.Labels, attack, now / Simulation.TickRate);
        }

        // ---- ships: guns, beams, impacts

        void Fight(Simulation sim, int id, ref Fighter f, float now, Store<Fighter> fighters)
        {
            var model = view.Bodies.Of(id);
            if (!ships.TryGetValue(id, out var ship) || ship.Model != model)
            {
                if (ship != null) { Guns -= ship.Guns.Length; ship.Scorch?.Destroy(); }
                ship = new Ship { Model = model, Radius = ClickPick.RadiusOf(model), Reach = ShipLabels.RadiusOf(model), MidY = ModelParts.BoundsOf(model.gameObject).center.y - model.position.y, Hull = HullHit.Of(model.gameObject), Tap = TapShape.Of(model.gameObject) };   // the hull before a gun is on it
                ships[id] = ship;
            }
            Arm(ship, GunsOf(sim, id), HullGuns(sim, id));
            if (InPieces(sim, id, model, ship, now)) return;
            var hidden = id != view.Player && Cloaked.Is(sim.World, id);
            Circles(id, model, f, now, hidden);
            Field(id, f);   // what it laid is there, also when nobody sees the ship
            if (!hidden) Threat(sim.World, id, model, f);
            if (hidden) { Hidden(sim, id, model, ship); return; }
            var shell = sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Shell;
            if ((f.Silk || shell || silk.Has(id)) && silk.Draw(id, model, ship.Radius, shell ? 1f : f.Silk ? Share(f.Shield, f.ShieldMax) : 0f) is var torn && torn > 0) effects.Tear(model.position, ship.Radius, torn, now, Silk.Torn);
            if (f.Gel && gel.Draw(id, model, ship.Radius, Share(f.Shield, f.ShieldMax)) is var drops && drops > 0) effects.Tear(model.position, ship.Radius, drops, now, Gel.Torn);
            var aimed = f.Target != 0 && view.Bodies.Of(f.Target) ? view.Bodies.Of(f.Target) : null;
            foreach (var gun in ship.Guns) Turn(gun, aimed ? aimed.position : (Vector3?)null, model);
            if (f.Beaming && aimed && fighters.Has(f.Target))
            {
                if (ship.Since < 0f) ship.Since = now;
                Burn(id, ship, aimed, f.Target, fighters.Get(f.Target).HitShield, now);
                Jump(id, ship, aimed, f.Target, f.Split, 0, now); Jump(id, ship, aimed, f.Target, f.SplitToo, 1, now);
            }
            else ship.Since = -1f;
            Load(id, model, ship, aimed, f, fighters, now);
            if (ship.Scorch != null || Share(f.Hp, f.HpMax) < Scorch.Half) if (!Cloaked.Is(sim.World, id)) (ship.Scorch ??= new Scorch(model, transform, id)).Draw(Share(f.Hp, f.HpMax), now / Simulation.TickRate);
            Aim(id, model, f);
            Spin(model, f, now / Simulation.TickRate);
            Surge(id, model, f);
            Label(sim, id, model, ship, ref f, fighters, f.Alert > 0 ? Blink(now) : 0f);   // an Alert ship has seen you and is about to attack: its label blinks a mark
        }

        /// <summary>The alert mark's opacity: it blinks <see cref="alertHz"/> times a second.</summary>
        float Blink(float now) => alertHz > 0f && Mathf.Repeat(now / Simulation.TickRate * alertHz, 1f) > .5f ? .35f : 1f;

        /// <summary>Whether the "Weapons locked" line shows: for lockedSeconds after the Sim refused a press on Fire (it counts them, <see cref="Fighter.Refused"/>).</summary>
        bool Locked(Simulation sim, Store<Fighter> fighters)
        {
            var refused = fighters.Has(view.Player) ? fighters.Get(view.Player).Refused : 0;
            if (refused > seenRefused) lockedUntil = sim.Tick + (long)lockedTicks;
            seenRefused = refused;
            return sim.Tick < lockedUntil;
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

        /// <summary>One beam from every gun of the shooter to where it lands, and what the beam does there: on the shield, the point of the shield's ball that faces the shooter;
        /// on the hull, the first point of the target's own meshes along the flat line from below the gun to the target's middle (<see cref="HullHit"/>).</summary>
        void Burn(int shooter, Ship ship, Transform target, int targetId, bool onShield, float now)
        {
            var origin = ship.Guns.Length > 0 ? ship.Muzzle(0) : view.Bodies.Of(shooter).position;
            var away = Vector3.ProjectOnPlane(origin - target.position, Vector3.up).normalized;
            if (away.sqrMagnitude < 0.5f) away = Vector3.right;
            var across = new Vector3(-away.z, 0f, away.x);
            ships.TryGetValue(targetId, out var t);
            var radius = t != null ? t.Radius : 2f;
            var hit = target.position + away * radius + Vector3.up * 0.5f;
            if (!onShield && t != null && t.Hull != null && t.Hull.Cast(Flat(origin, target.position.y + t.MidY), Flat(target.position, target.position.y + t.MidY), out var onHull)) hit = onHull;   // one plane: the shooter's height does not slant the cast
            var spread = onShield ? 0.3f : 0.06f;   // on the hull the guns' beams meet at the burn
            var mine = shooter == view.Player;   // only your own beam is drawn over the ships (decisions 2026-12-15); theirs hide behind the hulls nearer the camera
            var color = mine ? yours : targetId == view.Player ? theirs : SideOf(shooter);   // red is at you; two sides at war burn in their own light
            var wide = Boost(shooter, ref color);
            var horn = !mine && view.Driver.Sim.World.Find<Fighter>().Get(shooter).Hears;
            var age = (now - ship.Since) / Simulation.TickRate;
            int n = Mathf.Max(1, ship.Guns.Length);
            for (int i = 0; i < n; i++)
            {
                var to = hit + across * ((i - (n - 1) * 0.5f) * spread);
                var from = ship.Guns.Length > 0 ? ship.Muzzle(i) : origin + (to - origin).normalized + Vector3.up * 0.4f;   // from the barrel's end; a ship with no gun model burns from just off its middle
                effects.Beam(from, to, color, now, age, shooter * 7 + i, mine, horn, wide, ShapeOf(shooter, ship, i));
            }
            effects.Impact(shooter, targetId, hit, away, radius, onShield, now);
        }

        static Vector3 Flat(Vector3 p, float y) => new Vector3(p.x, y, p.z);

        public bool Claim(Vector2 screen, Vec2 plane, int taps)
        {
            if (breakup != null) return Press();
            var sim = view.Driver.Sim;
            var id = sim == null ? 0 : Pick(plane, view.Pointer && view.Pointer.Finger);
            picked = id != 0 && !Fights(id) ? id : 0;   // a ship that cannot be fought is marked, and the click is not a move
            if (id == 0 || picked != 0) return picked != 0;
            sim.Send(new Command(taps >= 2 ? Sim.Combat.Fire : Sim.Combat.Focus, id));
            return true;
        }
    }
}
