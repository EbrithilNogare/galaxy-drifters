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

        void Done(in Orders o, int top, int w)
        {
            var y = top;
            if (o.MainDone.Count == 0 && o.ContractsDone == 0) { Kit.Text(root, "Nothing done yet. Earth keeps count anyway.", w / 2f, top + 40 * z, Palette.Dim, z, .5f); return; }
            Kit.Text(root, "Main missions", 4 * z, y, Palette.Dim, z);
            y += 12 * z;
            foreach (var m in view.Data.Get(MainMission.Topic()))
            {
                if (!o.MainDone.Contains(m.Id)) continue;
                var card = Kit.Card(root, 0, y, w, 30 * z, 6, FrameStyle.Row);
                Kit.Text(card.transform, m.Name, 10 * z, 6 * z, Palette.White, z);
                Kit.Text(card.transform, m.Lode > 0 || m.GivesName == null ? m.Lode + " LD" : m.GivesName, w - 10 * z, 6 * z, Palette.LodeText, z, 1);
                Kit.Text(card.transform, m.Learn, 10 * z, 17 * z, Palette.Dim, z);
                y += 34 * z;
            }
            y += 8 * z;
            Kit.Text(root, "Contracts done  " + o.ContractsDone, 4 * z, y, Palette.Normal, z);
        }

        // ---- parts

        string ResName(string id) => Resource.Find(view.Data, id).Name;

        static void Progress(Transform parent, int x, int y, int w, int h, int have, int need)
        {
            Box(parent, x, y, w, h, Line);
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
