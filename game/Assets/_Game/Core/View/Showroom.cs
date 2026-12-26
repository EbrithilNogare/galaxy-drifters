using System;
using GD.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GD.Core.View
{
    /// <summary>The Showroom round a menu's 3D picture of a room (<see cref="StageTuning"/>, Art/Shaders/GDStage.hlsl): before the picture's camera draws, a second camera looks from the lamp (how far it sees gives the shadows) and a third from under the
    /// floor (what the floor mirrors). The numbers are set only while these cameras draw, so the game's own picture never sees them. The cost is three drawings of the room each time the picture changes, none otherwise.</summary>
    public sealed class Showroom : IDisposable
    {
        const int MapSide = 1024;
        static readonly int StageId = Shader.PropertyToID("_GDStage"), ShadeId = Shader.PropertyToID("_GDStageShade"), PoolId = Shader.PropertyToID("_GDStagePool"), FloorId = Shader.PropertyToID("_GDStageFloor"),
            LampId = Shader.PropertyToID("_GDStageLamp"), MapId = Shader.PropertyToID("_GDStageMap"), MirrorId = Shader.PropertyToID("_GDStageMirror");

        /// <summary>Whether floors mirror: off at the lowest 3D quality (Settings), which saves the third drawing of the room.</summary>
        public static bool Mirrors { get; set; } = true;

        readonly Camera camera, lamp, mirror;
        readonly RenderTexture map, glass;
        readonly StageTuning stage;
        readonly Action before, after;
        readonly Vector3 toLamp, toRim;
        readonly Matrix4x4 toMap;
        readonly Vector4 pool, shade;
        readonly float floor, thick;

        /// <summary>Lights the room in <paramref name="box"/> whose floor is at the height <paramref name="floor"/>; the pool of light lies round <paramref name="middle"/>. The picture's camera must be where it stays.
        /// <paramref name="before"/> and <paramref name="after"/>: what the screen itself does round each drawing of the room (its own small lamps on and off).</summary>
        public Showroom(ShipPicture picture, LightTuning light, Bounds box, float floor, Vector3 middle, Action before = null, Action after = null)
        {
            (camera, stage, this.floor, this.before, this.after) = (picture.Camera, light.Paint.Stage, floor, before, after);
            var back = camera.transform.forward; back.y = 0f; back.Normalize();
            var right = Vector3.Cross(Vector3.up, back);
            Vector3 Way(float[] w) => (right * w[0] + Vector3.up * w[1] - back * w[2]).normalized;
            toLamp = Way(stage.From); toRim = Way(stage.RimFrom);
            var wide = Mathf.Abs(Vector3.Dot(box.size, right));
            thick = wide * .004f;

            var reach = box.extents.magnitude;
            map = new RenderTexture(MapSide, MapSide, 24, RenderTextureFormat.Depth) { name = "Showroom shadows", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            lamp = Eye("Showroom lamp", map);
            lamp.orthographic = true; lamp.orthographicSize = reach; lamp.nearClipPlane = .01f; lamp.farClipPlane = reach * 2f + .02f;
            lamp.transform.SetPositionAndRotation(box.center + toLamp * (reach + .01f), Quaternion.LookRotation(-toLamp, back));
            toMap = Matrix4x4.TRS(Vector3.one * .5f, Quaternion.identity, Vector3.one * .5f) * lamp.projectionMatrix * lamp.worldToCameraMatrix;
            var at = toMap.MultiplyPoint(middle);
            pool = new Vector4(at.x, at.y, stage.Pool * wide / (2f * reach), stage.PoolSoft);
            shade = new Vector4(stage.Blur * wide / (2f * reach), wide * .0025f / (2f * reach), stage.Least, wide / 25f);

            glass = new RenderTexture(Mathf.Max(64, picture.Texture.width / 2), Mathf.Max(64, picture.Texture.height / 2), 24, RenderTextureFormat.DefaultHDR) { name = "Showroom floor", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            mirror = Eye("Showroom mirror", glass);

            PictureStudio.Around(camera, () => Light(Mirrors ? stage.Mirror : 0f), Dark);
            PictureStudio.Around(mirror, () => { GL.invertCulling = true; Light(0f); }, () => { GL.invertCulling = false; Dark(); });
        }

        Camera Eye(string name, RenderTexture into)
        {
            var eye = new GameObject(name).AddComponent<Camera>();
            eye.enabled = false;
            eye.cullingMask = camera.cullingMask;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.allowMSAA = false;
            eye.targetTexture = into;
            eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            PictureStudio.Add(eye);
            return eye;
        }

        /// <summary>Draws the picture: the lamp's view, the floor's, then the room.</summary>
        public void Draw()
        {
            lamp.Render();
            if (Mirrors) Reflect();
            camera.Render();
        }

        void Reflect()
        {
            var turned = Matrix4x4.identity;
            turned.m11 = -1f; turned.m13 = 2f * floor;
            var place = camera.transform.position;
            mirror.transform.SetPositionAndRotation(new Vector3(place.x, 2f * floor - place.y, place.z), camera.transform.rotation);   // the pipeline reads the eye's place from here
            mirror.fieldOfView = camera.fieldOfView; mirror.aspect = camera.aspect; mirror.nearClipPlane = camera.nearClipPlane; mirror.farClipPlane = camera.farClipPlane;
            mirror.worldToCameraMatrix = camera.worldToCameraMatrix * turned;
            Vector3 on = mirror.worldToCameraMatrix.MultiplyPoint(new Vector3(0f, floor + thick, 0f)), up = mirror.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            mirror.projectionMatrix = camera.projectionMatrix;
            mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(up.x, up.y, up.z, -Vector3.Dot(on, up)));   // nothing under the floor
            mirror.Render();
        }

        void Light(float mirrors)
        {
            before?.Invoke();
            WorldLook.Dim(stage.Ambient, 1f, stage.Reflect);
            PaintLook.Stage(stage, toLamp, toRim);
            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalTexture(MirrorId, mirrors > 0f ? glass : (Texture)Texture2D.blackTexture);
            Shader.SetGlobalMatrix(LampId, toMap);
            Shader.SetGlobalVector(StageId, new Vector4(1f, stage.Lamps, floor, thick));
            Shader.SetGlobalVector(ShadeId, shade);
            Shader.SetGlobalVector(PoolId, pool);
            Shader.SetGlobalVector(FloorId, new Vector4(mirrors, stage.MirrorBlur, stage.Floor, stage.Outside));
        }

        void Dark()
        {
            Shader.SetGlobalVector(StageId, Vector4.zero);
            Shader.SetGlobalTexture(MapId, Texture2D.blackTexture);   // never bound while the lamp's or the floor's camera draws into it: WebGL drops such a drawing, though the shader does not read it
            Shader.SetGlobalTexture(MirrorId, Texture2D.blackTexture);
            PaintLook.Unstage();
            WorldLook.Undim();
            after?.Invoke();
        }

        public void Dispose()
        {
            foreach (var eye in new[] { lamp, mirror })
            {
                if (!eye) continue;
                PictureStudio.Remove(eye);
                eye.targetTexture = null;
                Scrap.Kill(eye.gameObject);
            }
            foreach (var t in new[] { map, glass }) if (t) { t.Release(); Scrap.Kill(t); }
        }
    }
}
