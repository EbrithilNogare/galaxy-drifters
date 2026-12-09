using System.Collections.Generic;
using UnityEngine;

namespace GD.App.View
{
    /// <summary>Composition root, the only object in Boot.unity. For now (Unity spike) it draws one ship:
    /// the ship's own .glb, with every empty node "part:name#n" filled by a copy of "part:name" from parts.glb.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] GameObject ship;
        [SerializeField] GameObject parts;

        public GameObject Ship => ship;
        public GameObject Parts => parts;

        void Start()
        {
            Show();
            Debug.Log($"game_ready ship={ship.name}");
        }

        /// <summary>Spawns the ship, its parts, a sun and the camera; returns the camera.</summary>
        public Camera Show()
        {
            var body = Instantiate(ship);
            body.name = ship.name;
            FillParts(body, parts);
            Light();
            return Frame(body);
        }

        /// <summary>Puts a copy of the library part into every "part:name#n" node; returns how many.</summary>
        public static int FillParts(GameObject body, GameObject library)
        {
            var byName = new Dictionary<string, GameObject>();
            foreach (var t in library.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("part:") && !t.name.Contains("#")) byName[t.name] = t.gameObject;

            var placed = 0;
            foreach (var node in body.GetComponentsInChildren<Transform>(true))
            {
                var hash = node.name.IndexOf('#');
                if (!node.name.StartsWith("part:") || hash < 0) continue;
                if (!byName.TryGetValue(node.name[..hash], out var part))
                {
                    Debug.LogWarning($"{body.name}: no {node.name[..hash]} in parts.glb");
                    continue;
                }
                var copy = Instantiate(part, node, false);
                copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.transform.localScale = Vector3.one;
                placed++;
            }
            return placed;
        }

        static void Light()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            sun.intensity = 1.2f;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.2f);
        }

        /// <summary>Camera above and a little behind (south of) the ship, 24° from straight down, north up.</summary>
        static Camera Frame(GameObject body)
        {
            var bounds = new Bounds(body.transform.position, Vector3.zero);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);

            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.035f, 0.045f);
            cam.fieldOfView = 40f;
            cam.transform.rotation = Quaternion.Euler(90f - 24f, 0f, 0f);
            var distance = bounds.extents.magnitude / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.1f;
            cam.transform.position = bounds.center - cam.transform.forward * distance;
            cam.nearClipPlane = Mathf.Max(0.1f, distance * 0.05f);
            cam.farClipPlane = distance * 4f;
            return cam;
        }
    }
}
