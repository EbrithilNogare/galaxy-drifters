using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View
{
    /// <summary>The Garage screen's strip of every class (along the bottom): a key each with the class's model seen from above and what it is to you (see <see cref="GarageScreen"/>).</summary>
    public sealed partial class GarageScreen
    {
        /// <summary>The pictures of the classes, by class, paint and size in pixels: each is drawn once while the screen is open.</summary>
        readonly PictureQueue pictures = new PictureQueue();

        /// <summary>The keys of the strip by class id (the tests press them).</summary>
        public Dictionary<string, UiButton> ShipKeys { get; } = new Dictionary<string, UiButton>();

        const float FingerWide = 56f;   // data/hud.json phoneTapMin

        const float CardTall = 1.45f;   // a ship's key is never taller than this many of its widths

        /// <summary>The strip along the bottom of a rect of the screen: every class, yours lit, the one you fly marked, the ones out of reach faint with their level.</summary>
        void Strip(float x, float y, float width, float height)
        {
            var g = Hangar;
            const float gap = 4f;
            float cw = (width - (classes.Count - 1) * gap) / classes.Count;
            var tall = Mathf.Min(height, Mathf.Floor(cw * CardTall));   // on a phone the deal card's height would draw them as long slats
            y += height - tall;
            ShipKeys.Clear();
            for (var i = 0; i < classes.Count; i++)
            {
                var c = classes[i];
                var id = c.Id;
                var key = ShipKeys[id] = Kit.Button(root, x + i * (cw + gap), y, Mathf.FloorToInt(cw), Mathf.FloorToInt(tall), "", () => Choose(id), zf);
                key.SetOn(id == chosen);
                var mine = g.Owns(id);
                Model(key.transform, c, 3, 3, cw - 6, tall - 14 * zf - 3, !mine && Level < c.Level);
                var label = id == Flying ? "Flying" : mine ? "Yours" : g.HasLost(id) ? "Lost" : Level < c.Level ? "Lv " + c.Level : c.Name;
                var tc = id == Flying ? Palette.Holo : mine ? Palette.Good : g.HasLost(id) ? Palette.Bad : Palette.Dim;
                var size = Mathf.Min(.75f * zf, (cw - 4) / Mathf.Max(1f, UiFont.Width(label, 1)));
                Kit.Text(key.transform, label, cw / 2f, tall - 11 * zf, tc, size, .5f);
            }
        }

        /// <summary>The class's model as a picture <paramref name="pw"/> × <paramref name="ph"/> units at (x, y) of <paramref name="parent"/>; faint when out of reach. Nothing when the class has no model.</summary>
        void Model(Transform parent, ShipClass c, float x, float y, float pw, float ph, bool dim)
        {
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            int px = Mathf.Clamp(Mathf.RoundToInt(pw * scale), 16, 2048), py = Mathf.Clamp(Mathf.RoundToInt(ph * scale), 16, 2048);
            if (!models || !models.Find(c.Id)) return;
            var paint = view.Paint.Of(view.Driver.Sim, view.Player, c.Id);   // the class in the paint it wears
            var key = c.Id + "/" + (paint?.Key ?? 0) + "/" + px + "x" + py;
            var image = Kit.Rect("Model " + c.Id, parent, x, y, pw, ph).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = new Color(1f, 1f, 1f, dim ? .35f : 1f);
            pictures.Show(image, key, () => ShipPicture.OfModel(view, models.Find(c.Id), models.parts, "Garage " + c.Id, px, py, paint: paint));
        }
    }
}
