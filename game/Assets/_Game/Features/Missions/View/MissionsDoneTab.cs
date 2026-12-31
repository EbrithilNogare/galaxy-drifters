using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Done tab of the Missions screen (the history time line that the finished main missions fill in) and the small parts the tabs share: a resource name, a progress bar.</summary>
    public sealed partial class MissionsScreen
    {
        // ---- Done

        /// <summary>The history time line, oldest at the top (data/eras.json), and the contracts done. Returns how far down it reaches (at most top + h): the panel's height on a desktop.</summary>
        int Done(in Orders o, int top, int w, int h)
        {
            var scroll = UiScroll.Make(root, 0, top, w, h);   // the line grows longer than the room
            var page = scroll.Content;
            var missions = view.Data.Get(MainMission.Topic());
            int spine = 5 * z, x = 14 * z, cw = w - x, y = 0;
            Kit.Text(page, "History", 0, y, Palette.Label, z);
            y += 14 * z;
            var from = y;
            var line = Kit.Rect("Spine", page, spine, from, z, 1).gameObject.AddComponent<Image>();
            line.color = Palette.A(Palette.Dim, .45f); line.raycastTarget = false;
            var gap = false;   // unknown things in a row are one gap: their number is not told
            foreach (var era in view.Data.Get(Era.Topic()))
            {
                var named = false;
                foreach (var id in era.Missions)
                {
                    if (!MissionsFeature.Done(o, id))
                    {
                        if (gap) continue;
                        gap = true;
                        Dot(page, spine, y + 6 * z, z, Palette.A(Palette.Dim, .45f));
                        Kit.Text(page, "Not yet known", x, y + 2 * z, Palette.A(Palette.Dim, .6f), z);
                        y += 18 * z;
                        continue;
                    }
                    gap = false;
                    if (!named)
                    {
                        named = true;
                        Dot(page, spine, y + 6 * z, 3 * z, Palette.Label);
                        Kit.Text(page, era.Name, x, y + 2 * z, Palette.Label, z);
                        y += 16 * z;
                    }
                    MainMission m = null;
                    foreach (var each in missions) if (each.Id == id) m = each;
                    var words = UiWords.WrapChars(m.Learn, (cw - 16 * z) / (UiFont.Advance * z));
                    var high = (19 + 11 * words.Count) * z;
                    var card = Kit.Card(page, x, y, cw, high, 5, FrameStyle.Row);
                    Kit.Text(card.transform, m.Name, 8 * z, 6 * z, Palette.Dim, z);
                    for (int i = 0; i < words.Count; i++) Kit.Text(card.transform, words[i], 8 * z, (17 + 11 * i) * z, Palette.White, z);
                    Dot(page, spine, y + 10 * z, 2 * z, Palette.White);
                    y += high + 4 * z;
                }
            }
            line.rectTransform.sizeDelta = new Vector2(z, y - from - 8 * z);
            y += 6 * z;
            Kit.Text(page, "Contracts done  " + o.ContractsDone, 0, y, Palette.Normal, z);
            scroll.SetContentHeight(y + 12 * z);
            return Mathf.Min(top + y + 12 * z, top + h);
        }

        /// <summary>A mark on the time line, its middle on the line.</summary>
        static void Dot(Transform parent, int spine, int middle, int half, Color32 colour) => Box(parent, spine - half, middle - half, 2 * half + 1, 2 * half + 1, colour);

        // ---- parts

        string ResName(string id) => Resource.Find(view.Data, id).Name;

        /// <summary>A bar of what is done; <paramref name="picked"/>, when more: what is aboard and not handed in yet, in amber behind it.</summary>
        static void Progress(Transform parent, int x, int y, int w, int h, int have, int need, int picked = 0)
        {
            Box(parent, x, y, w, h, Line);
            if (picked > have && need > 0) Box(parent, x, y, Mathf.Clamp(Mathf.CeilToInt(w * (float)picked / need), 1, w), h, Palette.Amber);
            var f = need <= 0 ? 0 : Mathf.Clamp(w * have / need, 0, w);
            if (f > 0) Box(parent, x, y, f, h, Fill);
        }

        static void Box(Transform parent, int x, int y, int w, int h, Color32 c)
        {
            var img = Kit.Rect("Box", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
        }
    }
}
