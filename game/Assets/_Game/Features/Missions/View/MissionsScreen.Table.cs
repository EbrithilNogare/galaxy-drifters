using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The holo table on the Active tab (HoloTable): the picture, the plates on pins over it (the step to do now in amber, the steps after it, you; on a phone only the step to do now).
    /// The picture is kept while the screen is made again and let go with the tab and the screen.</summary>
    public sealed partial class MissionsScreen
    {
        HoloTable table;
        List<TableSystem> chart;   // the systems of the data, read once a screen
        (string colour, string accent) minerPaint;
        string shape;              // the hologram shown: another one builds itself again
        Vector2Int tableSize;      // the picture in art units
        RectTransform tableFrame;
        readonly List<Rect> plateRects = new List<Rect>();

        /// <summary>The holo table's picture while the Active tab shows it (the tests and pictures read these).</summary>
        public bool TableShown => table != null && tableFrame;
        public TableScene Table => table?.Scene;
        public IReadOnlyList<Rect> Plates => plateRects;
        public Vector2 TableSize => tableSize;
        public int TableDraws => table?.Draws ?? 0;
        public int TableLegs => table?.Legs ?? 0;
        public Camera TableCamera => table?.Camera;
        public RenderTexture TableTexture => table?.Texture;
        /// <summary>The room thing <paramref name="i"/> of the table takes in the picture, in units from its top left.</summary>
        public Rect ThingRect(int i) { var r = table.Box(i); return new Rect(r.x * tableSize.x, r.y * tableSize.y, r.width * tableSize.x, r.height * tableSize.y); }

        /// <summary>Shows the hologram <paramref name="seconds"/> into its building (negative: built); the pictures use it.</summary>
        public void PoseTable(float seconds) => table?.Pose(seconds);

        /// <summary>One frame of the hologram (Refresh calls it).</summary>
        public void Tick(float dt) => table?.Frame(dt);

        void OnDestroy()
        {
            DropTable();
            pictures.Dispose();
            foreach (var thing in pictureMade) Scrap.Kill(thing);
        }

        void DropTable()
        {
            table?.Dispose();
            table = null; shape = null; tableFrame = null;
        }

        /// <summary>The picture at (x, y), w × h, with its hologram and plates. False (and no picture) when there is no room or the model did not load.</summary>
        bool ShowTable(in Orders o, int x, int y, int w, int h)
        {
            plateRects.Clear();
            if (w < 200 || h < 100) { DropTable(); return false; }
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            if (table != null && (tableSize != new Vector2Int(w, h) || !table.Texture)) DropTable();
            if (table == null) table = HoloTable.Make(view, Mathf.RoundToInt(w * scale), Mathf.RoundToInt(h * scale));
            if (table == null) return false;
            tableSize = new Vector2Int(w, h);
            var image = Kit.Rect("Table picture", root, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = table.Texture;
            image.raycastTarget = false;
            tableFrame = image.rectTransform;

            Scenery(o);
            return true;
        }

        /// <summary>Puts the scene as it is now on the table.</summary>
        void Scenery(in Orders o)
        {
            var scene = Plan(o);
            var now = scene.Shape();
            if (now != shape || table.Scene == null) table.Show(scene, true);
            else table.Retell(scene);   // the screen is made again for much that leaves the hologram as it is: only the words are new
            shape = now;
            if (Application.isPlaying) table.Frame(0f); else table.Pose(-1f);   // edit mode runs no frames: all built
        }

        /// <summary>The systems of the data and the miners' paint, read once a screen.</summary>
        List<TableSystem> Chart()
        {
            if (chart != null) return chart;
            IReadOnlyDictionary<string, string> files = Bundle.Read(Resources.Load<TextAsset>(DataOverlay.Resource).text);
            files = DataOverlay.Overlay?.Invoke(files) ?? files;
            minerPaint = TableChart.CrewPaint(files, HoloTuning.Of(view.Data).Miner);
            return chart = TableChart.Read(files);
        }

        TableScene Plan(in Orders o)
        {
            var sim = Sim;
            var at = sim.World.Bodies.Has(view.Player) ? sim.World.Bodies.Get(view.Player).Pos : (Vec2?)null;
            var scene = TablePlan.Build(view.Data, Chart(), o, chosen, MissionsView.Home(view), view.Hud.Here?.Id, at, InHold, Hold.IsFull(sim.World, view.Player), taken);
            foreach (var thing in scene.Things)
            {
                if (thing.Kind == TableKind.Miners) (thing.Colour, thing.Accent) = minerPaint;
                if (thing.Kind != TableKind.Player || !sim.World.Ships.Has(view.Player)) continue;
                thing.Model = sim.World.Ships.Get(view.Player).Class;
                if (view.Paint.Of(sim, view.Player, thing.Model) is { } paint) (thing.Colour, thing.Accent) = (Hex(paint.Color), Hex(paint.Accent));
            }
            if (!scene.Here && scene.Things.Count > 0 && scene.Things[0].Kind == TableKind.Jump && JumpWords(scene.System) is { } cost) scene.Things[0].Words = cost;
            return scene;

            static string Hex(Color32 c) => "#" + ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();
        }

        // ---- the plates

        void BuildPlates()
        {
            var scene = table.Scene;
            var taken = new List<Rect>();
            var things = new List<Rect>();
            for (var i = 0; i < scene.Things.Count; i++) things.Add(ThingRect(i));
            if (scene.Charted && scene.Hole) things.Add(StarRect());   // a plate keeps off the black hole too
            var lines = Kit.Rect("Plate lines", tableFrame, 0, 0, tableSize.x, tableSize.y);
            var size = new Vector2(tableSize.x, tableSize.y);

            RimPlate(scene, taken);
            for (var i = 0; i < scene.Things.Count; i++)
            {
                var thing = scene.Things[i];
                var now = i == 0 && scene.Chosen != null;
                if (now || !big) Plate(thing.Name, big ? null : thing.Words, now ? Palette.Chosen : Palette.Holo, now ? Palette.ChosenText : Palette.Label, things[i], taken, things, lines, size);   // a phone's picture is small: the words beside it say the rest
            }
        }

        float ps => big ? 2f : Mathf.Max(1f, u * .72f);   // the plates' size
        int P(float units) => Mathf.RoundToInt(units * ps);

        void Plate(string name, string words, Color32 colour, Color32 ink, Rect own, List<Rect> taken, List<Rect> things, Transform lines, Vector2 picture)
        {
            var w = Mathf.Max(UiFont.WidthUnits(name, ps), words == null ? 0 : UiFont.WidthUnits(words, ps)) + P(10);
            var h = P(words == null ? 13 : 23);
            var r = TablePlates.Place(picture, new Vector2(w, h), own, taken, things);
            taken.Add(r);
            plateRects.Add(r);
            Pin(lines, r, own, colour);
            var card = Kit.Card(tableFrame, r.x, r.y, r.width, r.height, 4, FrameStyle.Tint(colour, .8f, .1f));
            card.name = "Plate";
            Kit.Text(card.transform, name, P(5), P(3), Palette.White, ps);
            if (words != null) Kit.Text(card.transform, words, P(5), P(13), ink, ps);
        }

        Rect StarRect()
        {
            var r = table.StarBox;
            return new Rect(r.x * tableSize.x, r.y * tableSize.y, r.width * tableSize.x, r.height * tableSize.y);
        }

        /// <summary>A line with one corner from the plate to the thing it names, a dot at the thing.</summary>
        void Pin(Transform lines, Rect plate, Rect own, Color32 colour)
        {
            var to = new Vector2(Mathf.Clamp(plate.center.x, own.xMin, own.xMax), Mathf.Clamp(plate.center.y, own.yMin, own.yMax));
            var from = new Vector2(Mathf.Clamp(to.x, plate.xMin + 3, plate.xMax - 3), Mathf.Clamp(to.y, plate.yMin + 3, plate.yMax - 3));
            var soft = Palette.A(colour, .8f);
            Box(lines, Mathf.RoundToInt(from.x), Mathf.RoundToInt(Mathf.Min(from.y, to.y)), z, Mathf.RoundToInt(Mathf.Abs(to.y - from.y)) + z, soft);
            Box(lines, Mathf.RoundToInt(Mathf.Min(from.x, to.x)), Mathf.RoundToInt(to.y), Mathf.RoundToInt(Mathf.Abs(to.x - from.x)) + z, z, soft);
            Box(lines, Mathf.RoundToInt(to.x) - z, Mathf.RoundToInt(to.y) - z, P(3), P(3), colour);
        }

        /// <summary>How many jumps and fuel cells it is to a system, and how many the ship has; null when there is no way.</summary>
        string JumpWords(string system)
        {
            var jumps = view.Hud.JumpsTo?.Invoke(system) ?? 0;
            if (jumps <= 0) return null;
            var words = jumps == 1 ? "1 jump" : jumps + " jumps";
            if (Perks.Has(Sim.World, view.Player, BigPerk.FreeJumps)) return words;
            var cells = Sim.World.Find<Cells>();
            var have = cells != null && cells.Has(view.Player) ? Mathf.Min(jumps, cells.Get(view.Player).Count) : 0;
            return words + ", " + have + "/" + jumps + (jumps == 1 ? " cell" : " cells");
        }

        /// <summary>On the front edge of the disc: what the chart lacks.</summary>
        void RimPlate(TableScene scene, List<Rect> taken)
        {
            string name = null, words = null;
            if (!scene.Charted) name = scene.SystemName + " is not on the chart";
            else if (scene.Missing != null) name = scene.Missing + " is not on the chart";
            if (name == null) return;
            var w = Mathf.Max(UiFont.WidthUnits(name, ps), words == null ? 0 : UiFont.WidthUnits(words, ps)) + P(12);
            var h = P(words == null ? 13 : 23);
            var rim = table.FrontRim;
            var r = new Rect(Mathf.Round(Mathf.Clamp(rim.x * tableSize.x - w / 2f, 2, tableSize.x - w - 2)), Mathf.Round(Mathf.Clamp(rim.y * tableSize.y - h / 2f, 2, tableSize.y - h - 2)), w, h);
            taken.Add(r);
            plateRects.Add(r);
            var card = Kit.Card(tableFrame, r.x, r.y, r.width, r.height, 4, FrameStyle.Tint(Palette.Holo, .8f, .1f));
            card.name = "Plate";
            Kit.Text(card.transform, name, r.width / 2f, P(3), Palette.White, ps, .5f);
            if (words != null) Kit.Text(card.transform, words, r.width / 2f, P(13), Palette.ChosenText, ps, .5f);
        }
    }
}
