using GD.Core.View;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The two materials of the Universe's light, the dots (<see cref="MapStars"/>) and the lines (<see cref="MapLinks"/>). Their meshes are made once: the zoom and the breath of the dots are numbers the graphics card is given here.</summary>
    sealed class MapLight
    {
        static readonly int ZoomId = Shader.PropertyToID("_Zoom"), TurnId = Shader.PropertyToID("_Turn"), ScaleId = Shader.PropertyToID("_PixelsPerUnit"), TwinkleId = Shader.PropertyToID("_Twinkle");

        public readonly Material Stars, Links;

        public MapLight(float twinkle)
        {
            Stars = Make("MapStars"); Links = Make("MapLinks");
            Stars.SetFloat(TwinkleId, twinkle);
        }

        static Material Make(string shader) => new Material(Resources.Load<Shader>(shader)) { name = shader };

        /// <summary>Real pixels of the screen in one GUI unit.</summary>
        public void Pixels(float perUnit) => Stars.SetFloat(ScaleId, perUnit);

        /// <summary>How much larger the canvas is drawn than its meshes were made.</summary>
        public void Zoom(float zoom) { Stars.SetFloat(ZoomId, zoom); Links.SetFloat(ZoomId, zoom); }

        /// <summary>How many breaths the dots have taken.</summary>
        public void At(float breaths) => Stars.SetFloat(TurnId, Mathf.Repeat(breaths, 1f));

        public void Drop() { Scrap.Kill(Stars); Scrap.Kill(Links); }
    }
}
