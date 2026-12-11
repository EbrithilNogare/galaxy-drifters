using System;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>The Debug item of the menu row (top right, beside the map) and the panel it opens: a list of tools.
    /// A feature plugin: it starts itself after the first scene loads and nothing refers to it, so deleting this folder removes it
    /// (and the viewer scene from the build list, by ProjectSetup). In every build until the store release (docs/decisions.md 2026-12-10).
    /// Built from the UI kit (GD.UI).</summary>
    public sealed class DebugMenu : MonoBehaviour
    {
        public const string ViewerScene = "ModelViewer";

        /// <summary>When the viewer was asked for, so it can say how long the scene took to open.</summary>
        public static float ViewerRequestedAt;

        // The tools of the panel. A console joins this list later; the panel grows with it.
        static readonly (string name, Action open)[] Tools =
        {
            ("Model viewer", () => { ViewerRequestedAt = Time.realtimeSinceStartup; SceneManager.LoadScene(ViewerScene); }),
        };

        UiRoot root;
        GameObject row, panel;
        bool builtBig, built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (!FindAnyObjectByType<DebugMenu>()) new GameObject("DebugMenu").AddComponent<DebugMenu>();
        }

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            UiRoot.EnsureEventSystem();
            root = UiRoot.Create("DebugCanvas", 45, transform);
            root.Resized += Build;
            root.Resized += Place;
            MenuRow.Changed += Place;
            Build();
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; MenuRow.Changed -= Place; }

        /// <summary>The viewer has its own Back button, and its own event system and list; the menu hides there.</summary>
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UiRoot.EnsureEventSystem();
            panel.SetActive(false);
            row.SetActive(scene.name != ViewerScene);
        }

        /// <summary>Made again when the screen changes between phone and desktop: a phone gets larger parts and size-2 text.</summary>
        void Build()
        {
            if (built && builtBig == root.Big) return;
            var wasOpen = built && panel.activeSelf;
            foreach (Transform child in root.Art) Destroy(child.gameObject);
            built = true; builtBig = root.Big;
            BuildRow();
            BuildPanel();
            panel.SetActive(wasOpen);
            row.SetActive(SceneManager.GetActiveScene().name != ViewerScene);
        }

        /// <summary>The menu row (docs/design/07-ui-controls.md → GUI): Debug is the last button of it, in the place after the ones the HUD uses (<see cref="MenuRow"/>).</summary>
        void BuildRow()
        {
            int w = MenuRow.ButtonWidth(root.Big), size = root.Big ? 2 : 1;
            var debug = Kit.Button(root.Art, 0, 0, w, Kit.HexHeight(w), "Debug", () => panel.SetActive(true), size);
            row = debug.gameObject;
            Place();
        }

        /// <summary>Puts the Debug button in its place of the row: after the HUD's buttons, whatever the screen's width.</summary>
        void Place()
        {
            if (!row) return;
            var (x, y) = MenuRow.Slot(MenuRow.Used, root.Width, root.Big);
            var rt = (RectTransform)row.transform;
            rt.anchoredPosition = new Vector2(x, -y);
        }

        void BuildPanel()
        {
            int size = root.Big ? 2 : 1, th = root.Big ? 40 : 24, inset = 16, gap = 4;
            var info = PixelFont.Normalize(BuildInfo.Line);
            var labels = new string[Tools.Length + 1];
            for (var i = 0; i < Tools.Length; i++) labels[i] = Tools[i].name;
            labels[Tools.Length] = "Close";
            var widest = 0;
            foreach (var l in labels) widest = Mathf.Max(widest, PixelFont.Width(l, size));
            var bw = Mathf.Max(96, widest + 2 * (Shapes.Tip(0, th) + 8));
            var pw = Mathf.Max(bw, PixelFont.Width(info, size)) + 2 * inset;
            var titleH = 14;
            var ph = 14 + titleH + 8 + labels.Length * (th + gap) + 4 + 7 * size + 14;

            var rootRect = Kit.Rect("Debug panel", root.Art, 0, 0, 0, 0);
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one; rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            var dim = Kit.Dim(rootRect); // dims the game, and closes when tapped outside the box
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => panel.SetActive(false));

            var card = Kit.Card(rootRect, 0, 0, pw, ph, 12);
            card.raycastTarget = true; // a press on the box is not a press outside it
            card.gameObject.AddComponent<Centered>();
            Kit.Text(card.transform, "Debug", pw / 2f, 14, Palette.CoinText, 2, .5f);
            var y = 14 + titleH + 8;
            for (var i = 0; i < Tools.Length; i++)
            {
                var open = Tools[i].open;
                Kit.Button(card.transform, (pw - bw) / 2, y, bw, th, Tools[i].name, () => open(), size);
                y += th + gap;
            }
            Kit.Button(card.transform, (pw - bw) / 2, y, bw, th, "Close", () => panel.SetActive(false), size);
            y += th + gap + 4;
            Kit.Text(card.transform, info, pw / 2f, y, Palette.Dim, size, .5f);
            panel = rootRect.gameObject;
        }
    }
}
