using System.Collections.Generic;
using System.IO;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Hud.Editor
{
    /// <summary>The HUD's pictures for <c>node tools/unity.js shot</c> (out/unity/hud-*.png): the game with its GUI on a desktop screen and on a phone, over the station with the
    /// name of Garage shown, a menu screen open, and zoomed all the way in and out. An overlay canvas is not in a camera's picture, so the GUI is drawn by a second camera on a clear
    /// background and put over the game's picture here.</summary>
    public static class HudShot
    {
        /// <summary>Runs <paramref name="shots"/> with the render scale at 1 (the GUI of a picture is crisp, like the overlay canvas of the game) and puts it back.</summary>
        public static void Crisp(System.Action shots)
        {
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var scale = rp ? rp.renderScale : 1f;
            if (rp) rp.renderScale = 1f;
            try { shots(); }
            finally { if (rp) rp.renderScale = scale; }
        }

        [SnapshotShot(5)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var scale = rp ? rp.renderScale : 1f;
            if (rp) rp.renderScale = 1f;   // the GUI of a picture is crisp at full scale, like the overlay canvas of the game
            try
            {
                Take(root, cam, hud, 1920, 1080, false, "hud-desktop");
                Take(root, cam, hud, 2532, 1170, true, "hud-phone");
                Take(root, cam, hud, 2532, 1170, true, "hud-phone-cut-left", h => h.Root.Apply(2532, 1170, true, SafeInset.Of(2532, 1170, new Rect(141, 63, 2532 - 141, 1170 - 63), new[] { new Rect(0, 400, 90, 370) })));
                Take(root, cam, hud, 2532, 1170, true, "hud-phone-cut-right", h => h.Root.Apply(2532, 1170, true, SafeInset.Of(2532, 1170, new Rect(0, 63, 2532 - 141, 1170 - 63), new[] { new Rect(2442, 400, 90, 370) })));
                Take(root, cam, hud, 2532, 1170, true, "hud-phone-cut-corner", h => h.Root.Apply(2532, 1170, true, SafeInset.Of(2532, 1170, new Rect(120, 0, 2532 - 120, 1170), new[] { new Rect(20, 1060, 80, 80) })));
                Go(root, hud, true);
                Take(root, cam, hud, 1920, 1080, false, "hud-station", h => h.Point(5));
                Take(root, cam, hud, 2340, 1080, true, "hud-station-phone");
                Take(root, cam, hud, 2340, 1080, true, "hud-screen", h => h.Open("Lab"));
                hud.Close();
                var zoom = Object.FindAnyObjectByType<GameCamera>();
                zoom.SetZoom(0f);
                Take(root, cam, hud, 1920, 1080, false, "hud-zoom-in");
                zoom.SetZoom(100f);
                Take(root, cam, hud, 1920, 1080, false, "hud-zoom-out");
                zoom.SetZoom(1f);
                Sides(root, cam, hud);
                Windows(root, cam, hud);
                Go(root, hud, false);
            }
            finally { if (rp) rp.renderScale = scale; }
        }

        /// <summary>Windows dragged aside (window-*.png), and a warning line in a header that is smaller than the HUD.</summary>
        static void Windows(GameRoot root, Camera cam, HudView hud)
        {
            foreach (var phone in new[] { false, true })
                foreach (var (id, by) in new[] { ("Settings", new Vector2(340, -200)), ("Fit", new Vector2(-520, -60)) })
                    Take(root, cam, hud, phone ? 2340 : 1920, 1080, phone, "window-" + id.ToLowerInvariant() + (phone ? "-phone" : ""), h =>
                    {
                        h.Open(id);
                        h.ScreenBar.Put(((RectTransform)h.FrameRoot.Art.Find("Notch")).anchoredPosition + by);
                    });
            hud.Close();
        }

        /// <summary>The map's rim with the station on each of its six sides (hud-side-0 to 5: a phone, then hud-side-desktop), and the longest numbers of a Max Transporter's hold in the shorter bars.</summary>
        static void Sides(GameRoot root, Camera cam, HudView hud)
        {
            var sim = root.Driver.Sim;
            Go(root, hud, true);
            var station = sim.World.Bodies.Get(1).Pos;
            for (var side = 0; side < 7; side++)
            {
                var angle = (30f + 60f * side) * Mathf.Deg2Rad;
                sim.World.Bodies.Get(1) = Body.At(station - new Vec2(Mathf.Sin(angle), Mathf.Cos(angle)) * 150f);
                root.Driver.Step(1);
                if (side == 0) { ref var hold = ref sim.World.Find<Hold>().Get(1); hold.Capacity = 144000; hold.Items.Add("iron", 143998); }
                if (side < 6) Take(root, cam, hud, 2340, 1080, true, "hud-side-" + side);
                else Take(root, cam, hud, 1920, 1080, false, "hud-side-desktop");
            }
            ref var back = ref sim.World.Find<Hold>().Get(1);
            back.Items.Add("iron", -back.Items.Of("iron"));
            root.Driver.Step(1);
            Take(root, cam, hud, 1024, 600, false, "hud-small-window");
        }

        /// <summary>Puts the ship on the station's middle (or back at the start) and lets the Sim and the view catch up.</summary>
        public static void Go(GameRoot root, HudView hud, bool station)
        {
            var sim = root.Driver.Sim;
            var marks = new List<MapMark>();
            hud.Slots.CollectMarks(sim, 1, marks);
            var to = Vec2.Zero;
            foreach (var m in marks) if (m.Kind == MapKind.Station && station) to = m.Pos;
            sim.World.Bodies.Get(1) = Body.At(to);
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }

        /// <summary>A picture of the game with its GUI (out/unity/&lt;name&gt;.png); <paramref name="then"/> runs once the GUI is sized (a feature's own canvas is drawn there).</summary>
        public static void Take(GameRoot root, Camera cam, HudView hud, int w, int h, bool big, string name, System.Action<HudView> then = null)
        {
            ShipLabels.Picture(w, h, big);   // the labels over the ships are in the world: every feature's are sized for the picture before the world is drawn
            hud.Root.Apply(w, h, big); hud.Draw();   // it says where its panels are: the names keep clear of them
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(Focus ?? root.Bodies.Of(1).position);
            var world = new RenderTexture(w, h, 24);
            cam.targetTexture = world;
            cam.aspect = (float)w / h;
            cam.Render();
            cam.targetTexture = null;

            var uiGo = new GameObject("HudShotCamera");
            var ui = uiGo.AddComponent<Camera>();
            ui.orthographic = true; ui.orthographicSize = h / 2f; ui.nearClipPlane = 0.1f; ui.farClipPlane = 1000f;
            ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = Color.clear;
            // This camera must draw only the GUI: with the default mask it also saw the world (the Sun, its glow, Earth, the shield) as tiny things on the
            // screen's middle, one unit a pixel, and the glow's opaque black square blotted the picture (the "bugs" of hud-station.png were this, not the game).
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) SetLayer(canvas.transform, UiLayer);
            ui.cullingMask = 1 << UiLayer;
            var glass = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            ui.targetTexture = glass;
            hud.DrawThrough(ui, w, h, big);
            foreach (var other in Object.FindObjectsByType<GD.UI.UiRoot>(FindObjectsSortMode.None))   // the features' marks on the world, under the HUD (the marker, the pilots' name tags, the rock marks), are in the picture as in the game; popups above it have their own pictures
                if (other.Canvas.worldCamera != ui && (other.Canvas.sortingOrder <= hud.Root.Canvas.sortingOrder || other.name == "Flight HUD")) { other.DrawThrough(ui); other.Apply(w, h, big); }
            Snapshot.DrawAll(root);   // their parts placed again at this size
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) SetLayer(canvas.transform, UiLayer);   // a canvas that made new children when it was sized (a feature's warning pill) has them on layer 0: the GUI camera must see them
            then?.Invoke(hud);
            hud.Draw();
            Canvas.ForceUpdateCanvases();
            ui.Render();
            Canvas.ForceUpdateCanvases();
            ui.Render();
            var overBlack = Read(glass, w, h);
            ui.backgroundColor = Color.white;
            ui.Render();
            var overWhite = Read(glass, w, h);

            var below = Read(world, w, h);
            var k0 = overBlack.GetPixels();
            var k1 = overWhite.GetPixels();
            var b = below.GetPixels();
            for (var i = 0; i < b.Length; i++)   // drawn over black and over white: the difference is what the GUI lets through (in linear light, as the game blends), so it lies over the game exactly
            {
                Color g0 = k0[i].linear, g1 = k1[i].linear, w0 = b[i].linear;
                var through = Mathf.Clamp01((g1.r - g0.r + g1.g - g0.g + g1.b - g0.b) / 3f);
                b[i] = new Color(g0.r + w0.r * through, g0.g + w0.g * through, g0.b + w0.b * through, 1f).gamma;
            }
            below.SetPixels(b);
            Magnify(below, w, h, "../out/unity/" + name + "-corner.png");
            var path = Path.GetFullPath($"../out/unity/{name}.png");
            File.WriteAllBytes(path, below.EncodeToPNG());
            Debug.Log($"Snapshot: {path} (GUI scale {hud.Root.Scale}, art {hud.Root.Width} x {hud.Root.Height}, big {big})");
            RenderTexture.active = null;
            ui.targetTexture = null;
            ShipLabels.NoPicture();
            Object.DestroyImmediate(uiGo); Object.DestroyImmediate(world); Object.DestroyImmediate(glass); Object.DestroyImmediate(below); Object.DestroyImmediate(overBlack); Object.DestroyImmediate(overWhite);
        }

        /// <summary>Where <see cref="Take"/> points the camera instead of at the player's ship (a fight picture centred between two ships); null: at the ship.</summary>
        public static Vector3? Focus;

        const int UiLayer = 5;

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayer(child, layer);
        }

        /// <summary>The top right corner (the map and the menu), twice as large: the pixels of the map are small.</summary>
        static void Magnify(Texture2D picture, int w, int h, string path)
        {
            int cw = Mathf.Min(w, 760), ch = Mathf.Min(h, 400);
            var big = new Texture2D(cw * 2, ch * 2, TextureFormat.RGB24, false);
            var from = picture.GetPixels32();
            var to = new Color32[cw * 2 * ch * 2];
            for (var y = 0; y < ch * 2; y++)
                for (var x = 0; x < cw * 2; x++) to[y * cw * 2 + x] = from[(h - ch + y / 2) * w + (w - cw + x / 2)];
            big.SetPixels32(to);
            File.WriteAllBytes(Path.GetFullPath(path), big.EncodeToPNG());
            Object.DestroyImmediate(big);
        }

        static Texture2D Read(RenderTexture rt, int w, int h)
        {
            RenderTexture.active = rt;
            var png = new Texture2D(w, h, TextureFormat.RGBA32, false);
            png.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            return png;
        }
    }
}
