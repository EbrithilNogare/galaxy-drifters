using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Mining.View;
using UnityEditor;
using UnityEngine;

namespace GD.Features.Mining.Editor
{
    /// <summary>Every ore rock in its three sizes beside a Nano, for <c>node tools/unity.js shot</c>: out/unity/ores.png (as seen in flight) and ores-near.png (the middle size close up, tier 1 to 5) and ores-taken.png (the same nearly emptied).</summary>
    public static class OreShot
    {
        [SnapshotShot(13)]
        public static void Take(GameRoot root, Camera cam)
        {
            var ores = GameData.Load().Get(Resource.Topic()).Where(r => r.Src == Resource.Asteroid).ToList();
            var set = Resources.Load<ModelSet>(MiningView.Models);
            var made = new List<GameObject>();
            var spot = new Vector3(3000f, 0f, 3000f);
            RockView Put(Resource ore, int cells, Vector3 at)
            {
                ColorUtility.TryParseHtmlString(ore.Color, out var glow);
                var rock = RockView.Create(7, set.Find($"ore_{ore.Look}_{cells}"), glow, set.Find("piece_ore"), new[] { set.Find("stone_a") });
                WorldLook.Finish(rock.Root.gameObject);
                rock.Root.position = at;
                rock.Update(0f, -1f, at);
                made.Add(rock.Root.gameObject);
                return rock;
            }
            void Clear() { foreach (var g in made) Object.DestroyImmediate(g); made.Clear(); }

            var fwd = cam.transform.forward; var back = cam.transform.position; var near = cam.nearClipPlane;
            var high = -back.y / fwd.y;
            for (int i = 0; i < ores.Count; i++)
                for (int cells = 2; cells <= 4; cells++) Put(ores[i], cells, spot + new Vector3((i - 4.5f) * 7f, 0f, (cells - 3) * -7f - 2f));
            var ship = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Models/Ships/nano.glb"));
            WorldLook.Finish(ship); ship.transform.position = spot + new Vector3(0f, 0f, 14f); made.Add(ship);
            cam.transform.position = spot - fwd * high;
            Snapshot.Render(cam, 1920, 1080, "ores");
            Clear();
            for (int i = 0; i < ores.Count; i++) Put(ores[i], 3, spot + new Vector3((i % 5 - 2) * 4f, 0f, i < 5 ? 2.2f : -2.2f));
            cam.transform.position = spot - fwd * 17f; cam.nearClipPlane = 0.05f;
            Snapshot.Render(cam, 1920, 1080, "ores-near");
            Clear();
            for (int i = 0; i < ores.Count; i++) { var at = spot + new Vector3((i % 5 - 2) * 4f, 0f, i < 5 ? 2.2f : -2.2f); Put(ores[i], 3, at).Update(0f, 0.36f, at + new Vector3(0f, 0f, 30f)); }
            Snapshot.Render(cam, 1920, 1080, "ores-taken");
            Clear();
            cam.transform.position = back; cam.nearClipPlane = near;
        }
    }
}
