using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Trade.View
{
    /// <summary>What the hall gets in code on top of place_trade.glb so the goods read (card #337): a blue-grey pad on every pedestal's top (the model's top is black, a dark module on it is a blob), two small lamps over a
    /// pedestal that has a module (a key from the camera's side and a cool rim from behind, the one rule of data/lights.json), and a floor-coloured ring laid over the floor ring of a pedestal that has nothing (that ring is lit
    /// geometry in the glb: a pedestal with no goods looks switched off).</summary>
    sealed partial class TradeHall
    {
        /// <summary>The model's metres in one cell (design/gdd-data.js art.scale.cell); the pad's and the cover's radii in metres.</summary>
        const float CellMetres = 7.27f, PadRadius = 6.2f, CoverIn = 9.4f, CoverOut = 11.8f, FloorBelowAnchor = 2.58f, PadLift = 2.2f, KeyBoost = 1.8f, RimBoost = 1.2f, LampRange = 3.8f;

        readonly GameObject[] pads = new GameObject[Slots], covers = new GameObject[Slots], rigs = new GameObject[Slots];
        readonly LampTuning lampTuning;
        Mesh padMesh, coverMesh;
        Material padMaterial;

        void BuildStage()
        {
            var floor = FindMaterial("deck");
            padMesh = Disc(0f, 1f, 32); padMesh.name = "Trade pad";
            coverMesh = Disc(CoverIn / PadRadius, CoverOut / PadRadius, 32); coverMesh.name = "Trade floor cover";
            var cell = room.lossyScale.x;
            var pad = PadMaterial(floor);
            for (var i = 0; i < Slots; i++)
            {
                if (!anchors[i]) continue;
                var a = anchors[i].position;
                pads[i] = Flat("Pad " + i, padMesh, pad, a, PadRadius);
                covers[i] = Flat("Floor cover " + i, coverMesh, floor, a + Vector3.down * (FloorBelowAnchor / CellMetres * cell - .15f / CellMetres * cell), PadRadius);
                rigs[i] = Rig(i, a, cell);
            }
        }

        /// <summary>A flat mesh of radius 1 grown to <paramref name="metres"/>, lying at <paramref name="at"/>, in the room and on the picture's layer.</summary>
        GameObject Flat(string name, Mesh mesh, Material material, Vector3 at, float metres)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = picture.Layer };
            go.transform.SetParent(room, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * (metres / CellMetres);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A key lamp and a rim lamp over a pedestal, off until a module stands on it.</summary>
        GameObject Rig(int slot, Vector3 at, float cell)
        {
            var go = new GameObject("Lamps " + slot) { layer = picture.Layer };
            go.transform.SetParent(room, false);
            go.transform.position = at;
            var toward = Vector3.ProjectOnPlane(-picture.Camera.transform.forward, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, toward);
            var hall = lampTuning.Of("hall");
            Lamp(go, "Key", at + (Vector3.up * 1.9f + toward * 1.7f - side * .6f) * cell, hall != null ? hall.Colour : "#ffffff", KeyBoost, cell);
            Lamp(go, "Rim", at + (Vector3.up * 1.5f - toward * 1.5f + side * 1.1f) * cell, "#bcd8ff", RimBoost, cell);
            go.SetActive(false);
            return go;
        }

        void Lamp(GameObject parent, string name, Vector3 at, string colour, float boost, float cell)
        {
            var go = new GameObject(name) { layer = picture.Layer };
            go.transform.SetParent(parent.transform, false);
            go.transform.position = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = ColorUtility.TryParseHtmlString(colour, out var c) ? c : Color.white;
            light.range = LampRange * cell;
            light.intensity = lampTuning.Intensity(light.range) * boost;
            light.shadows = LightShadows.None;
        }

        /// <summary>Lamps on and the floor ring free for a pedestal with a module; the other way for an empty one.</summary>
        void Lit(int slot, bool goods)
        {
            if (rigs[slot]) rigs[slot].SetActive(goods);
            if (covers[slot]) covers[slot].SetActive(!goods);
        }

        /// <summary>A material of the hall by its name (the finished copy the renderers hold), or the first one that is not a glow.</summary>
        Material FindMaterial(string name)
        {
            Material first = null;
            foreach (var r in room.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) continue;
                    if (m.name.StartsWith(name, System.StringComparison.Ordinal) && !m.name.StartsWith(name + "_", System.StringComparison.Ordinal)) return m;
                    first ??= m;
                }
            return first;
        }

        /// <summary>The floor's material as a lighter blue-grey copy: the pad a module stands on.</summary>
        Material PadMaterial(Material floor)
        {
            padMaterial = new Material(floor) { name = "Trade pad" };
            if (padMaterial.HasProperty("baseColorFactor")) { var c = padMaterial.GetColor("baseColorFactor"); padMaterial.SetColor("baseColorFactor", new Color(c.r * PadLift, c.g * PadLift, c.b * PadLift, c.a)); }
            return padMaterial;
        }

        /// <summary>A flat ring (inner radius 0: a disc) in the xz plane, facing up, radii in shares of 1.</summary>
        static Mesh Disc(float inner, float outer, int n)
        {
            var v = new Vector3[2 * n]; var t = new int[6 * n]; var normals = new Vector3[2 * n]; var uv = new Vector2[2 * n];
            for (var k = 0; k < n; k++)
            {
                var a = 2f * Mathf.PI * k / n;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[2 * k] = d * inner; v[2 * k + 1] = d * outer;
                normals[2 * k] = normals[2 * k + 1] = Vector3.up;
                uv[2 * k] = new Vector2(.5f, .5f); uv[2 * k + 1] = new Vector2(.5f + .5f * d.x, .5f + .5f * d.z);
                var j = (k + 1) % n;
                int a0 = 2 * k, a1 = 2 * k + 1, b0 = 2 * j, b1 = 2 * j + 1, o = 6 * k;
                t[o] = a0; t[o + 1] = b1; t[o + 2] = a1; t[o + 3] = a0; t[o + 4] = b0; t[o + 5] = b1;   // clockwise seen from above: the front face looks up
            }
            return new Mesh { vertices = v, normals = normals, uv = uv, triangles = t };
        }

        void DisposeStage()
        {
            if (padMesh) Scrap.Kill(padMesh);
            if (coverMesh) Scrap.Kill(coverMesh);
            if (padMaterial) Scrap.Kill(padMaterial);
        }
    }
}
