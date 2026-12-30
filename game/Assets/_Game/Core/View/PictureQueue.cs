using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Core.View
{
    /// <summary>The small model pictures of a screen (the Garage's ship keys, the order cards of Missions): each is drawn once by a <see cref="ShipPicture"/> while the screen is open and then kept as a texture.
    /// An image asks for its picture (<see cref="Show"/>) and appears a frame or two later; as many are drawn at once as there are free layers, one left for another screen.</summary>
    public sealed class PictureQueue : IDisposable
    {
        readonly Dictionary<string, RenderTexture> drawn = new Dictionary<string, RenderTexture>();
        readonly List<(string key, Func<ShipPicture> make)> asked = new List<(string, Func<ShipPicture>)>();
        readonly List<(string key, ShipPicture picture, int frames)> drawing = new List<(string, ShipPicture, int)>();
        readonly Dictionary<string, List<RawImage>> waiting = new Dictionary<string, List<RawImage>>();

        /// <summary>True while a picture is still to be drawn.</summary>
        public bool Busy => asked.Count > 0 || drawing.Count > 0;

        /// <summary>Puts the picture <paramref name="key"/> on the image; the first time it is made by <paramref name="make"/> (null: no layer was free, it is asked again).</summary>
        public void Show(RawImage image, string key, Func<ShipPicture> make)
        {
            if (drawn.TryGetValue(key, out var texture) && texture) { image.texture = texture; return; }
            image.enabled = false;   // shown once its picture is drawn (a frame or two)
            if (!waiting.TryGetValue(key, out var list))
            {
                waiting[key] = list = new List<RawImage>();
                asked.Add((key, make));
            }
            list.Add(image);
            if (!Application.isPlaying) Next();   // the editor's pictures and tests run no Update: draw now (their own frame passes before the picture is taken)
        }

        /// <summary>One frame of drawing: a picture is drawn in two frames and kept in the third (the pipeline draws what a camera asked for later in the frame, and a new camera's first picture may come out empty),
        /// then as many new ones start as there are free layers, one kept for a picture of another screen.</summary>
        public void Next()
        {
            for (var i = drawing.Count - 1; i >= 0; i--)
            {
                var (key, picture, frames) = drawing[i];
                if (frames < 1) { if (ShipPicture.CanDraw) picture.Camera.Render(); drawing[i] = (key, picture, frames + 1); continue; }
                drawing.RemoveAt(i);
                var texture = drawn[key] = picture.Keep();
                if (waiting.TryGetValue(key, out var images)) foreach (var image in images) if (image) { image.texture = texture; image.enabled = true; }
                waiting.Remove(key);
            }
            while (asked.Count > 0 && ShipPicture.Free > 1)
            {
                var picture = asked[0].make();
                if (picture == null) break;
                drawing.Add((asked[0].key, picture, 0));
                asked.RemoveAt(0);
            }
        }

        /// <summary>Draws all that is asked for now (the editor's pictures, which run no frames).</summary>
        public void Finish() { for (var i = 0; i < 60 && Busy; i++) Next(); }

        public void Dispose()
        {
            foreach (var (_, picture, _) in drawing) picture.Dispose();
            foreach (var t in drawn.Values) if (t) { t.Release(); Scrap.Kill(t); }
            drawing.Clear(); drawn.Clear(); asked.Clear(); waiting.Clear();
        }
    }
}
