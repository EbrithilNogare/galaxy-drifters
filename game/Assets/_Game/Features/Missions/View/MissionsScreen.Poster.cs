using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The main order among the cards (the user's pick, 2027-01-01): a wide poster, the sky of the system its next step is in, before it the model it is about, and its name and step in front.
    /// The sky is painted by the game itself (<see cref="Nebula.Small"/>), so every main order has its picture.</summary>
    public sealed partial class MissionsScreen
    {
        static Texture2D shade;   // dark on the left, where the words stand, clear on the right

        static Texture2D Shade()
        {
            if (shade) return shade;
            shade = new Texture2D(4, 1, TextureFormat.RGBA32, false) { name = "Poster shade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            shade.SetPixels32(new[] { Palette.A(Palette.Space, .88f), Palette.A(Palette.Space, .7f), Palette.A(Palette.Space, .12f), Palette.A(Palette.Space, 0f) });
            shade.Apply(false, true);
            return shade;
        }

        void Poster(in Orders o, RectTransform into, int y, int w, int h)
        {
            const string key = MissionsFeature.Main;
            var b = Read(o, key);
            var home = MissionsView.Home(view);
            var known = TableStops.Of(view.Data, Chart(), o, key, new Bearings(home, null, _ => 0, false, taken), out var next, out _);
            var card = Kit.Card(into, 0, y, w, h, 5, key == chosen ? FrameStyle.Tint(Palette.Holo, .9f, .2f) : FrameStyle.Row);
            card.name = "Order " + key;
            card.raycastTarget = true;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Show(TabActive, key));

            int edge = Mathf.Max(1, S(1)), iw = w - 2 * edge, ih = h - 2 * edge;
            var inside = Kit.Card(card.transform, edge, edge, iw, ih, 5, FrameStyle.Tint(Palette.Space, 1f, 0f));   // the picture is cut like the card
            inside.name = "Poster";
            inside.gameObject.AddComponent<Mask>();
            var sky = Kit.Rect("Sky", inside.transform, 0, 0, iw, ih).gameObject.AddComponent<RawImage>();
            sky.raycastTarget = false;
            sky.texture = Nebula.Small(view.Data, known && next.System != null ? next.System : home);
            var band = Mathf.Min(1f, ih * 16f / (9f * iw));   // the middle of the sky, as wide as the card
            sky.uvRect = new Rect(0f, (1f - band) / 2f, 1f, band);
            var dark = Kit.Rect("Shade", inside.transform, 0, 0, iw, ih).gameObject.AddComponent<RawImage>();
            dark.raycastTarget = false;
            dark.texture = Shade();
            var side = Mathf.Min(iw * 2 / 5, ih * 2);
            Picture(o, key, card.transform, w - edge - side, edge, side, ih - S(big ? 4 : 7));

            int x = S(6), room = w - side * 2 / 3 - x, star = S(big ? 9 : 12);
            var size = Mathf.Min((big ? 1.25f : 1.5f) * u, (room - star) / Mathf.Max(1f, UiFont.Width(b.Title, 1)));
            var name = new System.Collections.Generic.List<string> { b.Title };
            if (size < u && !big) { size = u; name = UiWords.Wrap(b.Title, room - star, size); }   // a long name: two lines; a phone's card has room for one
            size = Mathf.Max(size, .8f * u);
            int top = S(big ? 4 : 8), line = Mathf.RoundToInt(UiFont.Cap * size), step = Mathf.RoundToInt(10 * size);
            Kit.Icon(card.transform, "Star", x + star * .4f, top + line / 2f, .42f * u).color = Palette.Amber;
            for (var i = 0; i < Mathf.Min(2, name.Count); i++) Kit.Text(card.transform, Cut(i == 1 && name.Count > 2 ? name[1] + " " + name[2] : name[i], room - star, size), x + star, top + i * step, Palette.White, size);
            if (name.Count > 1) line += step;
            var count = Short(o, b, out var have, out var need, out var picked);
            if (known && b.Deliver && b.Main.Loads && count.IndexOf('/') < 0 && !string.IsNullOrEmpty(next.Words)) count = next.Words;   // "Load the parts", as its plate on the table says
            Kit.Text(card.transform, Cut(count, room, u), x, top + line + S(big ? 4 : name.Count > 1 ? 6 : 8), Palette.Amber, u);
            if (Worst(Check(o, key)) is var worst && worst != ReadyState.Ok)
            {
                Box(card.transform, w - S(13), S(4), S(9), S(9), StateColour(worst));
                Kit.Text(card.transform, "!", w - S(8.5f), S(5), Palette.Space, u, .5f);
            }
            Progress(card.transform, x, h - S(big ? 5 : 8), w - 2 * x, S(big ? 2 : 3), have, need, picked);
        }
    }
}
