using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>Sol's View: draws what the Sim holds (the station and the pilots, each an entity with a body, so <see cref="BodyViews"/> moves them),
    /// turns the pilots' models to their headings, and draws the planets and the sun behind the play plane. The background is not in the Sim
    /// (no rule reads it): data/systems.json says where, how deep and how big, and its layer in data/layers.json how fast it drifts as the camera
    /// follows the player. Reads the Sim afresh every frame, so a Sim swapped in by a scenario is drawn too. Runs after Flight's View (the camera has moved).</summary>
    [DefaultExecutionOrder(115)]
    public sealed class SolView : MonoBehaviour
    {
        ViewContext view;
        SolModels models;
        StarSystem system;
        HeightTuning heights;
        readonly List<BackdropView> backdrop = new List<BackdropView>();
        System.Collections.Generic.Dictionary<string, Vec2> sky;
        ChartBody[] chart;
        float radius;
        PilotTags tags;

        /// <summary>The moment the planets are placed for (unix seconds): the clock when the world is first drawn after loading (decisions 2026-12-14), or a fixed one a picture sets first.</summary>
        public static long? At { get; set; }

        public int Backdrops => backdrop.Count;

        public static SolView Start(ViewContext view)
        {
            var self = new GameObject("Sol").AddComponent<SolView>();
            self.view = view;
            self.system = StarSystem.Find(view.Data, SolFeature.StartSystem);
            self.heights = HeightTuning.Of(view.Data);
            self.models = Resources.Load<SolModels>(SolModels.Resource);
            if (self.system != null)
            {
                var days = Sky.Days(At ?? System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());   // once: then the planets stay still
                self.sky = Sky.Place(self.system, days, GameCamera.Height);
                self.radius = Chart.Radius(view.Data, self.system);
                self.chart = Chart.Bodies(self.system, self.radius, days);
            }
            self.tags = PilotTags.Create(view);
            if (!self.models) Debug.LogError($"Sol: Resources/{SolModels.Resource}.asset is missing: run ProjectSetup (Editor/SolSetup)");
            else if (self.system != null) self.MakeBackdrop();
            self.PutOnHud(view.Hud);
            self.Draw();
            return self;
        }

        void MakeBackdrop()
        {
            foreach (var b in system.Backdrop)
            {
                var layer0 = SpaceLayer.Find(view.Data, b.Layer);
                if (b.Sun != null)
                {
                    SunLook look = null;
                    foreach (var l in view.Data.Get(SunLook.Topic())) if (l.Id == b.Sun) look = l;
                    if (look != null) backdrop.Add(BackdropView.Sun(transform, b, look, layer0.Parallax, view.Camera.transform.rotation));
                    continue;
                }
                var model = models.Find(b.Model);
                if (!model) { Debug.LogError($"Sol: no model \"{b.Model}\" in SolModels"); continue; }
                var layer = SpaceLayer.Find(view.Data, b.Layer);
                var at = b.At;
                if (b.Orbits && !sky.TryGetValue(b.Id, out at)) continue;   // no frame to place it in (the data check refuses that)
                backdrop.Add(BackdropView.Create(transform, b, Instantiate(model), layer.Parallax, view.Camera.transform.rotation, at));
            }
        }

        /// <summary>What the HUD shows of this feature: the system's name with its zone's colour, and the station on the map.</summary>
        void PutOnHud(HudSlots hud)
        {
            var zone = system == null ? null : Zone.Find(view.Data, system.Zone);
            if (zone != null && ColorUtility.TryParseHtmlString(zone.Color, out var color)) hud.Place(system.Name, color);
            foreach (var z in view.Data.Get(Zone.Topic()))
                if (ColorUtility.TryParseHtmlString(z.Color, out var zc)) hud.Zone(z.Id, z.Name, zc, z.Rule);
            if (system != null)
            {
                var bodies = new SketchBody[chart.Length];
                for (var i = 0; i < bodies.Length; i++)
                {
                    var c = chart[i];
                    bodies[i] = new SketchBody(c.Body.Name, c.Body.Type, !string.IsNullOrEmpty(c.Body.Station), c.Orbit, c.Angle);
                }
                hud.SystemHere(new SystemSketch { Id = system.Id, Name = system.Name, Middle = system.Middle, Radius = radius, Bodies = bodies });   // the Map's chart of the whole system (decisions 2026-12-15)
            }
            hud.Map((sim, player, into) =>
            {
                var stations = sim.World.Find<Station>();
                for (int id = 1; stations != null && id < sim.World.NextId; id++)
                    if (stations.Has(id) && sim.World.Bodies.Has(id)) into.Add(new MapMark { Pos = sim.World.Bodies.Get(id).Pos, Radius = stations.Get(id).Cells / 2f, Kind = MapKind.Station });
            });
        }

        void LateUpdate() => Draw();

        /// <summary>The name tags over the friendly pilots (their canvas).</summary>
        public PilotTags Tags => tags;

        /// <summary>The slots the tags read (the tests put a fake HP and rank in them).</summary>
        public HudSlots Slots => view.Hud;

        /// <summary>One frame of drawing (the editmode tests call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null || !models) return;
            var focus = view.Camera.Focus;
            foreach (var b in backdrop) b.Place(focus);

            var stations = sim.World.Find<Station>();
            var pilots = sim.World.Find<Pilot>();
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (stations != null && stations.Has(id) && !view.Bodies.Of(id)) Show(id, models.Find(stations.Get(id).Model), false, stations.Get(id).Cells);
                if (pilots == null || !pilots.Has(id) || !sim.World.Bodies.Has(id)) continue;   // a ship docked at the station or gone from the system has no body
                if (!view.Bodies.Of(id)) Show(id, models.Find(Crew.ModelOf(view.Data, pilots.Get(id).Class)), true);   // a human of another company flies its crew model (data/crews.json)
                var model = view.Bodies.Of(id);
                if (!model) continue;
                ref var p = ref pilots.Get(id);
                model.rotation = SimSpace.Facing(p.PrevHeading + Wrap(p.Heading - p.PrevHeading) * view.Driver.Alpha);
                if (model.TryGetComponent<Exhaust>(out var fire)) fire.Thrust = Mathf.MoveTowards(fire.Thrust, Thrust(sim, id, p.Class), 3f * Time.deltaTime);
            }
            tags.Draw(sim);
        }

        /// <summary>A copy of the model with its parts filled in, drawn at the body of the entity; a ship gets a thruster on each engine slot
        /// (like the player's ship) and no detail layer (that is the player's alone, docs/design/06-art-style.md rule 9).</summary>
        void Show(int entity, GameObject model, bool ship, float cells = 0f)
        {
            if (!model) { Debug.LogError($"Sol: no model for entity {entity} in SolModels"); return; }
            var body = Instantiate(model);
            body.name = model.name;
            ModelParts.Fill(body, models.parts);
            if (ship) { ModelParts.Mount(body, models.parts, "engine_", "part:thruster"); Exhaust.Fit(body); }   // and the fire behind them, by speed (Draw)
            ModelParts.Show(body, Side.Outside);
            if (!ship && cells > 0f) body.transform.localScale = Vector3.one * (cells / Mathf.Max(0.01f, MaxSide(body)));   // the station is drawn as wide as data/systems.json says
            view.Bodies.Add(entity, body, ship ? heights.Npc : heights.Station);
        }

        static float MaxSide(GameObject model)
        {
            var size = ModelParts.BoundsOf(model).size;
            return Mathf.Max(size.x, size.z);
        }

        /// <summary>How hard a pilot's engines look to work, 0 to 1: its speed over its class's top speed (pilots fly at a steady speed, so speed is the thrust a player reads).</summary>
        float Thrust(Simulation sim, int id, string cls)
        {
            if (!sim.World.Bodies.Has(id)) return 0f;
            var ship = Ships.Find(view.Data, cls);
            var top = ship == null ? 0f : ship.Speed / Ships.PixelsPerCell;
            return top > 0f ? Mathf.Clamp01(sim.World.Bodies.Get(id).Vel.Length / top) : 0f;
        }

        static float Wrap(float a)
        {
            const float Tau = 2f * Mathf.PI;
            a %= Tau;
            if (a > Mathf.PI) a -= Tau;
            else if (a <= -Mathf.PI) a += Tau;
            return a;
        }
    }
}
