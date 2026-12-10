using System;
using GD.Core.View;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>The Debug item of the menu row (top right, beside the map) and the panel it opens: a list of tools.
    /// A feature plugin: it starts itself after the first scene loads and nothing refers to it, so deleting this folder removes it
    /// (and the viewer scene from the build list, by ProjectSetup). In every build until the store release (docs/decisions.md 2026-12-10).
    /// The plain look is a stand-in for the UI kit (task ui-kit).</summary>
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

        GameObject row, panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (!FindAnyObjectByType<DebugMenu>()) new GameObject("DebugMenu").AddComponent<DebugMenu>();
        }

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            DebugUi.EnsureEventSystem();
            var canvas = DebugUi.NewCanvas("DebugCanvas", 100);
            canvas.transform.SetParent(transform, false);
            BuildRow(canvas.transform);
            BuildPanel(canvas.transform);
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        /// <summary>The viewer has its own Back button, and its own event system and list; the menu hides there.</summary>
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            DebugUi.EnsureEventSystem();
            panel.SetActive(false);
            row.SetActive(scene.name != ViewerScene);
        }

        /// <summary>The menu row: hexagon buttons from the right edge inwards. Debug is the only one today.</summary>
        void BuildRow(Transform canvas)
        {
            var rt = DebugUi.Rect("MenuRow", canvas);
            DebugUi.Anchor(rt, Vector2.one, Vector2.one, new Vector2(0, 42), new Vector2(-6, -6));
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperRight; layout.spacing = 2;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            rt.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            DebugUi.Plate(rt, "Debug", 48, () => panel.SetActive(true), 42);
            row = rt.gameObject;
        }

        void BuildPanel(Transform canvas)
        {
            var root = DebugUi.Rect("Debug panel", canvas);
            DebugUi.Stretch(root);
            var dim = DebugUi.Rect("Dim", root).gameObject.AddComponent<Image>(); // dims the game, and closes when tapped outside the box
            DebugUi.Stretch(dim.rectTransform);
            dim.color = new Color(0, 0, 0, 0.55f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => panel.SetActive(false));

            var box = DebugUi.Panel(root, "Box");
            DebugUi.Anchor(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), Vector2.zero);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8); layout.spacing = 4;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = DebugUi.Label(box.transform, "Debug", DebugUi.Title);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 12;
            foreach (var (name, open) in Tools) DebugUi.Plate(box.transform, name, 96, () => open());
            DebugUi.Plate(box.transform, "Close", 96, () => panel.SetActive(false));
            var info = DebugUi.Label(box.transform, BuildInfo.Line, DebugUi.Text, size: 6);
            info.gameObject.AddComponent<LayoutElement>().preferredHeight = 8;
            panel = root.gameObject;
        }
    }
}
