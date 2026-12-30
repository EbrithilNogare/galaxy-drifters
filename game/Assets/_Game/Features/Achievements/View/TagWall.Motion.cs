using System;
using UnityEngine;

namespace GD.Features.Achievements.View
{
    /// <summary>What moves on the wall: a tag swings on its hook and comes to rest (after a press, when the screen opens, in a draught now and then), and a new one is hung up from above.</summary>
    sealed partial class TagWall
    {
        /// <summary>One swing there and back, how fast it dies down (seconds), from which swing on a tag counts as still (degrees: nothing is drawn then); how far a tag that hangs still leans, a press, the opening and a draught push it (degrees).</summary>
        const float Period = 1.15f, Fade = 1f, Still = .12f, Lean = 2.2f, Pressed = 11f, Opened = 5f, Draught = 2.4f;
        /// <summary>A draught comes this often (seconds) and passes this much later from column to column; pictures a second while anything moves; a new tag's way down (seconds, metres).</summary>
        const float DraughtEvery = 14f, Wave = .07f, Fps = 30f, FallSeconds = .55f, FallFrom = 34f;

        readonly float[] kicked, push, falling;   // when a tag was pushed (-1: it hangs still), how far, when it began to fall (-1: it hangs)
        float clock, sinceDrawn, nextDraught = DraughtEvery;

        /// <summary>Whether anything moves now.</summary>
        public bool Moving
        {
            get
            {
                for (var i = 0; i < count; i++) if (tags[i] && (falling[i] >= 0f || kicked[i] >= 0f)) return true;
                return false;
            }
        }

        /// <summary>Whether a new tag is still on its way to its hook.</summary>
        public bool AnyFalling => Array.Exists(falling, f => f >= 0f);

        /// <summary>Whether the tag of that place is on its way to its hook.</summary>
        public bool Falling(int i) => falling[i] >= 0f;

        /// <summary>Pushes a tag (a press on it).</summary>
        public void Swing(int i) => Push(i, Pressed, 0f);

        /// <summary>Pushes every tag a little, one column after the other.</summary>
        public void SwingAll(float degrees = Opened) { for (var i = 0; i < count; i++) Push(i, degrees, i % across * Wave); }

        void Push(int i, float degrees, float later)
        {
            if (i < 0 || i >= count || !tags[i] || falling[i] >= 0f) return;
            kicked[i] = clock + later; push[i] = i % 2 == 0 ? degrees : -degrees;
        }

        void Hang(int i) { falling[i] = clock + .35f; kicked[i] = -1f; }

        /// <summary>One frame: moves the tags and draws when it is time.</summary>
        public void Frame(float dt)
        {
            clock += dt; sinceDrawn += dt;
            if (clock >= nextDraught) { nextDraught = clock + DraughtEvery; SwingAll(Draught); }
            if (Moving && sinceDrawn >= 1f / Fps) { sinceDrawn = 0f; Place(); Draw(true); return; }
            Draw();
        }

        /// <summary>The wall as it is at that second, with the opening's swing (pictures and scenarios).</summary>
        public void Set(float seconds) { clock = seconds; Place(); dirty = 2; }

        void Place()
        {
            for (var i = 0; i < count; i++)
            {
                if (!tags[i]) continue;
                var up = 0f;
                if (falling[i] >= 0f)
                {
                    var t = (clock - falling[i]) / FallSeconds;
                    if (t >= 1f) { falling[i] = -1f; kicked[i] = clock; push[i] = Pressed; }
                    else up = 1f - Mathf.Clamp01(t) * Mathf.Clamp01(t);
                }
                var lean = Lean * Mathf.Sin(i * 2.4f + 1f);
                if (kicked[i] >= 0f)
                {
                    var t = clock - kicked[i];
                    var far = push[i] * Mathf.Exp(-Mathf.Max(0f, t) / Fade);
                    if (Mathf.Abs(far) < Still) kicked[i] = -1f;
                    else if (t > 0f) lean += far * Mathf.Sin(2f * Mathf.PI * t / Period);
                }
                tags[i].transform.localPosition = Local(0f, -7f * up, FallFrom * up);   // a little toward the camera: it comes in over the rail
                tags[i].transform.localRotation = Quaternion.AngleAxis(lean, Vector3.forward);
            }
        }
    }
}
