using System.Collections.Generic;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>A shield that shows without a hit: it is filled, or fed. The same ball of cells as a hit's patch, but asked for every frame and gone when nobody asks.</summary>
    public sealed partial class Effects
    {
        readonly List<Piece> bubbles = new List<Piece>();
        int bubbled;

        /// <summary>Shields lit in the last frame.</summary>
        public int Bubbles => bubbled;

        /// <summary>This frame: the shield round <paramref name="at"/>, its cells lit round <paramref name="toward"/> (a unit vector on the plane); <paramref name="cap"/> the cosine of half the lit part, <paramref name="light"/> how bright.</summary>
        public void Bubble(Vector3 at, Vector3 toward, float radius, float cap, float light)
        {
            if (bubbled == bubbles.Count) bubbles.Add(NewPatch());
            var piece = bubbles[bubbled++];
            var m = piece.Material;
            m.SetColor(ColorId, Color.Lerp(shieldColor, Color.white, .25f) * light);
            m.SetVector(DirId, toward);
            m.SetFloat(CapId, cap);
            m.SetFloat(FillId, look.ShieldFill);
            m.SetFloat(RimId, look.ShieldRim);
            m.SetFloat(CellId, Mathf.Max(0.6f, radius * 0.45f));
            m.SetFloat(FadeId, 1f);
            piece.Body.position = at;
            piece.Body.localScale = Vector3.one * radius * 2f;
            piece.Body.gameObject.SetActive(true);
        }

        /// <summary>This frame's spot of a light on its way: a soft streak along <paramref name="way"/> (cells a second) that is gone in a moment, so the spots of the frames before are its tail. <paramref name="now"/> in seconds.</summary>
        public void Glint(Vector3 at, Vector3 way, float size, Color color, float now) => bits.Emit(Sparks.Shape.Streak, at, way * .6f, now, .1f, size, -.5f, color);

        void HideBubbles() { for (var i = bubbled; i < bubbles.Count; i++) bubbles[i].Body.gameObject.SetActive(false); }
    }
}
