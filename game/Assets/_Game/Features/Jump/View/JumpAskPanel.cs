using GD.Features.Jump.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GD.Features.Jump.View
{
    /// <summary>What <see cref="JumpAskPanel.Build"/> made: the card and its two keys.</summary>
    public readonly struct JumpAsk
    {
        public readonly Image Card;
        public readonly UiButton Cross, NotNow;

        public JumpAsk(Image card, UiButton cross, UiButton notNow) { Card = card; Cross = cross; NotNow = notNow; }
    }

    /// <summary>The black hole's question at the bottom centre (docs/design-system.md): a glass card with amber corner brackets (a warning, not a reward), "Hole ahead" in amber, "Cross to &lt;system&gt;?" in white, the line that there is no way back yet, and
    /// two keys on its right, Cross (lit) over Not now. Built for desktop and phone (larger parts, size-2 text, keys at least a finger high). The words are data/jump.json's.</summary>
    public static class JumpAskPanel
    {
        /// <summary>The card for a hole leading to <paramref name="target"/> in <paramref name="root"/>'s art area, <paramref name="lift"/> GUI units over its place; <paramref name="tapMin"/> is how high a phone's key is at least (the HUD's data).</summary>
        public static JumpAsk Build(UiRoot root, JumpTuning words, string target, int tapMin, float lift, UnityAction cross, UnityAction notNow, bool free = false)
        {
            bool big = root.Big;
            float k = big ? 1.5f : 1f, ts = big ? 2f : 1f;
            int pad = R(12 * k), gap = R(14 * k), between = R(5 * k);
            int keyH = big ? Mathf.Max(tapMin, 40) : 26, keyGap = R(6 * k);
            float nameSize = ts * 1.6f;
            string question = words.Question(target), note = free ? words.AskNoteFree : words.AskNote;
            int keyW = Mathf.Max(Kit.KeyWidth(words.AskYes, ts, big ? 92 : 64), Kit.KeyWidth(words.AskNo, ts, big ? 92 : 64));
            int textW = Mathf.Max(UiFont.WidthUnits(question, nameSize), Mathf.Max(UiFont.WidthUnits(words.AskTitle, ts), UiFont.WidthUnits(note, ts * .9f)));
            float cap = UiFont.Cap, textH = cap * ts + between + cap * nameSize + between + cap * ts * .9f;
            int keysH = 2 * keyH + keyGap, inner = Mathf.CeilToInt(Mathf.Max(textH, keysH));
            int w = pad + textW + gap + keyW + pad, h = pad + inner + pad;
            var card = Kit.Card(root.Art, Pixel.Round((root.Width - w) / 2f), root.Height - h - R(16 * k) - lift, w, h, 6, FrameStyle.Glass);
            card.raycastTarget = true;   // a press on the panel is the panel's, not a flight order
            Kit.Brackets(card.transform, 0, 0, w, h, R(8 * k), Palette.A(Palette.Amber, .8f));

            float top = pad + (inner - textH) / 2f;
            Kit.Text(card.transform, words.AskTitle, pad, top, Palette.Amber, ts);
            float nameY = top + cap * ts + between;
            Kit.Text(card.transform, question, pad, nameY, Palette.White, nameSize);
            Kit.Text(card.transform, note, pad, nameY + cap * nameSize + between, Palette.Dim, ts * .9f);

            int keyX = pad + textW + gap, keyTop = pad + (inner - keysH) / 2;
            var yes = Kit.Button(card.transform, keyX, keyTop, keyW, keyH, words.AskYes, cross, ts);
            yes.SetOn(true);
            var no = Kit.Button(card.transform, keyX, keyTop + keyH + keyGap, keyW, keyH, words.AskNo, notNow, ts);
            return new JumpAsk(card, yes, no);
        }

        static int R(float v) => Mathf.RoundToInt(v);
    }
}
