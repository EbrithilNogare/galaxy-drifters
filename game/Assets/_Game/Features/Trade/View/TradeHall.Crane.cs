using System;
using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Trade.View
{
    /// <summary>What moves in the hall: every platform hangs from a pivot where its cables meet the crane, with its goods, plate and lamps, and sways about it a little, each on its own phase; a bought module's platform is
    /// pulled up out of the picture and comes down again (<see cref="Fetch"/>); the planet turns very slowly round the line to the camera.</summary>
    sealed partial class TradeHall
    {
        /// <summary>The height of the cables' upper end over the front row's decks (metres); the sway in degrees across, in depth and round the cables, and its slowest period (seconds); the planet's turn (degrees a second)
        /// and how much of its colours' light it keeps, so the goods stay the brightest; pictures a second while nothing but these moves.</summary>
        const float CableTop = 78f, SwayAcross = .34f, SwayDeep = .2f, SwayTwist = .7f, SwayPeriod = 6.5f, PlanetTurn = .2f, PlanetLight = .8f, SwayFps = 20f;
        /// <summary>A bought platform's way: up, out of sight, down (seconds).</summary>
        const float UpSeconds = 1.1f, AwaySeconds = .5f, DownSeconds = 1.5f;

        readonly Transform[] pivots = new Transform[Slots];
        readonly Vector3[] hung = new Vector3[Slots];
        readonly float[] trip = new float[Slots], high = new float[Slots];
        readonly Action[] later = new Action[Slots];
        readonly List<Material> planetPaint = new List<Material>();
        Transform planet;
        Quaternion planetRest;
        Vector3 planetAxis;
        float clock, sinceDrawn;

        /// <summary>Gives every platform its pivot and readies the planet. After the camera is set.</summary>
        void Hang()
        {
            var floor = anchors[0] ? anchors[0].position.y : room.position.y;
            for (var i = 0; i < Slots; i++)
            {
                trip[i] = -1f;
                pivots[i] = new GameObject("Pivot " + i).transform;
                pivots[i].SetParent(room, false);
                if (!anchors[i]) continue;
                pivots[i].position = new Vector3(anchors[i].position.x, floor + CableTop * Metre, anchors[i].position.z);
                hung[i] = pivots[i].localPosition;
                Face(SideOf(i));
                high[i] = OutOfSight(i);
                foreach (var name in new[] { "trade_lift_", "trade_plate_", "item_", "light_cool_" }) if (Node(name + i) is { } part) part.SetParent(pivots[i], true);
            }
            Face(Buying);
            planet = Node("trade_planet");
            if (!planet) return;
            planetRest = planet.rotation;
            planetAxis = (picture.Camera.transform.position - planet.position).normalized;
            var air = UnityEngine.Object.Instantiate(planet.gameObject, planet.parent);   // the thin air line is part of the planet's mesh and open at the bottom: it stays, only the ground turns
            air.name = "Air";
            foreach (var r in air.GetComponentsInChildren<Renderer>(true)) Paint(r, true);
            if (PlanetLook.Dress(planet.gameObject, "trade_planet", Color.white * PlanetLight, 0f, "trade_planet") is { } ground) planetPaint.Add(ground);
            foreach (var r in planet.GetComponentsInChildren<Renderer>(true)) Paint(r, false);
        }

        /// <summary>The planet's materials as copies where the air line (on the ground that turns) or the ground (under the air line that stays) is left out by showing only its faces that look away.</summary>
        void Paint(Renderer r, bool air)
        {
            var mats = r.sharedMaterials;
            for (var i = 0; i < mats.Length; i++)
            {
                if (!mats[i] || !mats[i].HasProperty("_Cull") || (mats[i].name == "light_blue") == air) continue;
                mats[i] = new Material(mats[i]) { name = mats[i].name };
                planetPaint.Add(mats[i]);
                mats[i].SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
            }
            r.sharedMaterials = mats;
        }

        /// <summary>How far up a platform goes until its plate is over the picture's upper edge (world units).</summary>
        float OutOfSight(int slot)
        {
            var foot = PlateFace(slot) is { } r ? r.bounds.center + Vector3.down * r.bounds.size.y : anchors[slot].position;
            var step = 2f * Metre;
            var up = step;
            while (up < 2f * CableTop * Metre && picture.Where(foot + Vector3.up * up).y > -.02f) up += step;
            return up + 4f * step;
        }

        /// <summary>Pulls a platform up out of the picture; it comes down again with what the shop has by then. One that is on its way already goes on.</summary>
        public void Fetch(int slot)
        {
            if (slot >= 0 && slot < Slots && anchors[slot] && trip[slot] < 0f) trip[slot] = 0f;
        }

        /// <summary>Whether a platform is on its way up, away or down.</summary>
        public bool Moving(int slot) => trip[slot] >= 0f;

        /// <summary>Puts goods and plate on a platform with <paramref name="fill"/>: now, or once it is out of sight when it is on its way up and gets something else (<paramref name="same"/> false).</summary>
        public void Restock(int slot, bool same, Action fill)
        {
            if (!same && trip[slot] >= 0f && trip[slot] < UpSeconds) { later[slot] = fill; return; }
            later[slot] = null;
            Fill(fill);
        }

        void Fill(Action fill)
        {
            Rest();
            fill();
            Place();
        }

        /// <summary>One frame: moves everything and draws when it is time. <paramref name="live"/> false: the hall is covered, only a change draws it.</summary>
        public void Frame(float dt, bool live)
        {
            if (live)
            {
                clock += dt; sinceDrawn += dt;
                var fetching = Slide(dt);
                for (var i = 0; i < Slots; i++)
                {
                    if (trip[i] < 0f) continue;
                    fetching = true;
                    trip[i] += dt;
                    if (trip[i] >= UpSeconds && later[i] is { } fill) { later[i] = null; Fill(fill); }
                    if (trip[i] >= UpSeconds + AwaySeconds + DownSeconds) trip[i] = -1f;
                }
                if (fetching || sinceDrawn >= 1f / SwayFps) { Place(); Draw(true); return; }
            }
            Draw();
        }

        /// <summary>The hall as it is at that second.</summary>
        public void Set(float seconds)
        {
            clock = seconds;
            Place();
        }

        /// <summary>How far up a platform is on its way, 0 (hanging) to 1 (out of sight): it starts slowly and lands softly.</summary>
        static float Up(float trip)
        {
            if (trip < 0f) return 0f;
            var t = trip < UpSeconds ? trip / UpSeconds : trip < UpSeconds + AwaySeconds ? 1f : 1f - (trip - UpSeconds - AwaySeconds) / DownSeconds;
            return trip < UpSeconds ? t * t : Mathf.Pow(Mathf.Clamp01(t), 2.5f);
        }

        /// <summary>Every platform where it hangs still, the camera at rest before the open side: where things are built and presses are measured.</summary>
        void Rest()
        {
            for (var i = 0; i < Slots; i++)
            {
                pivots[i].localPosition = hung[i];
                pivots[i].localRotation = Quaternion.identity;
                HoldCard(i, eyes[SideOf(i)]);
            }
            Face(side);
        }

        /// <summary>Every platform and the planet where the clock has them.</summary>
        void Place()
        {
            var back = room.InverseTransformDirection(Back());
            var across = Vector3.Cross(Vector3.up, back);
            var eye = picture.Camera.transform.position = Vector3.LerpUnclamped(eyes[Buying], eyes[Selling], Mathf.SmoothStep(0f, 1f, slide));
            for (var i = 0; i < Slots; i++)
            {
                pivots[i].localPosition = hung[i] + Vector3.up * (Up(trip[i]) * high[i] / room.lossyScale.y);
                float w = 2f * Mathf.PI / (SwayPeriod + .53f * (i * 5 % 8)), phase = i * 2.4f;
                pivots[i].localRotation = Quaternion.AngleAxis(SwayAcross * Mathf.Sin(w * clock + phase), back) * Quaternion.AngleAxis(SwayDeep * Mathf.Sin(w * .77f * clock + 1.7f * phase), across)
                    * Quaternion.AngleAxis(SwayTwist * Mathf.Sin(w * .59f * clock + 2.3f * phase), Vector3.up);
                HoldCard(i, eye);
            }
            if (planet) planet.rotation = Quaternion.AngleAxis(PlanetTurn * clock, planetAxis) * planetRest;
        }

        void DisposeCrane()
        {
            foreach (var m in planetPaint) if (m) Scrap.Kill(m);
            planetPaint.Clear();
        }
    }
}
