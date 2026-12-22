using System;
using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;

namespace GD.App.View
{
    /// <summary>Tells the Sim the real time (Core's <see cref="WallClock"/>): looks once a second, and at once when the page or app comes back, and says it only when the game's own time is <see cref="Off"/> seconds or more away from it (a new game, a
    /// hidden tab, a sleeping phone, a clock that was changed). Never to a frozen clock, so scenarios and pictures are not touched.</summary>
    public sealed class ClockTeller : MonoBehaviour
    {
        public const long Off = 2;
        const float Poll = 1f;

        TickDriver driver;
        int player;
        float next;

        public static ClockTeller Attach(GameObject host, TickDriver driver, int player)
        {
            var self = host.AddComponent<ClockTeller>();
            self.driver = driver; self.player = player;
            return self;
        }

        void OnApplicationFocus(bool focused) { if (focused) next = 0f; }

        void OnApplicationPause(bool paused) { if (!paused) next = 0f; }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Poll;
            Look(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        /// <summary>One look at the time; returns whether the Sim was told (the tests call it).</summary>
        public bool Look(long unixNow)
        {
            var sim = driver ? driver.Sim : null;
            if (sim == null || driver.Frozen || Math.Abs(unixNow - WallClock.Second(sim)) < Off) return false;
            sim.Send(new Command(WallClock.At(unixNow), player));
            return true;
        }
    }
}
