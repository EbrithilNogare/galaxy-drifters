using GD.Core.View;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The crafter's card as a shelf (the user's pick, 2027-01-01): pictures first. A tile for each thing that can be made, the chosen one large beside them with its name, time, price and the Craft key,
    /// under them the store as boxes and the queue as tiles (a press takes a job out). The pictures are drawn once from the models of the game (<see cref="PictureQueue"/>). Everything is sized to the card, so
    /// every count is in sight.</summary>
    public sealed partial class LabScreen
    {
        int Across => big ? 3 : 4;   // the shelf has room for more things than there are today; a phone has larger tiles and one row
        int Down => big ? 1 : 2;
        const string Cell = "fuel_cell";
        const int MostBoxes = 20;         // a store larger than this is a bar, its boxes would be dust
        readonly PictureQueue pictures = new PictureQueue();
        int made;                          // the recipe chosen on the shelf

        /// <summary>The recipe shown large on the crafter's card (the tests read it).</summary>
        public int Made => made;

        /// <summary>The model a recipe's picture is drawn from: the fuel cell, or the boards of the room's own library (lab_parts.glb).</summary>
        static GameObject ModelOf(ModelSet set, string recipe) => recipe == LabPlan.CellId ? set.Find(Cell) : Board(set.parts.transform);

        static GameObject Board(Transform library)
        {
            foreach (var t in library.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("lab_board", System.StringComparison.Ordinal)) return t.gameObject;
            return null;
        }

        void Shelf(LabRoom room)
        {
            var plan = room.Plan;
            made = Mathf.Clamp(made, 0, plan.Recipes - 1);
            float gap = 4 * z, left = Mathf.Floor(cardInner * .54f), x2 = left + 2 * gap, side = cardInner - x2, top = cy;
            var tile = Mathf.Floor((left - (Across - 1) * gap) / Across);
            var tall = big ? btn : tile;
            for (var i = 0; i < Across * Down; i++)
            {
                var at = i;
                float x = (i % Across) * (tile + gap), y = top + i / Across * (tall + gap);
                var here = i < plan.Recipes;
                var box = Kit.Card(cardBody, x, y, tile, tall, 4, !here ? FrameStyle.Tint(Palette.Chosen, .25f, .02f) : i == made ? FrameStyle.Tint(Palette.Chosen, 1f, .28f) : FrameStyle.Tint(Palette.Chosen, .5f, .1f));
                if (!here) continue;
                box.name = "Recipe " + plan.RecipeId[i];
                box.raycastTarget = true;
                box.gameObject.AddComponent<Button>().onClick.AddListener(() => { made = at; ui++; Refresh(); });
                Picture(box.transform, i, 2 * z, 2 * z, tile - 4 * z, tall - 4 * z);
            }
            cy = top + Down * tall + (Down - 1) * gap + gap;

            // the store of what is chosen
            var cells = plan.RecipeId[made] == LabPlan.CellId;
            int have = cells ? room.Cells : room.Parts, most = cells ? room.CellCapacity : plan.PartsMax;
            Words("In store " + have + "/" + most, Palette.Dim, left);
            if (most <= MostBoxes)
            {
                var row = Mathf.Min(10, most);
                float small = 2 * z, one = Mathf.Min(14 * z, Mathf.Floor((left - (row - 1) * small) / row));
                for (var i = 0; i < most; i++)
                {
                    var box = Kit.Card(cardBody, i % row * (one + small), cy + i / row * (one + small), one, one, 2, FrameStyle.Tint(Palette.Chosen, i < have ? .8f : .35f, i < have ? .25f : .02f));
                    if (i < have) Picture(box.transform, made, 1, 1, one - 2, one - 2);
                }
                cy += Mathf.CeilToInt(most / (float)row) * (one + small);
            }
            else
            {
                new LabBar(cardBody, 0, cy, left, 5 * z, Palette.Chosen).Set((float)have / most);
                cy += 7 * z;
            }
            QueueTiles(room, left);
            var leftEnd = cy;

            // the chosen thing, large: its picture takes what the words and the key leave of the left side's height
            float pad = 4 * z, inner = side - 2 * pad;
            var id = plan.RecipeId[made];
            var no = NoCraft(room, made);
            var says = new System.Collections.Generic.List<(string Text, Color32 Ink)>();
            void Say(string text, Color32 ink) { foreach (var line in UiWords.Wrap(text, inner, z)) says.Add((line, ink)); }
            Say(plan.RecipeName[made] + ", " + LabText.Time(room.CraftTicks(made)), Palette.White);
            Say(RecipeCost(plan, made), OfPrice(no) ? Palette.Bad : Palette.LodeText);
            if (no != null && !OfPrice(no) && no != LabRoom.QueueFull) Say(no, Palette.Bad);   // a full queue: its count beside it says so
            var words = says.Count * LineH + btn + 2 * pad + 4 * z;
            var high = Mathf.Max(inner * .6f, leftEnd - top - words);
            var panel = Kit.Card(cardBody, x2, top, side, high + words, 4, FrameStyle.Tint(Palette.Chosen, .9f, .12f));
            panel.name = "Large";
            Picture(panel.transform, made, pad, pad, inner, high);
            cy = top + pad + high + 2 * z;
            foreach (var (text, ink) in says) { Kit.Text(cardBody, text, x2 + side / 2f, cy, ink, z, .5f); cy += LineH; }
            cy += 2 * z;
            Key("Craft", () => Send(LabFeature.CraftOf(id)), no == null, x2 + pad, inner);
            cy = Mathf.Max(top + high + words, leftEnd) + gap;
        }

        /// <summary>The queue as tiles, <paramref name="width"/> wide, as many in a row as a finger can tell apart: what is made, the first with a bar; a press on a tile takes the job out.</summary>
        void QueueTiles(LabRoom room, float width)
        {
            cy += 2 * z;
            var label = Words("", Palette.Dim, width);
            live.Add(r => label.Text = ("Queue " + r.QueueCount + "/" + r.Slots + (r.QueueCount > 0 ? "  " + LabText.Time(r.CraftLeft) : "")).ToUpperInvariant());
            float gap = 3 * z, high = btn;
            var row = Mathf.Clamp(Mathf.FloorToInt((width + gap) / (btn + gap)), 1, room.Slots);
            var one = Mathf.Min(Mathf.Floor((width - (row - 1) * gap) / row), 1.4f * btn);
            for (var i = 0; i < room.Slots; i++)
            {
                var at = i;
                float x = i % row * (one + gap), y = cy + i / row * (high + gap);
                if (i >= room.QueueCount) { Kit.Card(cardBody, x, y, one, high, 4, FrameStyle.Tint(Palette.Chosen, .25f, .02f)); continue; }
                var key = Kit.Button(cardBody, x, y, Mathf.RoundToInt(one), Mathf.RoundToInt(high), "", () => Send(LabFeature.UnqueueOf(at)), z);
                key.name = "Button X";
                Picture(key.transform, room.Queue[i], 2 * z, 2 * z, one - 4 * z, high - (i == 0 ? 7 : 4) * z);
                if (i > 0) continue;
                var bar = new LabBar(key.transform, 3 * z, high - 5 * z, one - 6 * z, 3 * z, Palette.Chosen);
                live.Add(r => { if (r.QueueCount > 0) bar.Set(1f - (float)r.CraftLeft / r.CraftTicks(r.Queue[0])); });
            }
            cy += Mathf.CeilToInt(room.Slots / (float)row) * (high + gap);
        }

        /// <summary>What a recipe makes, as a picture of its model.</summary>
        void Picture(Transform parent, int recipe, float x, float y, float width, float height)
        {
            var id = Room.Plan.RecipeId[recipe];
            var set = Resources.Load<ModelSet>(LabPicture.Models);
            var model = set ? ModelOf(set, id) : null;
            if (!model || width < 2 || height < 2) return;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            int px = Mathf.Max(8, Mathf.RoundToInt(width * scale)), py = Mathf.Max(8, Mathf.RoundToInt(height * scale));
            var image = Kit.Rect("Picture", parent, x, y, width, height).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            if (PlayerLevel() < Room.Plan.RecipeLevel[recipe]) image.color = new Color(.45f, .45f, .45f, 1f);   // not yet
            pictures.Show(image, id + "/" + px + "x" + py, () =>
            {
                var picture = ShipPicture.OfModel(view, model, set.parts, "Craft " + id, px, py);
                if (picture == null) return null;
                if (id == LabPlan.CellId) CellStar.Light(picture.Copy);
                picture.FrameAslant(.92f);
                return picture;
            });
        }
    }
}
