using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The card of a system or a galaxy, over the side of the stage away from the star it is about: its name, zone and what the zone means (the first sentence), ores and richness, the rule of the system, the neighbours it joins,
    /// and a Jump key that cannot be pressed yet, with the honest reason (the jump feature's, HudSlots.JumpNote; without it data/maptuning.json jumpNote). A galaxy's card opens that galaxy's map. A galaxy with no charts says so and shows nothing else. The card is as high as what is in it.</summary>
    public sealed partial class MapScreen
    {
        void Card()
        {
            if (st.Level == MapState.Galaxy && st.SystemPicked >= 0) SystemCard(st.SystemPicked);
            else if (st.Level == MapState.Universe && st.GalaxyPicked >= 0) GalaxyCard(st.GalaxyPicked);
            else if (st.Level == MapState.Universe)   // the strip the galaxies leave free says what to do
            {
                var card = Open(out var w);
                var y = Paragraph(card.transform, "Press a galaxy to read about it. Its map opens from its card.", 12, 12, w - 24, Palette.Dim) + 6;
                Seal(card, y, w, 0f);
            }
        }

        /// <summary>The corner square at the bottom right that the web page's fullscreen key covers: nothing of ours goes there.</summary>
        float Clear => big ? 72 : 44;

        float CardWidth => Mathf.Min(W * .36f, big ? 330 : 240);

        /// <summary>The card, its height not known yet: <see cref="Seal"/> sizes it once the words are in.</summary>
        Image Open(out float width)
        {
            width = CardWidth;
            var card = Kit.Card(chrome, 0, 0, width, 40, 6, FrameStyle.Glass);
            card.raycastTarget = true;
            return card;
        }

        /// <summary>Puts the card at the bottom of the side away from <paramref name="starX"/> (0 to 1 across the stage), as high as <paramref name="y"/> says, with its brackets.</summary>
        void Seal(Image card, float y, float width, float starX, Vector2? star = null)
        {
            var height = y + 12;
            var side = (big ? tapMin : 40) + 40;
            float top = Mathf.Max(H - height - Clear, chipsBottom > 0f ? chipsBottom + 6 : 0f), railBottom = 14 + 3 * ((big ? tapMin : 40) + 8);
            var onRight = starX < .5f;
            float right = top < railBottom + 4 ? W - width - side - 4 : W - width - Clear, left = 16;
            if (star.HasValue && starWhere != null)   // never over the star the card is about, and over as few others as can be
            {
                float Hidden(float x0)
                {
                    var n = 0f;
                    foreach (var p in starWhere)
                        if (p.x > x0 - 40 && p.x < x0 + width + 40 && p.y > top - 40 && p != Vector2.zero) n += (p - star.Value).sqrMagnitude < 1f ? 100f : 1f;
                    return n;
                }
                if (Hidden(onRight ? left : right) < Hidden(onRight ? right : left)) onRight = !onRight;
            }
            float x = onRight ? right : left;
            card.rectTransform.sizeDelta = new Vector2(width, height);
            card.rectTransform.anchoredPosition = new Vector2(x, -top);
            Kit.Brackets(card.transform, -2, -2, (int)width + 4, (int)height + 4, 8 * (big ? 2 : 1), Palette.A(Palette.Holo, .8f), big ? 2 : 1);
        }

        static string FirstSentence(string text)
        {
            var i = text.IndexOf('.');
            return i > 0 ? text.Substring(0, i + 1) : text;
        }

        void SystemCard(int s)
        {
            var node = plan.Systems[s];
            var gal = plan.Galaxies[plan.GalaxyIndex(node.Galaxy)];
            var b = plan.Bounds(gal.Id);
            var starX = (plan.Position(s).x - b.x0) / (b.x1 - b.x0);
            var card = Open(out var w);
            var t = card.transform;
            float x = 12, inner = w - 24, y = 12;
            int bh = big ? tapMin : 26;
            if (!gal.Charted)
            {
                Say(t, "Unknown star", x, y, Palette.Ink, ts * 1.5f);
                y += UiFont.Cap * ts * 1.5f + 10;
                y = Paragraph(t, tune.UnchartedNote, x, y, inner, Palette.Dim) + 6;
                y = JumpKey(t, y, w, node.Id);
                Seal(card, y, w, starX, starWhere[s]);
                return;
            }
            Say(t, node.Name.ToUpperInvariant(), x, y, Palette.Ink, ts * 1.5f);
            if (s == here) Tag(t, "You are here", w - 12, y, Palette.Holo);
            y += UiFont.Cap * ts * 1.5f + 8;
            Say(t, tune.Kind(node.Kind) + ", " + gal.Name, x, y, Palette.Label);
            y += UiFont.Cap * ts + 8;
            if (view.Hud.TryZone(node.Zone, out var zone))
            {
                Say(t, zone.Name, x, y, zone.Color);
                Say(t, "held by " + tune.Owner(node.Owner), w - 12, y, Palette.Dim, ts * .9f, 1f);
                y += UiFont.Cap * ts + 6;
                y = Paragraph(t, FirstSentence(zone.Rule), x, y, inner, Palette.Dim, ts * .9f) + 4;
            }
            if (node.IsHole) y = Paragraph(t, "A black hole. The way on is sealed.", x, y, inner, Palette.LodeText, ts * .9f) + 2;
            else
            {
                var ores = "";
                foreach (var o in node.Ores) ores += (ores.Length > 0 ? ", " : "") + OreName(o);
                y = Paragraph(t, "Ore: " + ores + ". Rocks pay x" + node.Rich.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ".", x, y, inner, Palette.White, ts * .9f) + 2;
            }
            if (node.Rule.Length > 0) y = Paragraph(t, tune.Rule(node.Rule), x, y, inner, Palette.Bad, ts * .9f) + 2;
            y = OrdersBlock(t, s, x, y, inner);
            var joins = "";
            foreach (var n in plan.Neighbours(s)) if (n >= 0) joins += (joins.Length > 0 ? ", " : "") + plan.Systems[n].Name;
            y = Paragraph(t, "Jump links: " + joins, x, y, inner, Palette.Dim, ts * .9f) + 8;
            if (s == here) { Kit.Button(t, 12, (int)y, (int)w - 24, bh, "Look closer", () => Show(MapState.System), ts); y += bh; }
            else y = JumpKey(t, y, w, node.Id);
            Seal(card, y, w, starX, starWhere[s]);
        }

        /// <summary>The Jump key that cannot be pressed and the reason under it; returns the y under both.</summary>
        float JumpKey(Transform card, float y, float w, string system)
        {
            int bh = big ? tapMin : 26;
            Kit.Button(card, 12, (int)y, (int)w - 24, bh, "Jump", () => { }, ts).Interactable = false;
            var sim = view.Driver.Sim;
            var note = sim != null ? view.Hud.JumpNote?.Invoke(sim, view.Player, system) : null;   // the jump feature says why (no drive yet, jump from the arc, no arc yet, no neighbour); without it the Map's own words
            return Paragraph(card, note ?? tune.JumpNote, 12, y + bh + 5, w - 24, Palette.Bad, ts * .9f);
        }

        void Tag(Transform card, string text, float rightX, float y, Color32 colour)
        {
            var pill = Kit.Banner(card, text, rightX - (UiFont.WidthUnits(text, ts * .9f) + Mathf.RoundToInt(14 * ts * .9f)) / 2f, y - 2, colour, ts * .9f);
            pill.raycastTarget = false;
        }

        void GalaxyCard(int g)
        {
            var gal = plan.Galaxies[g];
            var card = Open(out var w);
            var t = card.transform;
            float x = 12, inner = w - 24, y = 12;
            Say(t, gal.Name.ToUpperInvariant(), x, y, Palette.Ink, ts * 1.5f);
            if (here >= 0 && g == plan.GalaxyIndex(plan.Systems[here].Galaxy)) Tag(t, "You are here", w - 12, y, Palette.Holo);
            y += UiFont.Cap * ts * 1.5f + 8;
            Say(t, tune.Shape(gal.Shape), x, y, Palette.Label);
            y += UiFont.Cap * ts + 8;
            if (gal.Charted)
            {
                Say(t, plan.SystemsOf(gal.Id).Length + " systems, charted", x, y, Palette.White);
                y += UiFont.Cap * ts + 6;
                Say(t, "Enemies: " + tune.Danger(gal.Enemies), x, y, Palette.White);
                y += UiFont.Cap * ts + 10;
            }
            else y = Paragraph(t, tune.UnchartedNote, x, y, inner, Palette.Dim) + 8;
            int bh = big ? tapMin : 26;
            Kit.Button(t, 12, (int)y, (int)w - 24, bh, "Open its map", () => { st.GalaxyShown = g; Show(MapState.Galaxy); }, ts);
            Seal(card, y + bh, w, 0f);
        }
    }
}
