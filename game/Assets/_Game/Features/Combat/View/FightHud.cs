using System.Text;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The fight's readout, a placeholder for the real HUD (a later card): your HP and shield bars at the top left (Mining's cargo bar is the third row), your salvage
    /// under them, and over the focused ship its name, shield and HP (docs/design/07-ui-controls.md → Fighting). Its own canvas, so removing the feature takes it away.</summary>
    public sealed class FightHud
    {
        /// <summary>The same x, width and row pitch as <c>MiningHud</c>: HP, shield, cargo.</summary>
        const int X = 6, W = 150, H = 16, HpY = 4, ShieldY = 21, SalvageY = 58;
        const int LabelW = 72, LabelBar = 10;

        readonly UiRoot root;
        readonly UiBar hp, shield;
        readonly PixelText salvageText, nameText;
        readonly RectTransform label;
        readonly UiBar labelShield, labelHp;
        string shownSalvage = "";

        FightHud(UiRoot root, UiBar hp, UiBar shield, PixelText salvageText, RectTransform label, PixelText nameText, UiBar labelShield, UiBar labelHp)
        {
            this.root = root; this.hp = hp; this.shield = shield; this.salvageText = salvageText; this.label = label; this.nameText = nameText;
            this.labelShield = labelShield; this.labelHp = labelHp;
        }

        public bool LabelShown => label.gameObject.activeSelf;

        public static FightHud Create(ViewContext view)
        {
            var root = UiRoot.Create("Fight HUD", 10);
            var hp = Kit.Bar(root.Art, X, HpY, W, H, BarKind.Hp, "HP");
            var shield = Kit.Bar(root.Art, X, ShieldY, W, H, BarKind.Shield, "SHIELD");
            var salvage = Kit.Text(root.Art, "", X + 2, SalvageY, Palette.Dim, 1, 0, true);
            var label = Kit.Rect("Target", root.Art, 0, 0, LabelW, 7 + 2 * LabelBar + 4);
            var name = Kit.Text(label, "", LabelW / 2f, 0, Palette.White, 1, .5f, true);
            var ls = Kit.Bar(label, 0, 10, LabelW, LabelBar, BarKind.Shield);
            var lh = Kit.Bar(label, 0, 10 + LabelBar + 1, LabelW, LabelBar, BarKind.Hp);
            label.gameObject.SetActive(false);
            return new FightHud(root, hp, shield, salvage, label, name, ls, lh);
        }

        public void Draw(in Fighter f, Stock salvage)
        {
            hp.Set(f.Hp, f.HpMax);
            shield.Set(f.Shield, f.ShieldMax);
            var text = Salvage(salvage);
            if (text != shownSalvage) { shownSalvage = text; salvageText.Text = text; }
        }

        string Salvage(Stock s)
        {
            if (s == null || s.Total == 0) return "";
            var sb = new StringBuilder("SALVAGE");
            for (int i = 0; i < s.Count; i++) if (s.AmountAt(i) > 0) sb.Append("  ").Append(s.IdAt(i)).Append(' ').Append(s.AmountAt(i));
            return sb.ToString();
        }

        /// <summary>Shows the label of a ship above <paramref name="above"/> (a point in the world, on the screen's up side of the ship).</summary>
        public void ShowLabel(string name, in Fighter f, Vector3 above, Camera camera)
        {
            var sp = camera.WorldToScreenPoint(above);
            if (sp.z <= 0f) { HideLabel(); return; }
            label.gameObject.SetActive(true);
            nameText.Text = name;
            labelShield.Set(f.Shield, f.ShieldMax, "");
            labelHp.Set(f.Hp, f.HpMax, "");
            label.anchoredPosition = new Vector2(Pixel.Round(sp.x / root.Scale - LabelW / 2f), -Pixel.Round((Screen.height - sp.y) / root.Scale - (7 + 2 * LabelBar + 4)));
        }

        public void HideLabel() => label.gameObject.SetActive(false);
    }
}
