using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>Where a flat thing of a lair is drawn. The player's ship flies high above the plane and the camera leans, so a mark on a lower sheet would look nearer or further from the ship than the rule says. <see cref="Under"/> moves it along the
    /// camera's lean: seen at the ship, it is exactly where it hurts.</summary>
    static class LairPlace
    {
        /// <summary>The Sim's point drawn <paramref name="height"/> cells above the plane, in line with a ship drawn at <paramref name="ship"/> cells.</summary>
        public static Vector3 Under(Vec2 at, float height, float ship) => new Vector3(at.X, height, at.Y + (ship - height) * GameCamera.Back / GameCamera.Height);

        /// <summary>A flat square, <paramref name="reach"/> units of uv from its middle to a side, one unit of uv a cell of the object.</summary>
        public static Mesh Square(string name, float reach)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { new Vector3(-reach, 0f, -reach), new Vector3(-reach, 0f, reach), new Vector3(reach, 0f, reach), new Vector3(reach, 0f, -reach) };
            mesh.uv = new[] { new Vector2(-reach, -reach), new Vector2(-reach, reach), new Vector2(reach, reach), new Vector2(reach, -reach) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        public static MeshRenderer Sheet(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        public static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.magenta;
    }
}
