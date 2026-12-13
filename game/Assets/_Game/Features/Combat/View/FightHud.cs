using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Over the focused ship: its name, shield and HP (docs/design/07-ui-controls.md → Fighting). Your own HP, shield and salvage are on the HUD (Features/Hud): CombatView puts
    /// them on <c>ViewContext.Hud</c>. Its own canvas, so removing the feature takes it away.</summary>
    public sealed class FightHud
    {
        const int LabelW = 72, LabelBar = 10;

        readonly UiRoot root;
        readonly UiText nameText;
        readonly RectTransform label;
        readonly UiBar labelShield, labelHp;

        FightHud(UiRoot root, RectTransform label, UiText nameText, UiBar labelShield, UiBar labelHp)
        {
            this.root = root; this.label = label; this.nameText = nameText;
            this.labelShield = labelShield; this.labelHp = labelHp;
        }

        public bool LabelShown => label.gameObject.activeSelf;

        public static FightHud Create(ViewContext view)
        {
            var root = UiRoot.Create("Fight HUD", 10);
            var label = Kit.Rect("Target", root.Art, 0, 0, LabelW, 7 + 2 * LabelBar + 4);
            var name = Kit.Text(label, "", LabelW / 2f, 0, Palette.White, 1, .5f, TextLook.Rim);
            var ls = Kit.Bar(label, 0, 10, LabelW, LabelBar, BarKind.Shield);
            var lh = Kit.Bar(label, 0, 10 + LabelBar + 1, LabelW, LabelBar, BarKind.Hp);
            label.gameObject.SetActive(false);
            return new FightHud(root, label, name, ls, lh);
        }

        /// <summary>Shows the label of a ship above <paramref name="above"/> (a point in the world, on the screen's up side of the ship).</summary>
        public void ShowLabel(string name, Color32 color, in Fighter f, Vector3 above, Camera camera)
        {
            var sp = camera.WorldToScreenPoint(above);
            if (sp.z <= 0f) { HideLabel(); return; }
            label.gameObject.SetActive(true);
            nameText.Text = name;
            nameText.Color = color;
            labelShield.Set(f.Shield, f.ShieldMax, "");
            labelHp.Set(f.Hp, f.HpMax, "");
            label.anchoredPosition = new Vector2(Pixel.Round(sp.x / root.Scale - LabelW / 2f), -Pixel.Round((Screen.height - sp.y) / root.Scale - (7 + 2 * LabelBar + 4)));
        }

        public void HideLabel() => label.gameObject.SetActive(false);
    }
}
