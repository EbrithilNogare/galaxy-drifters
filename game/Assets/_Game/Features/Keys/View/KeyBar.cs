using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Keys.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Keys.View
{
    /// <summary>The row of hexagons at the bottom middle, one for each key the pilot owns something for, and the small lock beside it (the user's pick "a", card #528). With the lock open a key is dragged to another place and the others
    /// make room; with it shut the order stays. The row ends before what stands at the bottom right: it moves left, and its keys get smaller, but never too small for a finger.</summary>
    public sealed class KeyBar
    {
        const float SlideSpeed = 14f;   // places a second a key moves aside

        readonly UiRoot root;
        readonly Action<FightKey> press;
        readonly Action<FightKey, int> move;
        readonly List<BarKey> keys = new List<BarKey>();
        long shown = -1;
        int high, wide, gap;
        float left, top;
        BarKey held;
        int place;   // where the held key goes, counted without it

        /// <summary>The hexagons shown, from the left (a list and not its interface: it is walked every frame).</summary>
        public List<BarKey> Keys => keys;
        public UiButton Lock { get; private set; }
        /// <summary>The keys can be moved and none fires.</summary>
        public bool Open { get; private set; }
        /// <summary>The key in hand, or null.</summary>
        public BarKey Held => held;
        /// <summary>The row with its lock, in the screen's units from the top left, and how much of the bottom it takes with its gap (0: no row).</summary>
        public Rect Box { get; private set; }
        public float High { get; private set; }

        public KeyBar(UiRoot root, Action<FightKey> press, Action<FightKey, int> move)
        {
            this.root = root; this.press = press; this.move = move;
            root.Resized += () => shown = -1;
        }

        /// <summary>Shows these keys in this order, <paramref name="lift"/> units over the bottom; made again only when something of it changed.</summary>
        public void Show(List<FightKey> now, HudSlots hud, float lift)
        {
            var end = CornerSpot.Left(hud, root);
            long key = (long)lift * 31 + end;
            foreach (var k in now) key = key * 31 + k.Number + 1;
            key = (key * 2 + (Open ? 1 : 0)) & long.MaxValue;
            if (key != shown) { shown = key; Build(now, hud.TapMin, end, lift); }
            Slide();
        }

        void Build(List<FightKey> now, int tapMin, int end, float lift)
        {
            held = null;
            foreach (var k in keys) Scrap.OffAndKill(k.Frame.gameObject);
            keys.Clear();
            if (Lock) Scrap.OffAndKill(Lock.gameObject);
            Lock = null; Box = default; High = 0f;
            if (now.Count == 0) { Open = false; return; }
            var big = root.Big;
            int least = big ? tapMin : 40, side = big ? 40 : 24, tab = big ? 0 : BarKey.Tab, foot = big ? 14 : 12;
            gap = big ? 7 : 6;
            for (high = big ? 76 : 62; high > least && Long(now.Count, side) > end - 2 * 8; high -= 2) { }
            wide = Mathf.CeilToInt(Frames.HexWidth(high));
            var all = Long(now.Count, side);
            left = Mathf.Round(Mathf.Max(8f, Mathf.Min((root.Width - all) / 2f, end - 8 - all)));
            top = root.Height - foot - lift - high;
            for (var i = 0; i < now.Count; i++) keys.Add(BarKey.Make(this, root.Art, now[i], i, At(i), high, wide, press));
            var step = wide + gap;
            Lock = Kit.Button(root.Art, left + now.Count * step + 2, top + (high - side) / 2f, side, side, null, () => { Open = !Open; }, 1f, Open ? "Unlock" : "Lock", big ? 1f : .66f);
            Lock.name = "Keys lock";
            Lock.SetDocked(Open);
            if (side < tapMin && big) Lock.GetComponent<UnityEngine.UI.Image>().raycastPadding = Vector4.one * ((side - tapMin) / 2f);   // small to the eye, a finger wide to the touch
            Box = new Rect(left, top - tab, all, high + tab);
            High = high + tab + foot;
        }

        int Long(int count, int side) => count * (Mathf.CeilToInt(Frames.HexWidth(high)) + gap) + 2 + side;

        /// <summary>The middle of a place of the row.</summary>
        Vector2 At(int i) => new Vector2(left + i * (wide + gap) + wide / 2f, top + high / 2f);

        // ---- moving a key

        /// <summary>Takes a key in hand; only with the lock open.</summary>
        public bool Grab(BarKey key)
        {
            if (!Open || held || !keys.Contains(key)) return false;
            held = key; place = keys.IndexOf(key);
            key.Lift(true);
            return true;
        }

        /// <summary>The key in hand is over <paramref name="x"/> (units from the left): the others make room there.</summary>
        public void Drag(float x)
        {
            if (!held) return;
            x = Mathf.Clamp(x, At(0).x, At(keys.Count - 1).x);
            place = Mathf.Clamp(Mathf.RoundToInt((x - At(0).x) / (wide + gap)), 0, keys.Count - 1);
            held.Put(new Vector2(x, At(0).y - high * .2f));
            Slide();
        }

        /// <summary>Lets go: the key stays where it is now, and the Sim is told.</summary>
        public void Drop()
        {
            if (!held) return;
            var key = held;
            held = null;
            key.Lift(false);
            if (keys.IndexOf(key) != place)
            {
                keys.Remove(key); keys.Insert(place, key);
                move(key.Key, place);
            }
            Slide();
        }

        /// <summary>Every key that is not in hand goes toward its place.</summary>
        void Slide()
        {
            var by = Application.isPlaying ? Time.unscaledDeltaTime * SlideSpeed * (wide + gap) : float.MaxValue;
            for (int i = 0, n = 0; i < keys.Count; i++)
            {
                if (keys[i] == held) continue;
                var at = held && n >= place ? n + 1 : n;
                n++;
                keys[i].Put(Vector2.MoveTowards(keys[i].At, At(at), by));
                keys[i].Number(at + 1);
            }
            if (held) held.Number(place + 1);
        }
    }
}
