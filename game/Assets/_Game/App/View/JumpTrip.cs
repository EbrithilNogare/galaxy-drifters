using System;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View;
using UnityEngine;

namespace GD.App.View
{
    /// <summary>A finished jump becomes the next system (docs/design/05-energy-flight.md → Jumps between systems; decisions 2026-12-19): in the tick of <see cref="JumpFeature.Done"/> the clock stops (nothing happens after the captured save,
    /// and no second jump can come), the game is captured as the save the next system starts from (<see cref="Travel.After"/>: the arc that faces back, cargo and all), the device save waits while the ship flies the first half of the way (data/jump.json
    /// flySeconds; a crossing: its flash, flashSeconds), then <see cref="GameRoot.Restart"/> builds the game again from that save, the way any loaded game is built; the jump's look stays over the screen through it (<see cref="JumpArrival"/>). It never locks the game: when no save comes of the jump (an unknown system, a capture that throws), one warning
    /// is logged, the clock runs again and the hold is let go; the flash fades out by itself (JumpView).</summary>
    public sealed class JumpTrip : MonoBehaviour
    {
        TickDriver driver;
        DataSet data;
        SaveRules rules;
        SaveData basis, next;
        int player;
        JumpTuning tuning;
        float left;   // seconds until the next system is built, counted as the flight counts them, so a slow device builds it at the flight's middle too
        bool froze, held;

        /// <summary>The save the jump leads to while the flash plays, else null.</summary>
        public SaveData Next => next;

        public static JumpTrip Attach(GameObject host, TickDriver driver, DataSet data, SaveRules rules, int player, SaveData basis)
        {
            var self = host.AddComponent<JumpTrip>();
            self.driver = driver; self.data = data; self.rules = rules; self.player = player; self.basis = basis;
            self.tuning = JumpTuning.Of(data);
            driver.Ticked += self.Seen;
            return self;
        }

        void Seen(Simulation sim)
        {
            if (next != null) return;
            foreach (var e in sim.Events.Items)
            {
                if (e.Type != JumpFeature.Done || e.Entity != player) continue;
                froze = !driver.Frozen;
                driver.Freeze();
                try { next = Travel.After(data, sim, player, basis, e, DateTimeOffset.UtcNow.ToUnixTimeSeconds()); }
                catch (Exception x) { next = null; Debug.LogWarning("jump: the next system's save could not be made (" + x.GetType().Name + "); the game goes on here"); }   // the type only: a message could hold a piece of the save
                if (next == null) { if (froze) driver.Thaw(); froze = false; return; }
                left = e.Value != JumpFeature.Hole && tuning.LookJump == JumpFlight.Look ? tuning.Path.Half : tuning.FlashSeconds;
                DeviceSave.Hold(); held = true;   // the old system's game is not written over the jump while the flash plays
                return;
            }
        }

        void Update()
        {
            if (next == null || (left -= Mathf.Min(Time.unscaledDeltaTime, JumpFlight.LongestFrame)) > 0f) return;
            var save = next;
            next = null;
            Let();
            JumpArrival.Go();   // the covered screen goes on over the next system (the new JumpView takes it)
            GameRoot.Restart(save, rules);
        }

        void Let()
        {
            if (held) DeviceSave.Release();
            held = false;
        }

        void OnDestroy()
        {
            if (driver) driver.Ticked -= Seen;
            next = null;
            Let();
        }
    }
}
