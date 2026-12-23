using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Done tab of the Missions screen (the main missions finished, with their history lines) and the small parts the tabs share: a resource name, a progress bar.</summary>
    public sealed partial class MissionsScreen
    {
        // ---- Done

        /// <summary>Returns how far down it reaches (at most top + h): the panel's height on a desktop.</summary>
        int Done(in Orders o, int top, int w, int h)
        {
            var y = top;
            if (o.MainDone.Count == 0 && o.ContractsDone == 0) { Kit.Text(root, "Nothing done yet. Earth keeps count anyway.", w / 2f, top + 40 * z, Palette.Dim, z, .5f); return top + 90 * z; }
            Transform page = root;
            UiScroll scroll = null;
            if (big) { scroll = UiScroll.Make(root, 0, top, w, h); page = scroll.Content; y = 0; }   // a phone's lists are longer than its room
            Kit.Text(page, "Main missions", 4 * z, y, Palette.Dim, z);
            y += 12 * z;
            foreach (var m in view.Data.Get(MainMission.Topic()))
            {
                if (!o.MainDone.Contains(m.Id)) continue;
                var learn = big ? UiWords.WrapChars(m.Learn, (w - 20 * z) / (UiFont.Advance * z)) : new System.Collections.Generic.List<string> { m.Learn };   // a phone's words wrap
                var card = Kit.Card(page, 0, y, w, (17 + 11 * learn.Count + 2) * z, 5, FrameStyle.Row);
                Kit.Text(card.transform, m.Name, 10 * z, 6 * z, Palette.White, z);
                Kit.Text(card.transform, m.Lode > 0 || m.GivesName == null ? m.Lode + " LD" : m.GivesName, w - 10 * z, 6 * z, Palette.LodeText, z, 1);
                var paid = m.Lode > 0 || m.GivesName == null ? m.Lode + " LD" : m.GivesName;
                if (m.Antimatter > 0) Kit.Text(card.transform, m.Antimatter + " AM", w - 18 * z - UiFont.WidthUnits(paid, z), 6 * z, Palette.AntimatterText, z, 1);
                for (int i = 0; i < learn.Count; i++) Kit.Text(card.transform, learn[i], 10 * z, (17 + 11 * i) * z, Palette.Dim, z);
                y += (17 + 11 * learn.Count + 2 + 4) * z;
            }
            y += 8 * z;
            Kit.Text(page, "Contracts done  " + o.ContractsDone, 4 * z, y, Palette.Normal, z);
            scroll?.SetContentHeight(y + 12 * z);
            return Mathf.Min(y + 14 * z, top + h);
        }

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
