using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GD.DebugMenu
{
    /// <summary>The model viewer scene (ModelViewer.unity holds only this component; the rest is made here). Pick any model of the game
    /// from the list: one at a time is made, the one before is destroyed. Drag turns the model, wheel and pinch zoom. The camera and the
    /// sun never move: one directional light fixed in the world, almost behind the camera, a little up and to the side.</summary>
    public sealed class ModelViewer : MonoBehaviour
    {
        const float Fov = 40f, Pitch = 50f, TurnPerPixel = 0.4f, FitMargin = 1.1f, MinZoom = 0.2f, MaxZoom = 4f;

        [SerializeField] ModelCatalog catalog;
        [SerializeField] GameObject parts;   // parts.glb: the meshes that ship files place by "part:name#n" nodes (a model with its own <id>_parts.glb uses that)

        Camera cam;
        Transform pivot;       // the model turns with this; the bounds' centre of the model sits on it
        Quaternion spin = Quaternion.identity;
        float radius = 1f, zoom = 1f;
        ViewerUi ui;
        GameObject body;       // the model on show
        int deck = -1;         // -1 the outside, else the deck shown alone (0 is floor 1)

        void Start()
        {
            UiRoot.EnsureEventSystem();
            MakeCamera();
            MakeSun();
            Starfield.Create(cam.transform);
            pivot = new GameObject("Pivot").transform;

            ui = new ViewerUi(catalog, Pick, () => SceneManager.LoadScene(0), SetDeck, ResetView);
            ui.Gestures.Turn = Turn;
            ui.Gestures.Zoom = f => zoom = Mathf.Clamp(zoom * f, MinZoom, MaxZoom);
            if (catalog.entries.Length > 0) Pick(0);
            if (DebugMenu.ViewerRequestedAt > 0f)
                Debug.Log($"viewer_ready ms={(Time.realtimeSinceStartup - DebugMenu.ViewerRequestedAt) * 1000f:0} models={catalog.entries.Length}");
        }

        void MakeCamera()
        {
            cam = new GameObject("Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Space;
            cam.fieldOfView = Fov;
            cam.transform.rotation = Quaternion.Euler(Pitch, 0f, 0f); // north up, looking down at an angle; it never turns
        }

        /// <summary>Fixed in the world for good: the light comes from behind the camera, a little up and from the right.</summary>
        void MakeSun()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;
            sun.intensity = 1.25f;
            sun.transform.rotation = cam.transform.rotation * Quaternion.Euler(18f, -24f, 0f);
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.2f);
        }

        void Pick(int index)
        {
            var entry = catalog.entries[index];
            for (var i = pivot.childCount - 1; i >= 0; i--) Destroy(pivot.GetChild(i).gameObject);
            spin = Quaternion.identity;
            pivot.rotation = spin;

            body = Instantiate(entry.model, pivot, false);
            body.name = entry.name;
            ModelParts.Fill(body, entry.Library(parts));      // its own library when it has one (the Lab room), else parts.glb
            ModelParts.Show(body, Side.Outside, detail: true); // as the player's ship: with the detail layer
            var bounds = ModelParts.BoundsOf(body);          // the size and the framing are always the outside's
            var decks = ModelParts.Decks(body);
            if (deck >= decks) deck = decks - 1;             // fewer decks here: the lit button must match what is drawn
            ui.SetDecks(decks, deck);
            Draw();
            body.transform.localPosition = -bounds.center;
            radius = Mathf.Max(0.01f, bounds.extents.magnitude);
            zoom = 1f;
            ui.Select(index);
        }

        void Draw()
        {
            if (!body) return;
            if (deck < 0) ModelParts.Show(body, Side.Outside, detail: true);
            else ModelParts.ShowDeck(body, deck);
        }

        /// <summary>The Reset view button: the model turned back to how it was made and the zoom back to the one that frames it. The camera is always centred on the model; there is no lock.</summary>
        public void ResetView()
        {
            spin = Quaternion.identity;
            pivot.rotation = spin;
            zoom = 1f;
        }

        public float Zoom => zoom;
        public Quaternion Spin => spin;

        /// <summary>Outside or one deck (Floor 1, Floor 2...): the model stays where it is and in the same frame; only what is drawn changes.</summary>
        void SetDeck(int to)
        {
            deck = to;
            ui.SetDecks(ModelParts.Decks(body), deck);
            Draw();
        }

        /// <summary>The deck shown, -1 for the outside (tests read it).</summary>
        public int Deck => deck;

        void Turn(Vector2 pixels)
        {
            spin = Quaternion.AngleAxis(-pixels.x * TurnPerPixel, Vector3.up) * Quaternion.AngleAxis(pixels.y * TurnPerPixel, cam.transform.right) * spin;
            pivot.rotation = spin;
        }

        /// <summary>Every frame, because the screen may change shape: the model sits in the free part of the screen (right of the list),
        /// and zoom 1 is the distance at which its bounding sphere just fits there.</summary>
        void LateUpdate()
        {
            var covered = ui.CoveredFraction;
            var tanV = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            var tanH = tanV * cam.aspect;                                     // half the screen's width at distance 1
            var fit = radius / Mathf.Sin(Mathf.Atan(Mathf.Min(tanV, tanH * (1f - covered)))) * FitMargin;
            var distance = fit * zoom;
            var t = cam.transform;
            t.position = -t.forward * distance - t.right * (covered * distance * tanH);   // the list takes the left: slide the view
            cam.nearClipPlane = Mathf.Max(0.001f, distance * 0.01f);
            cam.farClipPlane = (distance + radius) * 20f;
        }
    }
}
