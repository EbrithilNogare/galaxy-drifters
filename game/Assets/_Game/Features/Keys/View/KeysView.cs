using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Keys.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Features.Keys.View
{
    /// <summary>The View of the fight keys (docs/design/07-ui-controls.md → HUD): the bar at the bottom middle (<see cref="KeyBar"/>), the digits 1 to 9, the line that says why a key was refused, the page Shots of the Trade screen
    /// (<see cref="ShotsPage"/>) and the shots among what the Map says a station sells. It only turns presses into commands and draws what the Sim says.</summary>
    [DefaultExecutionOrder(152)]
    public sealed class KeysView : MonoBehaviour
    {
        /// <summary>With the other panels over the world, under the screens (50).</summary>
        const int Order = 45;
        /// <summary>Its name among the panels at the bottom centre (HudSlots.Bottom).</summary>
        const string Panel = "keys";
        /// <summary>The line's own row on a desktop: the rim's warning is at 40, the others at 64, 88, 112 and 140.</summary>
        const int LineTop = 164, LineRank = 4;
        const float LineSeconds = 2.5f;
        /// <summary>Said when a key is pressed while the keys can be moved.</summary>
        public const string ShutIt = "Close the lock to use your keys.";

        ViewContext view;
        FightKey[] keys;
        UiRoot root;
        TopLine line;
        KeyBar bar;
        readonly List<FightKey> now = new List<FightKey>();
        Simulation heard;
        int refused;
        string said;
        float saidUntil;
        /// <summary>A key was put elsewhere: until the Sim has done it the bar stays as the player left it.</summary>
        int movedAt = -1;

        public KeyBar Bar => bar;
        public UiRoot Root => root;
        /// <summary>The refusal that is read now, or null.</summary>
        public string Says => Time.unscaledTime < saidUntil ? said : null;

        public static KeysView Start(ViewContext view)
        {
            var self = new GameObject("Keys").AddComponent<KeysView>();
            self.view = view;
            self.keys = FightKey.All(view.Data);
            self.root = UiRoot.Create("Keys", Order, self.transform);
            self.line = new TopLine(view.Hud, self.root, "Key refused", LineTop, LineRank, TopLine.UnderStatus);
            self.bar = new KeyBar(self.root, self.Press, self.Move);
            view.Hud.Bottom(Panel, 0f);   // over the daily reward, under the jump's panel
            view.Hud.Letters("fight", "1 - " + KeysFeature.Places);
            view.Hud.Shop(ShotsPage.Of(view, self.keys));
            var sold = view.Hud.GoodsOf;
            view.Hud.GoodsOf = (sim, player, station) => self.Goods(sold?.Invoke(sim, player, station), station);
            return self;
        }

        void OnDestroy() => ShipLabels.Floor = default;

        /// <summary>What the station sells besides its modules, for the Map: the keys, which have no mark.</summary>
        ShopGood[] Goods(ShopGood[] modules, string station)
        {
            var mine = new List<FightKey>();
            KeysFeature.SoldAt(keys, station, mine);
            if (mine.Count == 0) return modules;
            var all = new List<ShopGood>(modules ?? System.Array.Empty<ShopGood>());
            foreach (var k in mine) all.Add(new ShopGood(k.Name, 0, k.Price));
            return all.ToArray();
        }

        void Update()
        {
            var board = Keyboard.current;
            if (board == null) return;
            for (var i = 0; i < KeysFeature.Places; i++) if (board[Key.Digit1 + i].wasPressedThisFrame) Digit(i + 1);
        }

        /// <summary>A digit of the keyboard, 1 to 9: the key at that place of the bar. Nothing while something is typed or a menu screen is open.</summary>
        public void Digit(int digit)
        {
            if (UiInput.Typing || view.Hud.HeaderBand != null || digit < 1 || digit > bar.Keys.Count) return;
            Press(bar.Keys[digit - 1].Key);
        }

        void Press(FightKey key)
        {
            if (bar.Open) Say(ShutIt);
            else view.Driver.Sim?.Send(new Command(KeysFeature.PressOf(key.Id), view.Player));
        }

        void Move(FightKey key, int place)
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            sim.Send(new Command(KeysFeature.MoveOf(key.Id, place), view.Player));
            movedAt = sim.Tick;
        }

        void Say(string words) { said = words; saidUntil = Time.unscaledTime + LineSeconds; }

        void LateUpdate() => Draw();

        /// <summary>One frame (tests and pictures call it; they have none).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var world = sim.World;
            if (sim != heard) movedAt = -1;
            if (movedAt < 0 || sim.Tick > movedAt) { movedAt = -1; KeysFeature.Bar(world, view.Player, keys, now); } else { now.Clear(); foreach (var k in bar.Keys) now.Add(k.Key); }
            bar.Show(now, view.Hud, Mathf.Round(view.Hud.BottomUnder(Panel)));
            foreach (var k in bar.Keys)
                k.Set(KeysFeature.Count(world, view.Player, k.Key), KeysFeature.RestShare(world, view.Player, k.Key), KeysFeature.LeftShare(world, view.Player, k.Key), k.Key.IsShot && KeysFeature.Chosen(world, view.Player, k.Key));
            view.Hud.Bottom(Panel, bar.High);
            ShipLabels.Floor = bar.Keys.Count > 0 ? root.Share(bar.Box) : default;
            Listen(sim);
        }

        /// <summary>The Sim counts what it refused; its words show for a moment.</summary>
        void Listen(Simulation sim)
        {
            var answer = KeysFeature.Answer(sim.World, view.Player);
            if (sim == heard && answer.Refused > refused) Say(answer.Message);
            heard = sim; refused = answer.Refused;
            if (Says is { } words) line.Show(words, Palette.Amber); else line.Hide();
        }

        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            Draw();
        }
    }
}
