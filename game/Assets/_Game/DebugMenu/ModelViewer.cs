using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GD.DebugMenu
{
    /// <summary>The model viewer scene (ModelViewer.unity holds only this component; the rest is made here). Two pages. Models: pick any model of the game
    /// from the list: one at a time is made, the one before is destroyed. Drag turns the model, wheel and pinch zoom. The camera and the
    /// sun never move: one directional light fixed in the world, almost behind the camera, a little up and to the side.
    /// Materials: a cube, a sphere, a torus, a rock and a ship, all in the picked material (the Art/Materials ones, MaterialStage), under the game's own light and grade (data/light.json): a drag on an object turns it,
    /// a drag on empty space turns them all, the Spin key turns them slowly, the Ship key tries the next ship.</summary>
    public sealed class ModelViewer : MonoBehaviour
    {
        const float Fov = 40f, Pitch = 50f, TurnPerPixel = 0.4f, FitMargin = 1.1f, MinZoom = 0.2f, MaxZoom = 4f;

        [SerializeField] ModelCatalog catalog;
        [SerializeField] MaterialCatalog materials;
        [SerializeField] GameObject parts;   // parts.glb: the meshes that ship files place by "part:name#n" nodes (a model with its own <id>_parts.glb uses that)

        Camera cam;
        Transform pivot;       // the model turns with this; the bounds' centre of the model sits on it
        Quaternion spin = Quaternion.identity;
        float radius = 1f, zoom = 1f;
        ViewerUi ui;
        GameObject body;       // the model on show
        int deck = -1;         // -1 the outside, else the deck shown alone (0 is floor 1)

        Light sun;
        MaterialStage stage;
        MaterialStage.Item dragged;      // the object a press began on (null: empty space, all turn)
        LightTuning look;
        Transform grade;                 // the camera's grade volume (WorldLook.Grade), on only on the Materials page
        bool materialsPage, spinning;
        int material, shipAt = -1;
        Vector3 focus;                   // where the camera looks: the model's centre sits on the pivot at the origin, the stage's is its own
        const float SpinDegrees = 18f;

        void Start()
        {
            UiRoot.EnsureEventSystem();
            MakeCamera();
            MakeSun();
            Starfield.Create(cam.transform);
            pivot = new GameObject("Pivot").transform;

            ui = new ViewerUi(catalog, materials, new ViewerUi.Hooks
            {
                Model = Pick, Material = PickMaterial, Deck = SetDeck, Tab = SetPage, Back = () => SceneManager.LoadScene(0), Reset = ResetView, NextShip = NextShip, Spin = ToggleSpin,
            });
            ui.Gestures.Turn = Turn;
            ui.Gestures.Pressed = Press;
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
            sun = new GameObject("Sun").AddComponent<Light>();
            ViewerLight();
        }

        /// <summary>The Models page's light: one sun behind the camera and a flat ambient (also the way back from the game's light of the Materials page).</summary>
        void ViewerLight()
        {
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;
            sun.color = Color.white;
            sun.intensity = 1.25f;
            sun.transform.rotation = cam.transform.rotation * Quaternion.Euler(18f, -24f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.2f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.customReflectionTexture = null;
            if (grade) grade.gameObject.SetActive(false);
        }

        /// <summary>The Materials page's light: the game's (data/light.json): key light, ambient, studio sky for metal, and the grade. Loaded once from the baked data; false (the viewer's light stays) when it is not there.</summary>
        bool GameLight()
        {
            if (look == null)
            {
                var baked = Resources.Load<TextAsset>(DataOverlay.Resource);
                if (!baked) { Debug.LogError("ModelViewer: no baked data, the Materials page keeps the viewer's light"); return false; }
                var topic = LightTuning.Topic();
                var files = Bundle.Read(baked.text);
                look = LightTuning.Of(DataSet.Load(new Dictionary<string, string> { [topic.Name] = files[topic.Name] }, new Topic[] { topic }));
            }
            WorldLook.Apply(look, sun);
            if (!grade)
            {
                WorldLook.Grade(cam, look);
                grade = cam.transform.Find("World look");
            }
            if (grade) grade.gameObject.SetActive(true);
            return true;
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
            stage?.Reset();
            zoom = 1f;
        }

        /// <summary>The Models tab (false) or the Materials tab (true): the single model is hidden or shown, the stage the other way, the light changes.</summary>
        void SetPage(bool onMaterials)
        {
            if (onMaterials == materialsPage) return;
            if (onMaterials && !GameLight()) { ui.SetTab(false); return; }
            materialsPage = onMaterials;
            pivot.gameObject.SetActive(!onMaterials);
            if (onMaterials)
            {
                if (stage == null) MakeStage();
                stage.Root.gameObject.SetActive(true);
                PickMaterial(material);
            }
            else
            {
                if (stage != null) stage.Root.gameObject.SetActive(false);
                ViewerLight();
            }
            zoom = 1f;
            dragged = null;
        }

        void MakeStage()
        {
            stage = new MaterialStage(null);
            stage.AddShapes();
            for (var i = 0; i < catalog.entries.Length; i++)
            {
                var e = catalog.entries[i];
                if (e.group == "Rocks") { stage.AddRock(e, parts); break; }
            }
            for (var i = 0; i < catalog.entries.Length; i++)
                if (catalog.entries[i].group == "Ships" && (shipAt < 0 || catalog.entries[i].name == "Max Fighter")) shipAt = i;
            ShowShip();
        }

        void ShowShip()
        {
            if (shipAt < 0) return;
            stage.SetShip(catalog.entries[shipAt], parts);
            ui.SetShipName(catalog.entries[shipAt].name);
        }

        /// <summary>The next ship of the Ships folder in the ship's place (after the last, the first).</summary>
        void NextShip()
        {
            if (stage == null) return;
            var from = shipAt;
            for (var step = 1; step <= catalog.entries.Length; step++)
            {
                var i = (from + step) % catalog.entries.Length;
                if (catalog.entries[i].group != "Ships") continue;
                shipAt = i;
                break;
            }
            ShowShip();
        }

        void ToggleSpin()
        {
            spinning = !spinning;
            ui.SetSpin(spinning);
        }

        void PickMaterial(int index)
        {
            if (materials.entries.Length == 0) return;
            material = Mathf.Clamp(index, 0, materials.entries.Length - 1);
            var e = materials.entries[material];
            stage.SetMaterial(e.material);
            ui.SelectMaterial(material, e.name, e.note);
        }

        /// <summary>A press began at <paramref name="pixels"/>: on the Materials page the object under it is the one the drag turns (none: all of them).</summary>
        void Press(Vector2 pixels) => dragged = materialsPage && stage != null ? stage.Pick(cam.ScreenPointToRay(pixels)) : null;

        void Update() => stage?.Tick(Time.deltaTime, spinning && materialsPage, SpinDegrees);

        public bool OnMaterials => materialsPage;
        public int Material => material;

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
            if (materialsPage) { stage.Turn(dragged, pixels, cam.transform, TurnPerPixel); return; }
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
            var reach = radius;
            float fit;
            if (materialsPage && stage != null)
            {
                var half = stage.Half;                                         // a flat box seen from above at an angle: its depth is shortened by the pitch
                var pitch = Pitch * Mathf.Deg2Rad;
                fit = Mathf.Max((half.z * Mathf.Sin(pitch) + half.y * Mathf.Cos(pitch)) / tanV, half.x / (tanH * (1f - covered))) * FitMargin;
                focus = stage.Centre;
                reach = half.magnitude;
            }
            else
            {
                fit = radius / Mathf.Sin(Mathf.Atan(Mathf.Min(tanV, tanH * (1f - covered)))) * FitMargin;
                focus = Vector3.zero;
            }
            var distance = fit * zoom;
            var t = cam.transform;
            t.position = focus - t.forward * distance - t.right * (covered * distance * tanH);   // the list takes the left: slide the view
            cam.nearClipPlane = Mathf.Max(0.001f, distance * 0.01f);
            cam.farClipPlane = (distance + reach) * 20f;
        }
    }
}
