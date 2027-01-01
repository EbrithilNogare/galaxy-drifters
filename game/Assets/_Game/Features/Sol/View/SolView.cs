using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>Sol's View: draws what the Sim holds (the station and the pilots, each an entity with a body, so <see cref="BodyViews"/> moves them),
    /// turns the pilots' models to their headings, and draws the planets and the sun behind the play plane. The background is not in the Sim
    /// (no rule reads it): data/systems.json says where, how deep and how big, and its layer in data/layers.json how fast it drifts as the camera
    /// follows the player and how much further away it is. Reads the Sim afresh every frame, so a Sim swapped in by a scenario is drawn too. Runs after Flight's View (the camera has moved).</summary>
    [DefaultExecutionOrder(115)]
    public sealed class SolView : MonoBehaviour
    {
        ViewContext view;
        SolModels models;
        StarSystem system;
        HeightTuning heights;
        readonly List<BackdropView> backdrop = new List<BackdropView>();
        readonly List<Transform> landmarks = new List<Transform>();
        System.Collections.Generic.Dictionary<string, Vec2> sky;
        ChartBody[] chart;
        float radius;
        PilotTags tags;
        HatchView hatch;
        ShipSpeeds speeds;

        /// <summary>The moment the planets are placed for (unix seconds): the clock when the world is first drawn after loading (decisions 2026-12-14), or a fixed one a picture sets first.</summary>
        public static long? At { get; set; }

        public int Backdrops => backdrop.Count;

        /// <summary>How many landmarks of the system are drawn on the play plane.</summary>
        public int Landmarks => landmarks.Count;

        public static SolView Start(ViewContext view)
        {
            var self = new GameObject("Sol").AddComponent<SolView>();
            self.view = view;
            self.speeds = new ShipSpeeds(view.Data);
            self.system = SolFeature.Of(view.Driver.Sim) ?? SolFeature.Home(view.Data);   // the system the Sim lays out
            self.heights = HeightTuning.Of(view.Data);
            self.models = Resources.Load<SolModels>(SolModels.Resource);
            self.Lay();
            self.hatch = new HatchView(view);
            self.tags = PilotTags.Create(view, self.transform);
            self.tags.Under = self.hatch.Under;
            if (!self.models) Debug.LogError($"Sol: Resources/{SolModels.Resource}.asset is missing: run ProjectSetup (Editor/SolSetup)");
            else if (self.system != null) self.MakeBackdrop();
            self.PutOnHud(view.Hud);
            self.Draw();
            return self;
        }

        /// <summary>The system's sky, radius and chart (the planets where they are today, placed once for this system).</summary>
        void Lay()
        {
            if (system == null) return;
            PaintLook.Star(FirstStar());
            Nebula.Show(NebulaTuning.Of(view.Data, system.Id));
            var days = Sky.Days(At ?? System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());   // once: then the planets stay still
            sky = Sky.Place(system, days, GameCamera.Height);
            radius = Chart.Radius(view.Data, system);
            chart = Chart.Bodies(system, radius, days);
        }

        /// <summary>The Sim now lays out another system than the one this view was made for (a scenario of the dev build starts in one: <c>start.system</c>): the background, the name and the chart of the Map follow it.</summary>
        void Change(StarSystem next)
        {
            foreach (var b in backdrop) if (b.Root) Scrap.Kill(b.Root.gameObject);
            backdrop.Clear();
            foreach (var l in landmarks) if (l) Scrap.Kill(l.gameObject);
            landmarks.Clear();
            system = next;
            Lay();
            if (models) MakeBackdrop();
            Name();
        }

        void MakeBackdrop()
        {
            foreach (var l in system.Landmarks)
            {
                var model = models.Find(l.Model);
                if (!model) { Debug.LogError($"Sol: no model \"{l.Model}\" in SolModels"); continue; }
                landmarks.Add(LandmarkView.Create(transform, l, Instantiate(model), models.parts));
            }
            var zoom = CameraTuning.Of(view.Data).ZoomMax;
            var places = new Dictionary<Backdrop, SkyPlace>();
            foreach (var b in system.Backdrop)
            {
                var at = b.At;
                if (b.Orbits && !sky.TryGetValue(b.Id, out at)) continue;   // no frame to place it in (the data check refuses that)
                var layer = SpaceLayer.Find(view.Data, b.Layer);
                places[b] = new SkyPlace(at, b.Depth, b.Size, layer.Parallax).Pushed(layer.Push, zoom, heights.Player);
            }
            foreach (var b in system.Backdrop)
            {
                if (!places.TryGetValue(b, out var place)) continue;
                var squeeze = SkyPlace.Squeeze(places.Where(p => p.Key.Layer == b.Layer).Select(p => p.Value), SpaceLayer.Find(view.Data, b.Layer).Nearest);
                if (b.Sun != null)
                {
                    SunLook look = null;
                    foreach (var l in view.Data.Get(SunLook.Topic())) if (l.Id == b.Sun) look = l;
                    if (look != null) backdrop.Add(BackdropView.Sun(transform, b, look, place, squeeze, view.Camera.transform.rotation));
                    continue;
                }
                if (b.Model == HoleDisc.Model) { backdrop.Add(BackdropView.Hole(transform, b, place, squeeze)); continue; }
                var model = models.Find(b.Model);
                if (!model) { Debug.LogError($"Sol: no model \"{b.Model}\" in SolModels"); continue; }
                backdrop.Add(BackdropView.Create(transform, b, Instantiate(model), place, squeeze));
            }
        }

        /// <summary>What the HUD shows of this feature: the system's name with its zone's colour, and the station on the map.</summary>
        void PutOnHud(HudSlots hud)
        {
            foreach (var z in view.Data.Get(Zone.Topic()))
                if (ColorUtility.TryParseHtmlString(z.Color, out var zc)) hud.Zone(z.Id, z.Name, zc, z.Rule);
            Name();
            foreach (var s in view.Data.Get(StarSystem.Topic()))   // the Map's plate says who lives there
            {
                var ids = new List<string>();
                foreach (var c in s.AllCast()) if (c.Kind == CastKind.Crew) ids.Add(c.FoeId);
                hud.Foes(s.Id, ids.ToArray());
                hud.Stations(s.Id, System.Array.ConvertAll(s.Stations, t => t.Name));
            }
            hud.Map((sim, player, into) =>
            {
                var stations = sim.World.Find<Station>();
                for (int id = 1; stations != null && id < sim.World.NextId; id++)
                    if (stations.Has(id) && sim.World.Bodies.Has(id)) into.Add(new MapMark { Pos = sim.World.Bodies.Get(id).Pos, Radius = stations.Get(id).Cells / 2f, Kind = MapKind.Station, Name = stations.Get(id).Name });
            });
        }

        /// <summary>The system's name with its zone's colour, and its chart for the Map.</summary>
        void Name()
        {
            var hud = view.Hud;
            var zone = system == null ? null : Zone.Find(view.Data, system.Zone);
            if (zone != null && ColorUtility.TryParseHtmlString(zone.Color, out var color)) hud.Place(system.Name, color);
            if (system != null)
            {
                var bodies = new SketchBody[chart.Length];
                for (var i = 0; i < bodies.Length; i++)
                {
                    var c = chart[i];
                    bodies[i] = new SketchBody(c.Body.Name, c.Body.Type, !string.IsNullOrEmpty(c.Body.Station), c.Orbit, c.Angle);
                }
                var sketch = new SystemSketch { Id = system.Id, Name = system.Name, Middle = system.Middle, Radius = radius, Hole = system.Star == "black hole", Sunless = BiggestSun() == null && system.Star != "black hole", Bodies = bodies, Planet = StationPlanet() };
                var sun = BiggestSun();
                if (sun != null && ColorUtility.TryParseHtmlString(sun.Core, out var core) && ColorUtility.TryParseHtmlString(sun.Corona, out var corona)) { sketch.StarCore = core; sketch.StarGlow = corona; }
                hud.SystemHere(sketch);   // the Map's chart of the whole system (decisions 2026-12-15)
            }
        }

        /// <summary>The planet in the sky the station is at, else the largest.</summary>
        SkyPlanet StationPlanet()
        {
            Backdrop found = null;
            var home = false;
            foreach (var b in system.Backdrop)
            {
                if (b.Body == null || b.Model == null) continue;
                var at = System.Array.Exists(chart, c => c.Body.Name == b.Body && !string.IsNullOrEmpty(c.Body.Station));
                if (found != null && (home && !at || home == at && b.Size <= found.Size)) continue;
                found = b; home = at;
            }
            if (found == null) return default;
            return new SkyPlanet(found.Model, found.Id, ColorUtility.TryParseHtmlString(found.Tint, out var tint) ? tint : Color.white, found.Mute);
        }

        /// <summary>The colour of the system's light: the glow of its first star, or a black hole's inner disc.</summary>
        Color FirstStar()
        {
            foreach (var b in system.Backdrop)
                if (b.Sun != null)
                    foreach (var l in view.Data.Get(SunLook.Topic()))
                        if (l.Id == b.Sun && ColorUtility.TryParseHtmlString(l.Corona, out var glow)) return glow;
            return PaintLook.Hole(LightTuning.Of(view.Data).Paint);
        }

        /// <summary>The look of the biggest sun in the system's sky (of two, the one the eye takes for the system's), or null.</summary>
        SunLook BiggestSun()
        {
            SunLook found = null;
            var size = 0f;
            foreach (var b in system.Backdrop)
                if (b.Sun != null && b.Size > size)
                    foreach (var l in view.Data.Get(SunLook.Topic()))
                        if (l.Id == b.Sun) { found = l; size = b.Size; }
            return found;
        }

        void LateUpdate() => Draw();

        /// <summary>The labels over the friendly pilots.</summary>
        public PilotTags Tags => tags;

        /// <summary>The openings of the stations' decks and the ships in them.</summary>
        public HatchView Hatch => hatch;

        /// <summary>The slots the tags read (the tests put a fake HP and rank in them).</summary>
        public HudSlots Slots => view.Hud;

        /// <summary>One frame of drawing (the editmode tests call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null || !models) return;
            var laid = SolFeature.Of(sim);
            if (laid != null && laid != system) Change(laid);
            var focus = view.Camera.SkyFocus;
            var eye = view.Camera.SkyEye;
            foreach (var b in backdrop) b.Place(focus, eye);

            var stations = sim.World.Find<Station>();
            var pilots = sim.World.Find<Pilot>();
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (stations != null && stations.Has(id) && !view.Bodies.Of(id)) Show(id, models.Find(stations.Get(id).Model), false, stations.Get(id).Cells);
                if (pilots == null || !pilots.Has(id) || !sim.World.Bodies.Has(id)) continue;   // a ship docked at the station or gone from the system has no body
                if (!view.Bodies.Of(id))
                {
                    var crew = Crew.Of(view.Data, pilots.Get(id).Class, pilots.Get(id).Kind, sim.World.Npcs.Has(id) ? sim.World.Npcs.Get(id).Foe : null);   // a human of another company flies its crew model, the Wakeful their class's own in red (data/crews.json)
                    Show(id, models.Find(crew?.Model ?? pilots.Get(id).Class), true, 0f, crew?.Color != null ? new PaintColours(GD.UI.Palette.Hex(crew.Color), GD.UI.Palette.Hex(crew.Accent)) : (PaintColours?)null);
                    if (crew != null && crew.Light > 0f && view.Bodies.Of(id) is { } lit && lit) ModelTint.Lift(lit.gameObject, crew.Light, GD.UI.Palette.Hex(crew.Edge));
                }
                var model = view.Bodies.Of(id);
                if (!model) continue;
                ref var p = ref pilots.Get(id);
                Lean.Turn(model, p.PrevHeading, p.Heading, view.Driver.Alpha, view.Driver.Sim.Tick + view.Driver.Alpha);
                if (model.TryGetComponent<Exhaust>(out var fire)) fire.Toward(Thrust(sim, id, p.Class), Exhaust.NpcRate);
            }
            hatch.Draw(sim);
            tags.Draw(sim);
        }

        /// <summary>A copy of the model with its parts filled in, drawn at the body of the entity; a ship gets a thruster on each engine slot
        /// (like the player's ship) and no detail layer (that is the player's alone, docs/design/06-art-style.md rule 9).</summary>
        void Show(int entity, GameObject model, bool ship, float cells = 0f, PaintColours? paint = null)
        {
            if (!model) { Debug.LogError($"Sol: no model for entity {entity} in SolModels"); return; }
            var body = Instantiate(model);
            body.name = model.name;
            ModelParts.Fill(body, models.parts, decks: false);   // only ever drawn from outside: no deck furniture in memory (the player's ship keeps its decks, GameRoot)
            if (ship) { ModelParts.Mount(body, models.parts, "engine_", "part:thruster"); Exhaust.Fit(body); }   // and the fire behind them, by speed (Draw)
            ModelParts.Show(body, Side.Outside);
            if (!ship && cells > 0f) body.transform.localScale = Vector3.one * (cells / Mathf.Max(0.01f, MaxSide(body)));   // the station is drawn as wide as data/systems.json says
            if (!ship && cells > 0f) body = Centred(body);
            view.Bodies.Add(entity, body, ship ? heights.Npc : heights.Station);
            if (!ship) hatch.Add(entity, body);
            if (paint.HasValue) ShipPaint.Apply(body, paint);   // the same paint code as the player's ship: a swap of the channel materials, after the finish
        }

        /// <summary>The station under a root of its own, shifted so that the middle of its deck is seen under a ship that stands on the station's point. Ships fly above the deck and the camera looks down at a slant,
        /// so without the shift the deck under the ship lies a few cells off.</summary>
        GameObject Centred(GameObject station)
        {
            var deck = 0f;
            foreach (var node in station.GetComponentsInChildren<Transform>(true))
                if (node.name == "dock" || ModelParts.IsAnchor(node.name, "dock_")) { deck = node.position.y - station.transform.position.y; break; }
            var root = new GameObject(station.name);
            station.transform.SetParent(root.transform, false);
            station.transform.localPosition = new Vector3(0f, 0f, CameraRig.Lift(heights.Player - heights.Station - deck));
            return root;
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
            return Exhaust.ThrustFor(sim.World.Bodies.Get(id).Vel.Length, speeds.Cells(cls));
        }
    }
}
