using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Lab.View
{
    /// <summary>The big screen that comes down from the ceiling with the chosen machine's card (the user's pick, card lab-displays): a frame with its back and two arms in the room's own materials, square to the camera and in front of
    /// everything, so the card's words and keys (<see cref="LabScreen"/>, plain GUI) lie exactly on its face.</summary>
    sealed class LabBoard : IDisposable
    {
        readonly LabPicture picture;
        readonly GameObject go;
        readonly Mesh mesh;
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int>[] tri = { new List<int>(), new List<int>(), new List<int>() };   // frame, back and arms, lamp
        Rect at;

        public bool Shown => go.activeSelf;

        public LabBoard(LabPicture picture)
        {
            this.picture = picture;
            mesh = new Mesh { name = "Lab board", hideFlags = HideFlags.HideAndDontSave };
            go = new GameObject("Lab board") { layer = picture.Layer };
            go.transform.SetParent(picture.Room, false);   // it goes with the room; its numbers are the world's
            go.transform.localScale = Vector3.one / picture.Room.lossyScale.x;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { picture.Material("deck", "metal_black"), picture.Material("metal_black"), picture.Material("furn_yellow", "hazard") };
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            go.SetActive(false);
        }

        public void Hide() { if (!Shown) return; go.SetActive(false); picture.Touch(); }

        /// <summary>Hangs the screen round <paramref name="face"/> (the card, in shares of the picture from the top left), its frame <paramref name="rim"/> of the picture's height wide.</summary>
        public void Show(Rect face, float rim)
        {
            if (Shown && face == at) return;
            at = face;
            var cam = picture.Camera;
            float depth = cam.nearClipPlane * 1.12f, tall = 2f * depth * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f), wide = tall * cam.aspect;
            Vector2 P(float x, float y) => new Vector2((x - 0.5f) * wide, (0.5f - y) * tall);
            var a = P(face.xMin, face.yMax); var b = P(face.xMax, face.yMin); var e = rim * tall; var top = P(0f, -0.1f).y;
            v.Clear(); foreach (var t in tri) t.Clear();
            float back = depth + e * 2.2f;
            Box(1, a.x - e * 0.4f, a.y - e * 0.4f, b.x + e * 0.4f, b.y + e * 0.4f, depth + e * 0.5f, back);   // the back: dark behind the card
            Box(0, a.x - e, a.y - e, a.x, b.y + e, depth, back * 1.002f); Box(0, b.x, a.y - e, b.x + e, b.y + e, depth, back * 1.002f);   // the frame
            Box(0, a.x, b.y, b.x, b.y + e, depth, back * 1.002f); Box(0, a.x, a.y - e, b.x, a.y, depth, back * 1.002f);
            float w = b.x - a.x, arm = e * 0.9f;
            foreach (var s in new[] { 0.2f, 0.8f })   // the arms up into the ceiling, a collar where each holds the frame
            {
                var x = a.x + w * s;
                Box(1, x - arm / 2f, b.y + e, x + arm / 2f, Mathf.Max(top, b.y + e * 2f), depth + e * 0.8f, depth + e * 1.6f);
                Box(0, x - arm, b.y + e, x + arm, b.y + e * 1.7f, depth + e * 0.4f, depth + e * 1.9f);
            }
            Box(2, a.x + w * 0.35f, a.y - e * 0.72f, a.x + w * 0.65f, a.y - e * 0.42f, depth - e * 0.06f, depth + e * 0.1f);   // a mark on the lower edge
            mesh.Clear();
            mesh.SetVertices(v); mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(tri[i], i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            go.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            go.SetActive(true);
            picture.Touch();
        }

        /// <summary>A box between two corners of the camera's plane and two depths, each side with its own corners (flat shaded).</summary>
        void Box(int part, float x0, float y0, float x1, float y1, float z0, float z1)
        {
            Vector3 C(int i) => new Vector3((i & 1) == 0 ? x0 : x1, (i & 2) == 0 ? y0 : y1, (i & 4) == 0 ? z0 : z1);
            foreach (var f in Faces)
            {
                var n = v.Count;
                foreach (var c in f) v.Add(C(c));
                tri[part].AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
        }

        static readonly int[][] Faces = { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 }, new[] { 2, 6, 7, 3 }, new[] { 0, 1, 5, 4 } };

        public void Dispose()
        {
            if (Application.isPlaying) { UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(mesh); }
            else { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(mesh); }
        }
    }
}
