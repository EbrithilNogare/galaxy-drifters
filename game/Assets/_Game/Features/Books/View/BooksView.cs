using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Books.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Books.View
{
    /// <summary>What lies about with pieces of alien books (docs/design/09-world.md → Languages): a dead ship of the race, cold and dark, turning slowly, only the seam of its light still burning low; the archive is a larger one. It has a quiet
    /// name over it; taken, it shrinks away, and a line by the ship counts the pieces.</summary>
    [DefaultExecutionOrder(125)]
    public sealed class BooksView : MonoBehaviour
    {
        public const string Models = "BooksModels";
        const float TurnDegrees = 2.5f, Dark = .32f, Ember = .3f;

        sealed class Drawn { public Transform Root; public string Name; public float Scale, Lean; }

        ViewContext view;
        ModelSet set;
        IReadOnlyList<BookRace> races;
        PickupTuning pickup;
        ShipLabels labels;
        float height;
        readonly Dictionary<int, Drawn> drawn = new Dictionary<int, Drawn>();
        readonly List<int> gone = new List<int>();
        readonly Dictionary<Material, Material> cold = new Dictionary<Material, Material>();

        public int Shown => drawn.Count;
        public ShipLabels Labels => labels;

        public static BooksView Start(ViewContext view)
        {
            var self = new GameObject("Books").AddComponent<BooksView>();
            self.view = view;
            self.races = view.Data.Get(BookRace.Topic());
            self.pickup = PickupTuning.Of(view.Data);
            self.height = HeightTuning.Of(view.Data).Wreck;
            self.labels = ShipLabels.Create(self.transform);
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"Books: Resources/{Models}.asset is missing: run BooksSetup (Features/Books/Editor)");
            view.Driver.Ticked += self.Tell;
            self.Draw();
            return self;
        }

        void LateUpdate() => Draw();

        /// <summary>After every tick: the line for pieces found, by the ship ("+5 Krett books").</summary>
        void Tell(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
            {
                if (e.Entity != view.Player || e.Type == null || !e.Type.StartsWith(BooksFeature.Found, System.StringComparison.Ordinal)) continue;
                var id = e.Type.Substring(BooksFeature.Found.Length + 1);
                foreach (var race in races)
                    if (race.Id == id) view.Notes.Add("books-" + id, race.Name + " books", Accent(race), "Speech", (int)e.Value, pickup.BreakTicks, e.Other != 0 ? e.Other : view.Player, false);
            }
        }

        static Color Accent(BookRace race) => ColorUtility.TryParseHtmlString(race.Color, out var c) ? c : Color.white;

        /// <summary>One frame (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            var wrecks = sim?.World.Find<BookWreck>();
            if (wrecks == null || !set) return;
            var now = sim.Tick + view.Driver.Alpha;
            labels.Begin(view.Camera.Camera);
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!wrecks.Has(id) || !sim.World.Bodies.Has(id)) continue;
                if (!drawn.TryGetValue(id, out var d) || !d.Root) { if ((d = Make(id, wrecks.Get(id))) == null) continue; drawn[id] = d; }
                var p = sim.World.Pickups.Get(id);
                var left = p.Taken == 0 ? 1f : Mathf.Clamp01(1f - (now - p.Taken) / p.Ticks(pickup));
                d.Root.localRotation = Quaternion.Euler(d.Lean, id * 77f + now / Simulation.TickRate * TurnDegrees, d.Lean * .6f);
                d.Root.localScale = Vector3.one * (d.Scale * Mathf.Max(.001f, left));
                if (p.Taken == 0) labels.Label(id, d.Root, new LabelInfo { Name = d.Name, Color = Palette.Dim, Quiet = true });
            }
            labels.End();
            foreach (var pair in drawn) if (!sim.World.Alive(pair.Key) || !wrecks.Has(pair.Key) || !pair.Value.Root) gone.Add(pair.Key);
            foreach (var id in gone) { if (drawn[id].Root) ModelTint.Remove(drawn[id].Root.gameObject); drawn.Remove(id); }
            gone.Clear();
        }

        Drawn Make(int id, BookWreck w)
        {
            var race = races[w.Race];
            var archive = race.Places[w.Place].Archive;
            var model = set.Find(archive ? race.ArchiveModel : race.WreckModel);
            if (!model) { Debug.LogError($"Books: no model {(archive ? race.ArchiveModel : race.WreckModel)} in {Models}: run BooksSetup"); return null; }
            var root = Instantiate(model).transform;
            root.name = "Book wreck " + id;
            Cool(root.gameObject, Accent(race));
            var size = ModelParts.BoundsOf(root.gameObject).size;
            view.Bodies.Add(id, root.gameObject, height);
            return new Drawn { Root = root, Name = archive ? race.Name + " archive" : "Old " + race.Name + " wreck", Scale = (archive ? BooksSystem.ArchiveCells : BooksSystem.WreckCells) / Mathf.Max(.01f, Mathf.Max(size.x, size.z)), Lean = id % 2 == 0 ? 14f : -11f };
        }

        /// <summary>A dead hull: dark, but never so dark that it is lost against the sky (the Wenna's is nearly black), with a breath of the race's light in it.</summary>
        static Color Cold(Color c, Color accent)
        {
            var k = Mathf.Max(Dark, .055f / Mathf.Max(.02f, c.grayscale));
            return new Color(c.r * k + accent.r * .03f, c.g * k + accent.g * .03f, c.b * k + accent.b * .03f, 1f);
        }

        /// <summary>The ship as it is after a very long time: its crystal nearly black, its light an ember.</summary>
        void Cool(GameObject model, Color accent)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    if (!cold.TryGetValue(mats[i], out var copy))
                    {
                        copy = new Material(WorldLook.Finished(mats[i]) ?? mats[i]);
                        var c = mats[i].HasProperty("baseColorFactor") ? mats[i].GetColor("baseColorFactor") : Color.gray;
                        var light = mats[i].name.Contains("glow");
                        ModelTint.Surface(copy, light ? accent * Ember : Cold(c, accent));
                        ModelTint.Glow(copy, light ? accent * Ember : Color.black);
                        cold[mats[i]] = copy;
                    }
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
        }

        void OnDestroy()
        {
            if (view?.Driver) view.Driver.Ticked -= Tell;
            foreach (var m in cold.Values) if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
        }
    }
}
