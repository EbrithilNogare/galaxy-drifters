using System;
using System.Collections.Generic;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Core.View
{
    /// <summary>The sizes of a ship's label and marker in GUI units: on a phone (<see cref="UiScale"/>'s big mode) the name is as large as the HUD's words (docs/design-system.md: 1.6) and the rest grows with it.
    /// A quiet look is the friendly pilots': smaller words and thinner bars, so the traffic of a system reads as a crowd and not as a list of targets.</summary>
    public readonly struct MarkLook
    {
        public readonly int Arm, Line, BarW, BarH, Gap, Side;
        public readonly float Name, Tag;
        public readonly bool Quiet;
        public MarkLook(bool big, bool quiet = false)
        {
            Quiet = quiet;
            Arm = big ? 12 : 7; Line = big ? 2 : 1; Gap = big ? 3 : 2;
            BarW = quiet ? (big ? 56 : 36) : (big ? 84 : 44); BarH = quiet ? (big ? 3 : 2) : (big ? 5 : 3);
            Name = quiet ? (big ? 1f : .7f) : (big ? 1.6f : .85f); Tag = big ? 1.2f : .7f;
            Side = big ? 16 : 11;   // the rank badge's square
        }
        /// <summary>The space between a ship's brackets (or its edge) and the foot of its label, in units.</summary>
        public float Pad => Gap + 3;
    }

    /// <summary>What a ship's label says: the words and colour, the rank or level in front of the name, whether the bars show (and how full), and a blinking alert mark beside the name.
    /// Every feature that writes over a ship fills one (Combat for the ships that fight, Sol for the friendly pilots) and hands it to <see cref="ShipLabels"/>.</summary>
    public struct LabelInfo
    {
        public string Name, Tag;
        public Color32 Color;
        /// <summary>The bars of the focused ship (<see cref="Hp"/> and <see cref="Shield"/> are shares, 0 to 1; a shield below 0: the ship has none, no bar for it).</summary>
        public bool Bars;
        public float Hp, Shield;
        /// <summary>The bar under HP is silk, not a shield: drawn in this colour (alpha 0: a shield).</summary>
        public Color32 Silk;
        /// <summary>The rank of a level, as the HUD's badge shows it (null: the game has no ranks, the level's number shows) and the level it is asked for (0: no level, nothing in front of the name).</summary>
        public Func<int, RankMark?> RankOf;
        public int Level;
        /// <summary>The alert mark's opacity (0: none; the caller blinks it) and its colour.</summary>
        public float Alert;
        public Color32 AlertColor;
        /// <summary>The friendly pilots' smaller look (<see cref="MarkLook"/>).</summary>
        public bool Quiet;
        /// <summary>The label hangs under the thing instead of standing over it (Mining's HOLD FULL under the ship).</summary>
        public bool Below;
    }

    /// <summary>The label over one ship, drawn in the world (docs/design/07-ui-controls.md → Fighting): a small world-space canvas that <see cref="ShipLabels"/> puts, every frame, above the ship, turned to the camera and scaled so it keeps one size on the screen.
    /// From the top: the name (in the colour of who the ship is, with the rank's star or the level in front of it and the alert mark beside it), its tag (HOSTILE, IN COMBAT) when it has one, and, on the ship that is focused, two thin bars, HP first and the shield under it (the order of the HUD's status panel; this is the one place that says it for every label).
    /// The engine moves it with the camera like any model, so it does not shimmer.</summary>
    public sealed partial class ShipLabel
    {
        /// <summary>The empty part of a bar: pale over the dark of space (the round 3 mockup's track), so a bar half gone shows how much is gone.</summary>
        public static Color32 Track => new Color32(255, 255, 255, 36);
        const float Width = 200f, StarHeight = 18f, StepIcon = 3f;   // the badge's star is made for 18 units of a 11-unit square (the HUD's own badge is 58), a step star is 3 units at least

        readonly GameObject go;
        readonly RectTransform root, bars;
        readonly UiText nameText, tagText;
        readonly Image shield, hp;
        readonly MarkLook look;
        UiText level;
        RectTransform badge;
        RankStar star;
        RectTransform pill;
        CanvasGroup pillBlink;
        float shownHp = -2f, shownShield = -2f;
        int leadKey = int.MinValue;
        bool shieldless, below, barsOn, hasTag, ranked, leveled, alertOn, dirty = true;
        object nameRef, tagRef;
        Color32 shownColor;

        /// <summary>The frame this label was last asked for: one not asked for this frame is gone.</summary>
        public int Stamp;

        public bool Active => go.activeSelf;
        public bool BarsShown => barsOn;
        public string Name => nameText.Text;
        public string Tag => tagText.Text;
        public UiText NameText => nameText;
        public Vector3 Position => go.transform.position;
        public Transform Transform => go.transform;
        public float BarHeight => hp.rectTransform.sizeDelta.y;
        /// <summary>The two bars with their tracks (the tests read which stands above).</summary>
        public RectTransform HpBar => (RectTransform)hp.transform.parent;
        public RectTransform ShieldBar => (RectTransform)shield.transform.parent;
        /// <summary>The star in front of the name (null when the level's number shows instead, or nothing) and whether the level's number shows.</summary>
        public RankStar Badge => ranked ? star : null;
        public bool LevelShown => leveled;
        public string LevelText => leveled ? level.Text : null;
        /// <summary>Whether the alert mark shows, and how much of each bar is filled (-1: the bars are hidden).</summary>
        public bool AlertShown => alertOn;
        public float HpShare => barsOn ? Mathf.Clamp01(shownHp) : -1f;
        public float ShieldShare => barsOn && !shieldless ? Mathf.Clamp01(shownShield) : -1f;

        static readonly List<ShipLabel> live = new List<ShipLabel>();   // every label there is, whichever feature owns it
        float wide;

        /// <summary>Where <paramref name="at"/> is seen, in half screen heights from the middle of the picture: for telling whether things in the world cover each other (nothing is placed on a screen by it).</summary>
        public static Vector2 Seen(Camera cam, Vector3 at)
        {
            var p = cam.transform.InverseTransformPoint(at);
            var half = cam.orthographic ? cam.orthographicSize : p.z * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            return new Vector2(p.x, p.y) / Mathf.Max(.001f, half);
        }

        /// <summary>Whether any label that shows now stands where <paramref name="box"/> is (in <see cref="Seen"/>'s measure): what else is written by a ship keeps clear of them.</summary>
        public static bool Overlaps(Camera cam, Rect box)
        {
            for (var i = live.Count - 1; i >= 0; i--)
            {
                var l = live[i];
                if (!l.go) { live.RemoveAt(i); continue; }   // its scene is gone
                if (l.go.activeInHierarchy && l.Box(cam).Overlaps(box)) return true;
            }
            return false;
        }

        /// <summary>The part of the picture the words and bars cover, in <see cref="Seen"/>'s measure.</summary>
        public Rect Box(Camera cam) => Box(cam, root.position, root.rotation, root.lossyScale.x, below);

        /// <summary>The same if it stood at that place, or hung from it (<paramref name="under"/>).</summary>
        internal Rect Box(Camera cam, Vector3 at, Quaternion facing, float unit, bool under)
        {
            float h = root.sizeDelta.y, y = under ? -h : 0f;
            var a = Seen(cam, at + facing * new Vector3(-wide / 2f, y, 0f) * unit);
            var b = Seen(cam, at + facing * new Vector3(wide / 2f, y + h, 0f) * unit);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        public ShipLabel(Transform parent, int id, MarkLook look)
        {
            live.Add(this);
            this.look = look;
            go = new GameObject("Label " + id, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root = (RectTransform)go.transform;
            root.pivot = new Vector2(.5f, 0f);   // the foot of the label is its anchor
            room = go.AddComponent<CanvasGroup>();
            room.blocksRaycasts = false; room.interactable = false;
            nameText = Kit.Text(root, "", 0, 0, Palette.White, look.Name, 0f, TextLook.Rim);
            tagText = Kit.Text(root, "", Width / 2f, 0, Palette.White, look.Tag, .5f, TextLook.Rim);
            tagText.gameObject.SetActive(false);
            bars = Kit.Rect("Bars", root, 0, 0, Width, 2 * look.BarH + look.Gap);
            float x = (Width - look.BarW) / 2f;
            hp = Bar(x, 0, Palette.Of(BarKind.Hp));
            shield = Bar(x, look.BarH + look.Gap, Palette.Of(BarKind.Shield));
            bars.gameObject.SetActive(false);
            Layout();
        }

        Image Bar(float x, float y, Color32 colour)
        {
            var track = Kit.Rect("Track", bars, x, y, look.BarW, look.BarH).gameObject.AddComponent<Image>();
            track.color = Track; track.raycastTarget = false;
            var fill = Kit.Rect("Fill", track.transform, 0, 0, look.BarW, look.BarH).gameObject.AddComponent<Image>();
            fill.color = colour; fill.raycastTarget = false;
            return fill;
        }

        /// <summary>The words, their colour, the rank or level, the bars and the alert mark; the layout is made again only when something it depends on changes.</summary>
        public void Set(in LabelInfo i)
        {
            if (!ReferenceEquals(i.Name, nameRef)) { nameRef = i.Name; nameText.Written = i.Quiet; nameText.Text = i.Name ?? ""; dirty = true; }
            if (!ReferenceEquals(i.Tag, tagRef))
            {
                tagRef = i.Tag; tagText.Text = i.Tag ?? "";
                hasTag = !string.IsNullOrEmpty(i.Tag);
                tagText.gameObject.SetActive(hasTag);
                dirty = true;
            }
            if (!i.Color.Equals(shownColor)) { shownColor = i.Color; nameText.Color = i.Color; tagText.Color = i.Color; }
            var key = i.RankOf != null ? -i.Level - 1 : i.Level;
            if (key != leadKey) { leadKey = key; Lead(i); dirty = true; }
            if (i.Bars != barsOn) { barsOn = i.Bars; bars.gameObject.SetActive(barsOn); shownHp = shownShield = -2f; dirty = true; }
            if (barsOn && i.Shield < 0f != shieldless)
            {
                shieldless = i.Shield < 0f; shownShield = -2f; dirty = true;
                shield.transform.parent.gameObject.SetActive(!shieldless);
            }
            if (barsOn) shield.color = i.Silk.a > 0 ? i.Silk : Palette.Of(BarKind.Shield);
            if (barsOn) { Fill(hp, i.Hp, ref shownHp); if (!shieldless) Fill(shield, i.Shield, ref shownShield); }
            var alert = i.Alert > 0f;
            if (alert && !pill) { MakePill(i.AlertColor); dirty = true; }
            if (alert != alertOn) { alertOn = alert; if (pill) pill.gameObject.SetActive(alert); }
            if (alert) pillBlink.alpha = i.Alert;
            if (dirty) Layout();
        }

        /// <summary>It hangs under its anchor instead of standing on it.</summary>
        internal void Hang(bool under)
        {
            if (under == below) return;
            below = under;
            root.pivot = new Vector2(.5f, below ? 1f : 0f);
        }

        /// <summary>It hangs under its ship because a panel of the HUD is where it would stand (<see cref="ShipLabels"/> decides).</summary>
        public bool Under { get; internal set; }

        /// <summary>What stands in front of the name: the rank's star, else the level's number, else nothing.</summary>
        void Lead(in LabelInfo i)
        {
            var rank = i.RankOf?.Invoke(i.Level);
            ranked = rank.HasValue;
            leveled = !ranked && i.Level > 0;
            if (ranked)
            {
                if (star == null)
                {
                    var k = look.Side / 11f;
                    badge = Kit.Rect("Rank", root, 0, 0, look.Side, look.Side);
                    star = RankStar.Build(badge, look.Side / 2f, look.Side / 2f, StarHeight * k, StepIcon * k, .09f);
                }
                rank.Value.Draw(star);
            }
            else if (leveled)
            {
                if (!level) level = Kit.Text(root, "", 0, 0, Palette.Dim, look.Name, 0f, TextLook.Rim);
                level.Text = "L" + i.Level;
            }
            if (badge) badge.gameObject.SetActive(ranked);
            if (level) level.gameObject.SetActive(leveled);
        }

        void MakePill(Color32 color)
        {
            var image = Kit.Banner(root, "!", 0f, 0f, color, look.Name >= 1.5f ? 4 : 3);   // the three seconds of warning count only when it is seen from the far zoom: about twice as tall as the name
            pill = image.rectTransform;
            pillBlink = image.gameObject.AddComponent<CanvasGroup>();
            pillBlink.blocksRaycasts = false; pillBlink.interactable = false;
            pill.gameObject.SetActive(false);
        }

        /// <summary>Every part in its place for the words and the parts that show now, and the label as high as they are.</summary>
        void Layout()
        {
            dirty = false;
            float cap = UiFont.Cap * look.Name;
            float lead = ranked ? look.Side : leveled ? level.Width : 0f;
            float gap = lead > 0f ? look.Gap : 0f;
            float rowW = lead + gap + nameText.Width, rowH = ranked ? Mathf.Max(cap, look.Side) : cap;
            float left = (Width - rowW) / 2f, inset = (rowH - cap) / 2f;
            if (ranked) badge.anchoredPosition = new Vector2(left, -(rowH - look.Side) / 2f);
            else if (leveled) level.MoveTo(left, inset);
            nameText.MoveTo(left + lead + gap, inset);
            float y = rowH;
            if (hasTag) { tagText.MoveTo(Width / 2f, y + look.Gap); y += look.Gap + UiFont.Cap * look.Tag; }
            float barsY = y + look.Gap + 1;
            bars.anchoredPosition = new Vector2(0f, -barsY);
            if (pill) pill.anchoredPosition = new Vector2(left + rowW + look.Gap, -(rowH - pill.sizeDelta.y) / 2f);   // beside the name, as tall as it needs: it does not move the name
            root.sizeDelta = new Vector2(Width, barsOn ? barsY + (shieldless ? look.BarH : 2 * look.BarH + look.Gap) + 1 : y + 1);
            wide = Mathf.Max(rowW, hasTag ? tagText.Width : 0f, barsOn ? look.BarW : 0f);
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

        public void Destroy() { live.Remove(this); Scrap.Kill(go); }
    }
}
