using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Garage.View
{
    /// <summary>A press on a part of the dock's picture; <see cref="Do"/> gets where in <see cref="Picture"/> (0..1 from the top left; zero without one).</summary>
    sealed class GarageTap : MonoBehaviour, IPointerClickHandler
    {
        public Action<Vector2> Do;
        public RectTransform Picture;

        public void OnPointerClick(PointerEventData e)
        {
            if (!Picture) { Do?.Invoke(Vector2.zero); return; }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Picture, e.position, e.pressEventCamera, out var at)) return;
            var r = Picture.rect;
            Do?.Invoke(new Vector2((at.x - r.xMin) / r.width, (r.yMax - at.y) / r.height));
        }
    }

    /// <summary>The rack in the dock's room, filled by another feature (<see cref="HudSlots.Rack"/>: the paints): a press on a splash of the paint wall (the nearest one) shows it on the ship in the dock, the monitor over
    /// the rack says what it is, and a press on its key does the deed it names.</summary>
    public sealed partial class GarageScreen
    {
        /// <summary>The width of the rack monitor's canvas in its own units (it is nearly 2 : 1).</summary>
        const float RackUnits = 100f;
        readonly List<RackItem> items = new List<RackItem>();

        ScreenRack Rack => view.Hud.RackOf(GarageView.Screen);

        /// <summary>The things on the rack in their order (the tests read them).</summary>
        public IReadOnlyList<RackItem> OnRack => items;
        /// <summary>Where the press areas of the rack and of its monitor's key are, in the screen's units from the top left (zero without one).</summary>
        public Rect RackArea { get; private set; }
        public Rect RackKeyArea { get; private set; }
        Rect rackKey;   // the monitor's key in the picture (0..1 from the top left)

        void DressRack(string ship)
        {
            items.Clear();
            RackArea = RackKeyArea = rackKey = Rect.zero;
            if (dock == null || !dock.Alive) return;
            var rack = Rack;
            rack?.Items(ship, items);
            dock.Rack(items);
            if (rack == null) return;
            var canvas = dock.Monitor("paint", RackUnits);
            if (canvas)
            {
                Frame(canvas, canvas.sizeDelta.x, canvas.sizeDelta.y);
                var key = rack.Write(canvas, ship);
                if (key.width > 0f) rackKey = dock.Box(canvas, key);
            }
            dock.Layer();
        }

        /// <summary>The two press areas over the picture, made after the picture and under the GUI. Their boxes meet, so both ask <see cref="PressRack"/>.</summary>
        void RackPresses()
        {
            if (dock == null || !dock.Alive || Rack == null || items.Count == 0) return;
            RackArea = Area("Rack", dock.RackBox(), PressRack);
            if (rackKey.width <= 0f) return;
            float min = big ? view.Hud.TapMin : 0f, mx = Mathf.Max(4f, (min - rackKey.width * w) / 2f) / w, my = Mathf.Max(4f, (min - rackKey.height * h) / 2f) / h;   // a finger's margin
            var foot = Mathf.Min(my, 4f / h);   // the paint wall stands right under the monitor: the margin grows upward, a near miss over a splash never buys
            rackKey = Rect.MinMaxRect(rackKey.xMin - mx, rackKey.yMin - 2f * my + foot, rackKey.xMax + mx, rackKey.yMax + foot);
            RackKeyArea = Area("Rack key", rackKey, PressRack);
        }

        /// <summary>A press at a point of the picture (0..1 from the top left): a splash under it is always that one, never the key beside it (it spends lode); then the key; then the nearest splash.</summary>
        public void PressRack(Vector2 at)
        {
            var i = NearestSpot(at);
            if (i < 0) return;
            if (!dock.SpotBox(i).Contains(at) && rackKey.Contains(at)) Deed();
            else PickRack(i);
        }

        /// <summary>The box of splash <paramref name="i"/> in the picture (0..1 from the top left).</summary>
        public Rect SpotBoxAt(int i) => dock.SpotBox(i);

        /// <summary>On a phone too small to read the rack's monitor: what it says, in the place of the deal card while another thing is tried on the ship, with a key back to the deal card (it takes the thing off).</summary>
        void RackCard(ScreenRack rack, string ship, float x, float y, float width, float height)
        {
            var card = Kit.Card(root, x, y, width, height, 5, FrameStyle.Glass).rectTransform;
            float bw = Mathf.Max(KeyH, Kit.KeyWidth("Back", zf, KeyH)), scale = (width - bw - pad) / RackUnits;
            var canvas = Kit.Rect("Rack card", card, 0, 0, RackUnits, Mathf.Floor(height / scale));
            canvas.localScale = Vector3.one * scale;
            var key = rack.Write(canvas, ship);
            BackKey = Kit.Button(card, width - bw - pad, pad, Mathf.FloorToInt(bw), Mathf.FloorToInt(height - 2f * pad), "Back", () => { rack.Pick(ship, null, root); Build(); }, zf);
            if (key.width <= 0f) return;
            var press = Kit.Rect("Press", card, (key.xMin - 5f) * scale, (key.yMin - 5f) * scale, (key.width + 7f) * scale, (key.height + 10f) * scale).gameObject;
            press.AddComponent<Image>().color = Color.clear;
            press.AddComponent<GarageTap>().Do = _ => Deed();
        }

        /// <summary>The key back from the paint card to the deal card (null while the deal card is shown).</summary>
        public UiButton BackKey { get; private set; }

        Rect Area(string name, Rect box, Action<Vector2> press)
        {
            var r = Rect.MinMaxRect(Mathf.Max(0f, box.xMin * w), Mathf.Max(0f, box.yMin * h), Mathf.Min(w, box.xMax * w), Mathf.Min(h, box.yMax * h));
            if (r.width <= 0f || r.height <= 0f) return Rect.zero;
            var go = Kit.Rect(name, root, r.x, r.y, r.width, r.height).gameObject;
            go.AddComponent<Image>().color = Color.clear;
            var tap = go.AddComponent<GarageTap>();
            tap.Do = press; tap.Picture = (RectTransform)pictureFrame;
            return r;
        }

        /// <summary>The splash that is nearest to a point of the picture (0..1 from the top left).</summary>
        public int NearestSpot(Vector2 at)
        {
            int best = -1; var near = float.MaxValue;
            for (var i = 0; dock != null && i < dock.Spots.Count; i++)
            {
                var d = new Vector2((dock.Spots[i].x - at.x) * w, (dock.Spots[i].y - at.y) * h).sqrMagnitude;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        /// <summary>Where splash <paramref name="i"/> is on the screen, in its units (the tests press it).</summary>
        public Vector2 SpotAt(int i) => new Vector2(dock.Spots[i].x * w, dock.Spots[i].y * h);

        public void PickRack(int i)
        {
            if (i < 0 || i >= items.Count) return;
            Rack?.Pick(chosen, items[i].Id, root);
            Build();
        }

        public void Deed() => Rack?.Deed(chosen);
    }
}
