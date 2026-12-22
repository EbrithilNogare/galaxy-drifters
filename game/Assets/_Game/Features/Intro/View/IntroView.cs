using System;
using GD.Core.View;
using GD.Features.Intro.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GD.Features.Intro.View
{
    /// <summary>The intro film (docs/design/09-world.md): on a device's first new game the shots of data/intro.json play over everything, the game's clock standing still so nothing happens to the ship; a tap, a click,
    /// Space, Enter or Esc ends the whole film. The device keeps that it has played (PlayerPrefs, not the save). A run driven by a tool never sees it unless it asks: the editor (tests, pictures) calls <see cref="Play"/>,
    /// a web page puts <c>intro=1</c> in its address (<see cref="IntroPlan"/>).</summary>
    public sealed class IntroView : MonoBehaviour
    {
        /// <summary>The device's note that the film has played.</summary>
        public const string SeenKey = "gd.intro.seen";
        /// <summary>The page's address asks for the film with this.</summary>
        public const string Ask = "intro=1";
        /// <summary>Over every other canvas: the HUD (10), its screens (50) and the popups (60).</summary>
        public const int Order = 200;
        /// <summary>The model list of the film's things that are no ship of a class (Resources, written by Editor/IntroSetup).</summary>
        public const string Models = "IntroModels";
        /// <summary>The longer side of the film's picture in pixels at most: it is drawn anew every frame.</summary>
        const int Longest = 2560, PhoneLongest = 1600;

        ViewContext view;
        System.Collections.Generic.IReadOnlyList<FilmShot> shots;
        ModelSet own, ships;
        UiRoot root;
        FilmCaption caption;
        FilmStage stage;
        FilmClock clock;
        int shown, strip;
        bool froze;

        public bool Playing => clock != null;
        /// <summary>The film's shots, first to last.</summary>
        public System.Collections.Generic.IReadOnlyList<FilmShot> Film => shots;
        /// <summary>The shot on screen, 0 for the first; -1 when no film plays.</summary>
        public int Shot => Playing ? clock.Shot : -1;
        /// <summary>How many things stand on the stage (the tests read it).</summary>
        public int Things => stage?.Things ?? 0;
        public UiRoot Root => root;

        public static IntroView Start(ViewContext view)
        {
            var self = new GameObject("Intro").AddComponent<IntroView>();
            self.view = view;
            self.shots = view.Data.Get(FilmShot.Topic());
            var device = DeviceSave.Enabled;
            var asked = (Application.absoluteURL ?? "").Contains(Ask);
            var automated = Application.isEditor || Application.isBatchMode || Driven();
            if (IntroPlan.Plays(device, device && DeviceSave.Text != null, PlayerPrefs.GetInt(SeenKey, 0) != 0, automated, asked)) self.Play();
            return self;
        }

        /// <summary>A tool drives the browser (tools/play.js, a test runner).</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        static bool Driven() => GD_IntroDriven() != 0;

        [DllImport("__Internal")] static extern int GD_IntroDriven();
#else
        static bool Driven() => false;
#endif

        /// <summary>Starts the film from its first shot.</summary>
        public void Play()
        {
            if (Playing || shots.Count == 0) return;
            own = Resources.Load<ModelSet>(Models);
            ships = Resources.Load<ModelSet>(ModelSet.Ships);
            if (!own || !ships) { Debug.LogError($"Intro: Resources/{Models}.asset or {ModelSet.Ships}.asset is missing: run IntroSetup (Features/Intro/Editor)"); return; }
            var seconds = new float[shots.Count];
            for (var i = 0; i < seconds.Length; i++) seconds[i] = shots[i].Seconds;
            clock = new FilmClock(seconds);
            froze = !view.Driver.Frozen;
            view.Driver.Freeze();   // the world waits: nothing moves, nothing attacks
            if (view.Pointer) view.Pointer.LetGo();
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            if (Application.isPlaying) UiRoot.EnsureEventSystem();   // the screen over the game must catch its presses
            root = UiRoot.Create("Intro", Order, transform);
            caption = new FilmCaption(root);
            root.Resized += Layout;
            Layout();
        }

        /// <summary>Ends the whole film now.</summary>
        public void Skip()
        {
            if (!Playing) return;
            clock.Skip();
            Stop();
        }

        /// <summary>Lets the film run on (Update does it; the editor's tests have no frames).</summary>
        public void Advance(float seconds)
        {
            if (!Playing) return;
            clock.Advance(seconds);
            if (clock.Done) Stop(); else Frame();
        }

        /// <summary>A moment of a shot (the editor's pictures).</summary>
        public void Seek(int shot, float time)
        {
            if (!Playing) return;
            clock.Seek(shot, time);
            Frame();
        }

        /// <summary>Draws the film's canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            if (!root) return;
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            Frame();
        }

        /// <summary>Makes the stage and the parts over it for the screen's shape.</summary>
        void Layout()
        {
            if (!Playing) return;
            strip = caption.StripHeight(shots);
            stage?.Dispose();
            var set = own;
            var all = ships;
            stage = FilmStage.Make(view, Mathf.RoundToInt(root.FullWidth * root.Scale), Mathf.RoundToInt((root.FullHeight - strip) * root.Scale), root.Big ? PhoneLongest : Longest,
                id => set.Find(id) ? set.Find(id) : all.Find(id), set.parts ? set.parts : all.parts);
            if (stage == null) { Debug.LogError("Intro: no picture layer is free"); Stop(); return; }
            caption.Layout(stage.Texture, strip);
            shown = -1;
            Frame();
        }

        void Frame()
        {
            if (!Playing || stage == null) return;
            var shot = shots[clock.Shot];
            if (shown != clock.Shot)
            {
                shown = clock.Shot;   // a hard cut
                stage.Build(shot);
                caption.Words(shot, shown, shots.Count, strip);
            }
            stage.Pose(clock.Time);
            if (shot.Stamp != null) caption.Stamp(clock.Time - shot.StampAt);
        }

        void Update()
        {
            if (!Playing) return;
            if (Pressed()) Skip();
            else Advance(Mathf.Min(Time.unscaledDeltaTime, .1f));   // the first frames of a start can be long: no shot is lost to them
        }

        static bool Pressed()
        {
            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame) return true;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
            var keys = Keyboard.current;
            return keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame);
        }

        /// <summary>Takes the film down and lets the game go on. The canvas is destroyed, not emptied first: while playing it stands to the end of the frame, so the press that skipped lands on it and not on a key under it.</summary>
        void Stop()
        {
            if (clock == null) return;
            clock = null;
            stage?.Dispose();
            stage = null;
            caption?.Release();
            caption = null;
            if (root) { root.Resized -= Layout; ModelTint.Remove(root.gameObject); }
            root = null;
            if (froze && view.Driver) view.Driver.Thaw();
            froze = false;
        }

        void OnDestroy()
        {
            stage?.Dispose();
            caption?.Release();
        }
    }
}
