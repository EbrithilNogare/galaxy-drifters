using System.Collections.Generic;
using System.IO;
using GD.Features.Hud.Editor;
using GD.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>The Lab menu, round 5: twenty designs of the Lab screen's menu over the Warm workshop room (art/lab_r4.py variant 01, rendered by `-- menu` into out/lab-r5 with a JSON of where every
    /// machine is on the screen), at 1920 × 1080 → out/unity/r5/labmenu/NN-id.png, five of them also at phone landscape 2436 × 1125 (NN-id-phone.png). Built only from the game's kit (Kit, Frames, Palette)
    /// at the game's own GUI scale (data/graphics.json desktopUi on a desktop, 1 on a phone), drawn through a camera onto the room picture. Every design shows the same <see cref="Moment"/>.
    /// The phone pictures check every key against data/hud.json phoneTapMin (taps.txt beside them).</summary>
    public static partial class LabMenuR5
    {
        const string Folder = "labmenu";
        const int UiLayer = 5;

        [System.Serializable] public class Item { public string id, kind, gas; public int level; public float fill; public float[] point, top, box, glass; }
        [System.Serializable] public class Room { public int variant; public string name; public int[] size; public Item[] items; public Item Get(string id) { foreach (var i in items) if (i.id == id) return i; throw new KeyNotFoundException(id); } }

        delegate void Build(S s);

        /// <summary>The twenty, in order: id, title, the design, and whether it is one of the five drawn on a phone too.</summary>
        static readonly (string id, Build build, bool phone)[] Designs =
        {
            ("01-plates-on-pins", PlatesOnPins, true), ("02-glass-gauge", GlassGauge, false), ("03-block-boards", BlockBoards, false), ("04-ticket-rail", TicketRail, true),
            ("05-callouts", Callouts, false), ("06-flow-circuit", FlowCircuit, false), ("07-side-ledger", SideLedger, false), ("08-welcome-back", WelcomeBack, false),
            ("09-timeline", Timeline, true), ("10-three-dials", ThreeDials, false), ("11-drawer", Drawer, true), ("12-shift-board", ShiftBoard, false),
            ("13-close-up", CloseUp, true), ("14-ring", Ring, false), ("15-radio-log", RadioLog, false), ("16-desk-ledger", DeskLedger, false),
            ("17-honeycomb", Honeycomb, false), ("18-pneumatic-tube", PneumaticTube, false), ("19-spotlight", Spotlight, false), ("20-gas-column", GasColumn, false),
        };

        public static string Only;   // one design id (a quicker check), else all

        public static void Shots()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var g = File.ReadAllText(Path.GetFullPath("../data/graphics.json"));
            UiScale.Use(Number(g, "desktopUi"), Number(g, "uiSmall"), Number(g, "uiLarge"));
            var tapMin = (int)Number(File.ReadAllText(Path.GetFullPath("../data/hud.json")), "phoneTapMin");
            var report = new List<string> { "Phone 2436 x 1125, GUI scale 2, tap minimum " + tapMin + " units (data/hud.json phoneTapMin)." };
            HudShot.Crisp(() =>
            {
                foreach (var (id, build, phone) in Designs)
                {
                    if (Only != null && Only != id) continue;
                    Take(id, build, 1920, 1080, false, tapMin, null);
                    if (phone) Take(id + "-phone", build, 2436, 1125, true, tapMin, report);
                }
            });
            File.WriteAllLines(R5.Out(Folder, "taps.txt"), report);
        }

        static float Number(string json, string key)
        {
            var i = json.IndexOf("\"" + key + "\"", System.StringComparison.Ordinal);
            var start = json.IndexOf(':', i) + 1; var end = start;
            while (end < json.Length && "0123456789.- ".IndexOf(json[end]) >= 0) end++;
            return float.Parse(json.Substring(start, end - start).Trim(), System.Globalization.CultureInfo.InvariantCulture);
        }

        static void Take(string name, Build build, int w, int h, bool big, int tapMin, List<string> report)
        {
            var made = new List<Object>();
            try
            {
                var dir = Path.GetFullPath("../out/lab-r5/room-" + w + "x" + h);
                var room = JsonUtility.FromJson<Room>(File.ReadAllText(dir + ".json"));
                var picture = new Texture2D(2, 2, TextureFormat.RGB24, false); made.Add(picture);
                picture.LoadImage(File.ReadAllBytes(dir + ".png"));
                var hi = new Texture2D(2, 2, TextureFormat.RGB24, true); made.Add(hi);
                hi.LoadImage(File.ReadAllBytes(dir + "@2x.png"));
                hi.filterMode = FilterMode.Trilinear;
                var camGo = new GameObject("R5 camera"); made.Add(camGo);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = h / 2f; cam.nearClipPlane = .1f; cam.farClipPlane = 1000f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 1 << UiLayer;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); made.Add(rt);
                cam.targetTexture = rt;
                var ui = UiRoot.Create("R5 lab menu", 0, null, cam); made.Add(ui.gameObject);
                ui.Canvas.planeDistance = 10f;
                ui.Apply(w, h, big);
                var s = new S(ui.Art, ui.Width, ui.Height, big, ui.Scale, room, picture, Make(room)) { Hi = hi };
                build(s);
                SetLayer(ui.transform);
                Canvas.ForceUpdateCanvases();
                cam.Render(); Canvas.ForceUpdateCanvases(); cam.Render();
                RenderTexture.active = rt;
                var png = new Texture2D(w, h, TextureFormat.RGB24, false); made.Add(png);
                png.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(R5.Out(Folder, name + ".png"), png.EncodeToPNG());
                if (report != null)
                {
                    var bad = new List<string>();
                    foreach (var (what, th) in s.Taps) if (th < tapMin) bad.Add(what + " " + Mathf.RoundToInt(th));
                    report.Add(name + ": " + s.Taps.Count + " tap targets, " + (bad.Count == 0 ? "all at least " + tapMin : bad.Count + " too small: " + string.Join(", ", bad)));
                }
                Debug.Log("R5: " + Folder + "/" + name + " (GUI " + ui.Width + " x " + ui.Height + ", scale " + ui.Scale + ")");
            }
            catch (System.Exception e) { Debug.LogError("R5 " + name + ": " + e); }
            finally { foreach (var o in made) if (o) Object.DestroyImmediate(o); }
        }

        static void SetLayer(Transform t) { t.gameObject.layer = UiLayer; foreach (Transform c in t) SetLayer(c); }

        /// <summary>One picture being built: the GUI rect (units), the phone flag, the room and where it is drawn, the moment, and the tap targets made so far.</summary>
        public sealed class S
        {
            public readonly RectTransform Root; public readonly int W, H; public readonly bool Big; public readonly float Z; public readonly int Tap;
            public readonly Room Room; public readonly Texture2D Picture; public readonly Moment M; readonly float scale;
            public Texture2D Hi;   // the same frame rendered twice as large (a close-up stays sharp)
            public readonly List<(string, float)> Taps = new List<(string, float)>();
            float vx, vy, vs;   // the room picture is drawn at (vx, vy) units, vs units per picture pixel

            public S(RectTransform root, int w, int h, bool big, float scale, Room room, Texture2D picture, Moment m)
            {
                Root = root; W = w; H = h; Big = big; Z = big ? 2f : 1f; Tap = big ? 56 : 22; Room = room; Picture = picture; M = m; this.scale = scale;
                vs = 1f / scale;
            }

            /// <summary>The room over the whole screen (the default), or at x, y with k times its full-screen size, inside <paramref name="clip"/> when given.</summary>
            public RawImage DrawRoom(float x = 0, float y = 0, float k = 1f, Rect? clip = null, bool hi = false)
            {
                Transform parent = Root;
                if (clip is { } c) { var r = Kit.Rect("Room clip", Root, c.x, c.y, c.width, c.height); r.gameObject.AddComponent<RectMask2D>(); parent = r; x -= c.x; y -= c.y; }
                vs = k / scale; vx = x + (clip?.x ?? 0); vy = y + (clip?.y ?? 0);
                var img = Kit.Rect("Room", parent, x, y, Picture.width * vs, Picture.height * vs).gameObject.AddComponent<RawImage>();
                img.texture = hi && Hi ? Hi : Picture; img.raycastTarget = false;
                return img;
            }

            /// <summary>A picture pixel (x, y) as GUI units where the room is drawn now.</summary>
            public Vector2 U(float px, float py) => new Vector2(vx + px * vs, vy + py * vs);
            public Vector2 Point(string id) { var a = Room.Get(id).point; return U(a[0], a[1]); }
            public Vector2 Top(string id) { var a = Room.Get(id).top; return U(a[0], a[1]); }
            public Rect Box(string id) { var b = Room.Get(id).box; var p = U(b[0], b[1]); var q = U(b[2], b[3]); return new Rect(p.x, p.y, q.x - p.x, q.y - p.y); }
            /// <summary>Tank <paramref name="tank"/> of a gas: its glass's front at the bottom (k 0), the liquid's surface (1), the top (2).</summary>
            public Vector2 Glass(string gas, int tank, int k) { var g = Room.Get("tanks-" + gas).glass; return U(g[tank * 6 + k * 2], g[tank * 6 + k * 2 + 1]); }
            public int Tanks(string gas) => Room.Get("tanks-" + gas).glass.Length / 6;
            /// <summary>The collector and its tanks together (one thing to tap: the game picks a gas, not a part of it).</summary>
            public Rect GasBox(string gas) { var a = Box("collector-" + gas); var b = Box("tanks-" + gas); return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax)); }

            public void TapAt(string what, float height) => Taps.Add((what, height));

            /// <summary>Real pixels per GUI unit (to place the room by a picture pixel).</summary>
            public float Scale => scale;
            /// <summary>A machine's box in picture pixels.</summary>
            public Rect Px(string id) { var b = Room.Get(id).box; return Rect.MinMaxRect(b[0], b[1], b[2], b[3]); }
        }
    }
}
