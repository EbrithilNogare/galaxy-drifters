using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hush.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hush.View
{
    /// <summary>The View of the burned-out stars and the Hush (docs/design/03-universe-zones.md → The Hollow): the stars (<see cref="BurntStars"/>), the ships of the swarm, what shows of them in the dark (<see cref="DarkMarks"/>: a ripple where one moves that nobody sees, and the dark that
    /// clings to it until it is close), the words (<see cref="HushLine"/>) and the stars' marks on the Map. Beams, labels and how one falls apart are the fighting feature's. Reads the Sim afresh every frame; in a system without such stars it does nothing.</summary>
    [DefaultExecutionOrder(116)]
    public sealed class HushView : MonoBehaviour
    {
        public const string Models = "HushModels";
        /// <summary>The dark round one of them: how far it reaches beyond its hull, and how thick it is while it is out of sight.</summary>
        const float Cling = 5f, Thick = .8f;

        sealed class ShipLook { public Transform Model; public float Radius; }

        ViewContext view;
        ModelSet set;
        HushLook look;
        HeightTuning heights;
        HushLine line;
        BurntStars stars;
        Simulation drawn;
        HushPlan plan;
        Color ripple;
        bool told;   // the player knows that one is not dead when it falls apart
        readonly Dictionary<int, ShipLook> looks = new Dictionary<int, ShipLook>();
        readonly List<int> lost = new List<int>();

        public HushLine Line => line;
        public BurntStars Stars => stars;
        /// <summary>Ships of the swarm drawn now (the tests).</summary>
        public int Ships => looks.Count;
        /// <summary>What shows in the dark now (the tests).</summary>
        public List<DarkMark> Marks => view.Dark.Of(this);

        public static HushView Start(ViewContext view)
        {
            var self = new GameObject("Hush").AddComponent<HushView>();
            self.view = view;
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"Hush: Resources/{Models}.asset is missing: run HushSetup (Features/Hush/Editor)");
            self.look = HushTuning.Of(view.Data).Look;
            ColorUtility.TryParseHtmlString(self.look.RippleColour, out self.ripple);
            self.heights = HeightTuning.Of(view.Data);
            self.line = new HushLine(view.Hud, self.transform);
            foreach (var p in view.Data.Get(HushPlan.Topic())) view.Hud.Foes(p.System, FoesOf(p));   // the Map's card says who comes there
            view.Hud.Map(self.OnMap);
            view.Driver.Ticked += self.Seen;
            self.Draw();
            return self;
        }

        static string[] FoesOf(HushPlan p)
        {
            var ids = new List<string>();
            foreach (var m in p.Members) for (int i = 0; i < m.Count; i++) ids.Add(m.Foe);
            return ids.ToArray();
        }

        void OnMap(Simulation sim, int player, List<MapMark> into)
        {
            if (plan == null || sim != drawn) return;
            foreach (var s in plan.Stars) into.Add(new MapMark { Pos = s.At, Radius = s.Cells * .5f, Kind = MapKind.DeadStar, Name = s.Name });
        }

        void LateUpdate() => Draw();

        /// <summary>One frame of drawing (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim != drawn) Change(sim);
            var dark = view.Dark.Of(this);
            dark.Clear();
            if (plan == null || !set) return;
            var world = sim.World;
            var swarms = world.Find<HushSwarm>();
            var now = sim.Tick + view.Driver.Alpha;
            for (int id = 1; swarms != null && id < world.NextId; id++)
            {
                if (!swarms.Has(id)) continue;
                stars.Draw(swarms.Get(id), now, view.Camera.Focus, dark);
                DrawShips(world, swarms.Get(id), dark);
                break;
            }
            line.Draw(now);
        }

        /// <summary>Another game: nothing of the last one stays.</summary>
        void Change(Simulation sim)
        {
            Clear();
            drawn = sim;
            plan = null;
            if (sim != null) foreach (var s in sim.Systems) if (s is HushSystem hush) plan = hush.Plan;
            if (plan == null || !set) return;
            var model = set.Find(plan.Model);
            if (!model) { Debug.LogError($"Hush: no model \"{plan.Model}\" in {Models}: run HushSetup"); plan = null; return; }
            stars = new BurntStars(transform, plan, look, model, heights.Player);
        }

        void DrawShips(World world, in HushSwarm swarm, List<DarkMark> dark)
        {
            var store = world.Find<HushShip>();
            foreach (var pair in looks) if (!world.Alive(pair.Key) || !pair.Value.Model) lost.Add(pair.Key);
            foreach (var id in lost) looks.Remove(id);
            lost.Clear();
            var me = view.Bodies.Of(view.Player);
            for (int i = 0; i < swarm.Members.Length; i++)
            {
                var id = swarm.Members[i];
                if (id == 0 || !store.Has(id) || !world.Bodies.Has(id)) continue;
                ref var h = ref store.Get(id);
                if (!looks.TryGetValue(id, out var ship) && (ship = Make(id, h)) == null) continue;
                Lean.Turn(ship.Model, h.PrevHeading, h.Heading, view.Driver.Alpha, view.Driver.Sim.Tick + view.Driver.Alpha);
                var at = ship.Model.position;
                var whole = Whole(world.Bodies.Get(id).Pos, h.Coming || swarm.Phase == HushPhase.Home);
                ship.Model.localScale = Vector3.one * whole;
                var away = me ? Vector3.Distance(me.position, at) : 0f;
                var far = Mathf.SmoothStep(0f, 1f, (away - (look.RippleFrom - look.RippleFade)) / look.RippleFade);   // 1 out of sight, 0 beside you
                if (far <= 0f) continue;
                var body = world.Bodies.Get(id).Vel;
                var pieces = world.Npcs.Has(id) && world.Npcs.Get(id).Apart > 0;
                dark.Add(new DarkMark { Kind = DarkKind.Shroud, At = at, Radius = (ship.Radius + Cling) * Mathf.Max(.3f, whole), Strength = far * (Cloaked.Is(world, id) && !pieces ? Thick : 1f), Beat = i * .37f });
                if (!pieces) dark.Add(new DarkMark { Kind = DarkKind.Ripple, At = at, Radius = look.Ripple, Strength = far * look.RippleLight, Way = new Vector2(body.X, body.Y), Beat = i * .37f, Colour = ripple });
            }
        }

        /// <summary>How much of a ship is seen while it leaves a star or goes back into one: nothing in its middle, all of it at its edge.</summary>
        float Whole(Vec2 at, bool inside)
        {
            if (!inside) return 1f;
            var star = plan.Stars[plan.Nearest(at)];
            return Mathf.Clamp((at - star.At).Length / (star.Cells * .4f), .05f, 1f);
        }

        ShipLook Make(int id, in HushShip h)
        {
            var member = plan.Members[h.Kind];
            var model = set.Find(member.Model);
            if (!model) { Debug.LogError($"Hush: no model \"{member.Model}\" in {Models}: run HushSetup"); return null; }
            var body = Instantiate(model);
            body.name = model.name;
            ModelParts.Fill(body, set.parts, decks: false);
            ModelParts.Show(body, Side.Outside);   // no thruster on its engine slots: the wrecks it is made of burn nothing any more
            var ship = new ShipLook { Model = body.transform, Radius = ClickPick.RadiusOf(body.transform) };
            view.Bodies.Add(id, body, heights.Npc);
            looks[id] = ship;
            return ship;
        }

        /// <summary>The events of a tick, in words.</summary>
        void Seen(Simulation sim)
        {
            if (plan == null || sim != drawn) return;
            var until = sim.Tick + look.LineSeconds * Simulation.TickRate;
            foreach (var e in sim.Events.Items)
                if (e.Type == HushFeature.Waking && sim.World.Bodies.Has(view.Player)) line.Say(HushLine.Waking(e.Point - sim.World.Bodies.Get(view.Player).Pos, plan.Reach), Palette.Amber, until);
                else if (e.Type == HushFeature.Out && Near(sim, e.Point)) line.Say(HushLine.OutText, Palette.Bad, until);
                else if (e.Type == HushFeature.Home && Near(sim, e.Point)) line.Say(HushLine.HomeText, Palette.Good, until);
                else if (e.Type == ShipEvents.FellApart && !told) { told = true; line.Say(HushLine.ApartText, Palette.Amber, until); }
        }

        /// <summary>The ship is where that star's swarm looks for it, or hardly further.</summary>
        bool Near(Simulation sim, Vec2 star) => sim.World.Bodies.Has(view.Player) && (sim.World.Bodies.Get(view.Player).Pos - star).Length <= plan.Reach * 1.5f;

        void Clear()
        {
            stars?.Destroy();
            stars = null;
            looks.Clear();   // the ships' objects go with their bodies (Core.View)
            view.Dark.Of(this).Clear();
            line?.Stop();
        }

        void OnDestroy()
        {
            if (view == null) return;
            if (view.Driver) view.Driver.Ticked -= Seen;
            Clear();
            view.Dark.Drop(this);
            line?.Destroy();
        }
    }
}
