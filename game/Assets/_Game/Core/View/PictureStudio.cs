using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Core.View
{
    /// <summary>What every menu 3D picture (<see cref="ShipPicture"/>: the Trade hall, the Lab, the Fit screen, the Garage) is drawn with: the picture's pixels are the screen's pixels, so it is drawn at full resolution whatever the
    /// player's 3D quality is. The Settings' quality (data/graphics.json qualityScales: 0.8 on a phone, 0.65 on Low) is the render pipeline asset's render scale, which URP applies to every camera, also one that draws into a
    /// render texture: the picture was drawn at 65 to 80 % of its texture and stretched, and every plate's words and model's edges smeared. A picture is drawn when something changes, not every frame, so full resolution costs little.
    /// A picture's camera is added here when it is made (<see cref="Add"/>); the render scale is 1 only while that camera draws.</summary>
    public static class PictureStudio
    {
        static readonly HashSet<Camera> Cameras = new HashSet<Camera>();
        static readonly Dictionary<Camera, (System.Action Before, System.Action After)> Rounds = new Dictionary<Camera, (System.Action, System.Action)>();
        static float saved = -1f;

        public static void Add(Camera camera)
        {
            if (!camera) return;
            if (Cameras.Count == 0) { RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; }
            Cameras.Add(camera);
        }

        /// <summary>What to do right before and right after an added camera draws (a room's own light): the pipeline may draw later in the frame than <see cref="Camera.Render"/> is called.</summary>
        public static void Around(Camera camera, System.Action before, System.Action after) => Rounds[camera] = (before, after);

        public static void Remove(Camera camera)
        {
            Rounds.Remove(camera);
            if (!Cameras.Remove(camera) || Cameras.Count > 0) return;
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
        }

        static void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (Rounds.TryGetValue(camera, out var round)) round.Before();
            if (!Cameras.Contains(camera) || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset asset || Mathf.Approximately(asset.renderScale, 1f)) return;
            saved = asset.renderScale;
            asset.renderScale = 1f;
        }

        static void End(ScriptableRenderContext context, Camera camera)
        {
            if (Rounds.TryGetValue(camera, out var round)) round.After();
            if (saved < 0f || !Cameras.Contains(camera) || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset asset) return;
            asset.renderScale = saved;
            saved = -1f;
        }
    }
}
