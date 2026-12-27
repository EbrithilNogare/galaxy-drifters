using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Sol.View;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>Planets of the system the game stands in, near, for <c>node tools/unity.js shot</c> (out/unity/planet-*.png, 720 × 720): the backdrop itself in the game's own light, seen from where the camera is, only through a longer lens.</summary>
    public static class PlanetShot
    {
        [SnapshotShot(18)]
        public static void Take(GameRoot root, Camera cam)
        {
            Object.FindAnyObjectByType<SolView>()?.Draw();
            foreach (var id in new[] { "mars", "jupiter", "earth", "moon", "neptune" }) Near(cam, id, "planet-" + id);
        }

        /// <summary>One picture of the backdrop of that name.</summary>
        public static void Near(Camera cam, string id, string name)
        {
            var planet = GameObject.Find(id);
            if (!planet) { Debug.LogError($"PlanetShot: no backdrop \"{id}\""); return; }
            var box = ModelParts.BoundsOf(planet);
            var (rotation, lens) = (cam.transform.rotation, cam.fieldOfView);
            var way = box.center - cam.transform.position;
            cam.transform.rotation = Quaternion.LookRotation(way, Vector3.forward);
            cam.fieldOfView = 2.2f * Mathf.Rad2Deg * Mathf.Asin(Mathf.Min(.9f, Mathf.Max(box.extents.x, Mathf.Max(box.extents.y, box.extents.z)) / way.magnitude));
            Snapshot.Render(cam, 720, 720, name);
            cam.transform.rotation = rotation; cam.fieldOfView = lens;
        }
    }
}
