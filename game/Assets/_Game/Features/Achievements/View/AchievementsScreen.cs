using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Achievements.View
{
    /// <summary>A press on the wall's picture.</summary>
    sealed class TagPress : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData> Do;

        public void OnPointerClick(PointerEventData e) => Do?.Invoke(e);
    }

    /// <summary>The Achievements screen (docs/design/08-progress.md → Achievements; the user's pick "Shift tags", card #492): the wall of tags in 3D over the whole screen (<see cref="TagWall"/>), every achievement a place in the
    /// order of the data, and under it a panel about the one chosen (<see cref="AchievementLine"/>). It opens on the newest one earned since the last look, else on the one the player counted something for last. What was
    /// earned since then is hung up before the player's eyes. It only reads the Sim.</summary>
    public sealed class AchievementsScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        static string chosen;   // the achievement's id, kept while the screen is made again (the GUI changed size)

        ViewContext view;
        AchievementsView owner;
        RectTransform root;
        bool big, still;
        int w, h;
        Achievement[] all;
        AchievementKind[] kinds;
        Counter[] counters;
        TagWall wall;
        Transform picture;
        GameObject line;
        long shown;
        bool filled;

        /// <summary>The id of the achievement the panel tells about.</summary>
        public string Chosen => chosen;
        /// <summary>What the tests ask the wall about an achievement: where its place is in the picture (0..1 from the top left), whether its tag hangs there and is on its way, how large the names are written.</summary>
        public Rect BoxOf(string id) => wall == null ? Rect.zero : wall.Box(Index(id));
        public bool Hangs(string id) => wall != null && wall.Hangs(Index(id));
        public bool Falling(string id) => wall != null && wall.Falling(Index(id));
        public float NameSize => wall == null ? 0f : wall.NameSize;
        public bool Moving => wall != null && wall.Moving;
        /// <summary>The panel under the wall.</summary>
        public Transform Line => line ? line.transform : null;

        internal void Init(AchievementsView from, ViewContext v, bool isBig)
        {
            owner = from; view = v; big = isBig;
            root = (RectTransform)transform;
            Backdrop.Show(root, MenuPattern.Honeycomb);
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            all = ToArray(v.Data.Get(Achievement.Topic()));
            kinds = ToArray(v.Data.Get(AchievementKind.Topic()));
            counters = ToArray(v.Data.Get(Counter.Topic()));
            MakeWall();
            var now = Now;
            var fresh = owner.Fresh;
            if (v.Hud.Opening || Index(chosen) < 0) chosen = all[fresh.Count > 0 ? fresh[fresh.Count - 1] : First(now)].Id;
            Fill(now, fresh);
            if (v.Hud.Opening) wall?.SwingAll();
        }

        static T[] ToArray<T>(IReadOnlyList<T> items)
        {
            var a = new T[items.Count];
            for (var i = 0; i < a.Length; i++) a[i] = items[i];
            return a;
        }

        int Index(string id) => Array.FindIndex(all, a => a.Id == id);

        Achieved Now => view.Driver.Sim.World.Find<Achieved>() is { } store && store.Has(view.Player) ? store.Get(view.Player) : default;

        int CountOf(in Achieved a, Achievement x)
        {
            if (a.Counts == null) return 0;
            for (var i = 0; i < counters.Length; i++) if (counters[i].Id == x.Counter) return a.Counts[i];
            return 0;
        }

        static bool Has(in Achieved a, int i) => a.Got != null && a.Got[i];

        /// <summary>The one not earned yet that belongs to the number counted last, else the last one earned, else the first.</summary>
        int First(in Achieved a)
        {
            if (a.Counts != null && a.Touched >= 0 && a.Touched < counters.Length)
                for (var i = 0; i < all.Length; i++) if (all[i].Counter == counters[a.Touched].Id && !Has(a, i)) return i;
            return a.Counts != null && a.Last >= 0 && a.Last < all.Length ? a.Last : 0;
        }

        /// <summary>Everything the screen shows, in one number.</summary>
        long Key()
        {
            var a = Now;
            if (a.Counts == null) return 0;
            long key = a.Total;
            foreach (var c in a.Counts) key = key * 31 + c;
            foreach (var f in a.Full) key = key * 2 + (f ? 1 : 0);
            return key;
        }

        public void Refresh()
        {
            if (Key() == shown) return;
            Fill(Now, null);
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>One frame of the wall. Tests call it too (Unity runs no Update in edit mode).</summary>
        public void Tick(float dt)
        {
            if (wall == null) return;
            if (still) wall.Draw(); else wall.Frame(dt);
            if (owner.Fresh.Count > 0 && !wall.AnyFalling) owner.Fresh.Clear();   // now they were seen (not sooner: the frame may make the screen twice while it opens)
        }

        /// <summary>Shows the screen as a picture, a scenario or another screen wants it: the id of an achievement, or of a whole kind ("all-mining": its first one still to earn). <paramref name="seconds"/> from 0 on holds the
        /// wall at that second.</summary>
        public void Pose(float seconds, string tab)
        {
            var i = tab == null ? -1 : Index(tab);
            if (i < 0 && tab != null)
            {
                var a = Now;
                foreach (var k in kinds)
                {
                    if (AchievementsFeature.All(k.Id) != tab) continue;
                    i = Array.FindIndex(all, x => x.Kind == k.Id && !Has(a, Index(x.Id)));
                    if (i < 0) i = Array.FindIndex(all, x => x.Kind == k.Id);
                }
            }
            if (i >= 0) Choose(i);
            still = seconds >= 0f;
            if (still) wall?.Set(seconds);
            wall?.Draw(true);
        }

        /// <summary>Puts every achievement on its place (one earned a moment ago is hung up), and the panel under them.</summary>
        void Fill(in Achieved now, List<int> fresh)
        {
            var first = !filled;
            filled = true;
            shown = Key();
            if (wall != null)
            {
                for (var i = 0; i < all.Length; i++)
                {
                    var kind = Array.FindIndex(kinds, k => k.Id == all[i].Kind);
                    var got = Has(now, i);
                    var isNew = got && (first ? fresh != null && fresh.Contains(i) : !hung[i]);
                    hung[i] = got;
                    wall.Put(i, new TagFace(all[i].Icon, all[i].Name, Palette.Hex(kinds[kind].Color), Mathf.Clamp01(CountOf(now, all[i]) / (float)all[i].Goal), got, now.Full != null && now.Full[kind]), isNew);
                }
                wall.Sign(now.Total + " / " + all.Length);
            }
            Tell(now);
        }

        bool[] hung;

        void Choose(int i)
        {
            chosen = all[i].Id;
            Tell(Now);
        }

        void Tell(in Achieved now)
        {
            var i = Index(chosen);
            wall?.Mark(i);
            if (line) Scrap.OffAndKill(line);
            line = Kit.Rect("Panel", root, 0, 0, w, h).gameObject;
            var a = all[i];
            var kind = Array.FindIndex(kinds, k => k.Id == a.Kind);
            var said = new AchievementLine.Said { Of = a, Kind = kinds[kind], Have = CountOf(now, a), Earned = Has(now, i), KindFull = now.Full != null && now.Full[kind] };
            for (var k = 0; k < all.Length; k++) if (all[k].Kind == a.Kind) { said.KindOf++; if (Has(now, k)) said.KindDone++; }
            var wide = Mathf.Min(w, big ? 1100 : 900);
            AchievementLine.Draw(line.transform, view, said, Mathf.Floor((w - wide) / 2f), h - AchievementLine.High(big), wide, big);
        }

        // ---- the wall's picture

        void MakeWall()
        {
            hung = new bool[all.Length];
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            if (lastOwner == null && lastWall != null) lastWall.Dispose();   // a screen thrown away without OnDestroy (edit mode): its picture's layer is free again
            lastWall = null;
            var fit = Mathf.Min(scale, ShipPicture.MaxSide / (float)Mathf.Max(w, h));   // both sides shrink alike, or the picture is stretched
            wall = TagWall.Make(view, Mathf.RoundToInt(w * fit), Mathf.RoundToInt(h * fit), (AchievementLine.High(big) + (big ? 8f : 10f)) / Mathf.Max(1f, h), w, Array.ConvertAll(all, a => a.Name));
            if (wall == null) return;
            var image = Kit.Rect("Tags picture", root, 0, 0, w, h).gameObject.AddComponent<RawImage>();
            image.texture = wall.Texture;
            image.raycastTarget = true;
            image.gameObject.AddComponent<TagPress>().Do = Pressed;
            picture = image.transform;
            lastWall = wall; lastOwner = this;
        }

        void Pressed(PointerEventData e)
        {
            var rect = (RectTransform)picture;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local)) return;
            var r = rect.rect;
            PressAt((local.x - r.xMin) / r.width, (r.yMax - local.y) / r.height);
        }

        /// <summary>A press at (x, y) of the wall's picture (0..1 from the top left): the place under it is chosen, and its tag swings.</summary>
        public void PressAt(float x, float y)
        {
            var i = wall == null ? -1 : wall.Hit(x, y);
            if (i < 0) return;
            Choose(i);
            wall.Swing(i);
        }

        void OnDestroy()
        {
            wall?.Dispose();
            if (lastOwner == this) { lastWall = null; lastOwner = null; }
        }

        static TagWall lastWall;
        static AchievementsScreen lastOwner;
    }
}
