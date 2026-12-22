using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Intro.Sim;
using GD.Features.Intro.View;
using UnityEngine;

namespace GD.Features.Intro.Editor
{
    /// <summary>The intro film's pictures for <c>node tools/unity.js shot</c> (out/unity/intro-*.png): one of each shot on a desktop and on a phone, and the first and the last at 4:3.
    /// Needs IntroModels.asset (<see cref="IntroSetup"/>).</summary>
    public static class IntroShot
    {
        [SnapshotShot(300)]
        public static void Take(GameRoot root, Camera cam)
        {
            root = Object.FindAnyObjectByType<GameRoot>();   // pictures before this one opened the scene again: the game that is open now
            cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            var hud = Object.FindAnyObjectByType<HudView>();
            var intro = Object.FindAnyObjectByType<IntroView>();
            if (!hud || !intro) { Debug.LogError("Snapshot: no HudView or IntroView in the game"); return; }
            var seen = PlayerPrefs.GetInt(IntroView.SeenKey, 0);
            HudShot.Crisp(() =>
            {
                intro.Play();
                if (!intro.Playing) return;
                for (var i = 0; i < intro.Film.Count; i++)
                {
                    Picture(root, cam, hud, intro, i, 1920, 1080, false, "intro-" + (i + 1));
                    Picture(root, cam, hud, intro, i, 844, 390, true, "intro-phone-" + (i + 1));
                }
                Picture(root, cam, hud, intro, 0, 1024, 768, false, "intro-43-1");
                Picture(root, cam, hud, intro, intro.Film.Count - 1, 1024, 768, false, "intro-43-last");
                intro.Skip();
            });
            if (seen == 0) PlayerPrefs.DeleteKey(IntroView.SeenKey);
        }

        static void Picture(GameRoot root, Camera cam, HudView hud, IntroView intro, int shot, int width, int height, bool big, string name) =>
            HudShot.Take(root, cam, hud, width, height, big, name, h =>
            {
                intro.DrawThrough(h.Root.Canvas.worldCamera, width, height, big);
                intro.Seek(shot, Moment(intro.Film[shot]));
                foreach (var part in intro.Root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 5;   // the layer the GUI's picture camera draws
            });

        /// <summary>The moment that shows what the shot is about: its stamp down, else just after its first hit, else past its middle.</summary>
        static float Moment(FilmShot shot) =>
            shot.Stamp != null ? Mathf.Min(shot.Seconds, shot.StampAt + .6f) :
            shot.Blasts.Length > 0 ? Mathf.Min(shot.Seconds, shot.Blasts[0].Time + .12f) : shot.Seconds * .6f;
    }
}
