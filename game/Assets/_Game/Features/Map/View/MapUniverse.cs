using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The four galaxies (the Universe level, the user's pick "Four galaxies"): each galaxy's dust in its own shape where data/galaxies.json puts it, its name under it, you ringed in your own galaxy, and the black-hole tunnels
    /// between them as dashed purple lines from hole to hole. Every tunnel is locked: nothing can cross a black hole yet. A press on a galaxy opens its card, which can open that galaxy's map.</summary>
    public sealed partial class MapScreen
    {
        void UniverseLayer()
        {
            int top = big ? 64 : 40, side = big ? 190 : 110;
            float aw = W - 20 - side - CardWidth - 12, ah = H - top - 52, cw = aw * .44f, ch = ah * .46f;
            Say(clip, "Four galaxies", 16, 14, Palette.Ink, big ? 2.4f : 2f);
            Say(clip, "Tunnels between them open at the black holes.", 16, 14 + (big ? 30 : 22), Palette.Dim);
            var where = new Vector2[plan.Systems.Length];
            var boxes = new Rect[plan.Galaxies.Length];
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var gal = plan.Galaxies[g];
                float cx = 20 + aw * gal.AtX, cy = top + ah * gal.AtY;
                boxes[g] = new Rect(cx - cw / 2f, cy - ch / 2f, cw, ch);
            }
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var w = Draw(clip, g, boxes[g].x, boxes[g].y, boxes[g].width, boxes[g].height * .86f, false, out var used);
                boxes[g] = used;
                foreach (var s in plan.SystemsOf(plan.Galaxies[g].Id)) where[s] = w[s];
            }
            var lines = Kit.Rect("Tunnels", clip, 0, 0, W, H).gameObject.AddComponent<MapLines>();
            lines.raycastTarget = false;
            foreach (var t in plan.Tunnels()) lines.Dashed(where[t.A], where[t.B], 1.6f, Palette.A(Palette.Lode, .9f), 6, 5);
            for (var g = 0; g < plan.Galaxies.Length; g++)
            {
                var gal = plan.Galaxies[g];
                var box = boxes[g];
                var on = st.GalaxyPicked == g;
                foreach (var s in plan.SystemsOf(gal.Id)) Star(clip, s, where[s], gal.Charted, false);
                if (on) Ring(clip, box.center.x, box.center.y, Mathf.Max(box.width, box.height) * 1.25f, Mathf.Max(box.width, box.height) * 1.25f, .01f, Palette.A(Palette.Chosen, .8f));
                Say(clip, gal.Name.ToUpperInvariant(), box.center.x, box.yMax + 12, on ? Palette.ChosenText : Palette.Menu, ts, .5f);
                Hit(clip, box.center.x, box.center.y, Mathf.Max(box.width, box.height) * 1.2f, () => { st.GalaxyPicked = g; Build(); });
            }
        }
    }
}
