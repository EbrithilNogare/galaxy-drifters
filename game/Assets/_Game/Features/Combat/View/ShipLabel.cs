using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Combat.View
{
    /// <summary>The sizes of a ship's label and marker in GUI units: on a phone (<see cref="UiRoot.Big"/>) the name is as large as the HUD's words (docs/design-system.md: 1.6) and the rest grows with it.</summary>
    public readonly struct MarkLook
    {
        public readonly int Arm, Line, BarW, BarH, Gap;
        public readonly float Name, Tag;
        public MarkLook(bool big)
        {
            Arm = big ? 12 : 7; Line = big ? 2 : 1; BarW = big ? 84 : 44; BarH = big ? 5 : 3; Gap = big ? 3 : 2;
            Name = big ? 1.6f : .85f; Tag = big ? 1.2f : .7f;
        }
        public float TagY => UiFont.Cap * Name + Gap;
        public float BarsY => TagY + UiFont.Cap * Tag + Gap + 1;
        public float Height(bool bars) => bars ? BarsY + 2 * BarH + Gap + 1 : TagY + UiFont.Cap * Tag + 1;
        /// <summary>The space between a ship's brackets (or its edge) and the foot of its label, in units.</summary>
        public float Pad => Gap + 3;
    }

    /// <summary>The label over one NPC ship, drawn in the world (docs/design/07-ui-controls.md → Fighting): a small world-space canvas that <see cref="ShipMarks"/> puts, every frame, above the ship, turned to the camera and scaled so it keeps one size on the screen.
    /// Its name and its tag (PASSIVE, HOSTILE, IN COMBAT) in the colour of who the ship is; on the ship that is focused also two thin bars, the shield over HP. The engine moves it with the camera like any model, so it does not shimmer.</summary>
    public sealed class ShipLabel
    {
        /// <summary>The empty part of a bar: pale over the dark of space (the round 3 mockup's track), so a bar half gone shows how much is gone.</summary>
        public static Color32 Track => new Color32(255, 255, 255, 36);
        const float Width = 200f;

        readonly GameObject go;
        readonly RectTransform root;
        readonly UiText nameText, tagText;
        readonly GameObject barsHolder;
        readonly Image shield, hp;
        readonly MarkLook look;
        float shownHp = -2f, shownShield = -2f;
        bool bars;
        Color32 shownColor;

        /// <summary>The frame this label was last asked for: one not asked for this frame is gone.</summary>
        public int Stamp;

        public bool Active => go.activeSelf;
        public bool BarsShown => bars;
        public string Name => nameText.Text;
        public string Tag => tagText.Text;
        public UiText NameText => nameText;
        public Vector3 Position => go.transform.position;
        public Transform Transform => go.transform;
        public float BarHeight => hp.rectTransform.sizeDelta.y;

        public ShipLabel(Transform parent, int id, MarkLook look)
        {
            this.look = look;
            go = new GameObject("Label " + id, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root = (RectTransform)go.transform;
            root.pivot = new Vector2(.5f, 0f);   // the foot of the label is its anchor
            nameText = Kit.Text(root, "", Width / 2f, 0, Palette.White, look.Name, .5f, TextLook.Rim);
            tagText = Kit.Text(root, "", Width / 2f, look.TagY, Palette.White, look.Tag, .5f, TextLook.Rim);
            barsHolder = Kit.Rect("Bars", root, 0, look.BarsY, Width, 2 * look.BarH + look.Gap).gameObject;
            float x = (Width - look.BarW) / 2f;
            shield = Bar(x, 0, Palette.Of(BarKind.Shield));
            hp = Bar(x, look.BarH + look.Gap, Palette.Of(BarKind.Hp));
            SetBars(false);
        }

        Image Bar(float x, float y, Color32 colour)
        {
            var track = Kit.Rect("Track", barsHolder.transform, x, y, look.BarW, look.BarH).gameObject.AddComponent<Image>();
            track.color = Track; track.raycastTarget = false;
            var fill = Kit.Rect("Fill", track.transform, 0, 0, look.BarW, look.BarH).gameObject.AddComponent<Image>();
            fill.color = colour; fill.raycastTarget = false;
            return fill;
        }

        void SetBars(bool on)
        {
            bars = on;
            barsHolder.SetActive(on);
            root.sizeDelta = new Vector2(Width, look.Height(on));
            shownHp = shownShield = -2f;
        }

        /// <summary>The words, their colour and the bars: <paramref name="hpShare"/> below 0 hides the bars (a ship that is not focused).</summary>
        public void Set(string name, string tag, Color32 color, float hpShare, float shieldShare)
        {
            nameText.Text = name; tagText.Text = tag;
            if (!color.Equals(shownColor)) { shownColor = color; nameText.Color = color; tagText.Color = color; }
            var on = hpShare >= 0f;
            if (on != bars) SetBars(on);
            if (!on) return;
            Fill(hp, hpShare, ref shownHp);
            Fill(shield, shieldShare, ref shownShield);
        }

        void Fill(Image fill, float share, ref float shown)
        {
            if (Mathf.Abs(share - shown) < .01f && !(share == 0f && shown != 0f)) return;
            shown = share;
            fill.rectTransform.sizeDelta = new Vector2(look.BarW * share, look.BarH);
        }

        public void Place(Vector3 at, Quaternion facing, float unit)
        {
            go.transform.SetPositionAndRotation(at, facing);
            go.transform.localScale = new Vector3(unit, unit, unit);
        }

        public void Show(bool on) { if (go.activeSelf != on) go.SetActive(on); }

        public void Destroy() { if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); }
    }
}
