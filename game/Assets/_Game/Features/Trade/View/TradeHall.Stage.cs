using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Trade.View
{
    /// <summary>What the hall gets in code on top of place_trade.glb so the goods read and the platforms say what they are: two small lamps over a platform that has a module (a key from the camera's side and a cool rim from
    /// behind, the one rule of data/lights.json); a platform with nothing for sale is switched off (no lamp, its plate a blank dark board); the picked one has a cyan light round its deck and a stronger lamp.</summary>
    sealed partial class TradeHall
    {
        const float KeyBoost = 1.8f, RimBoost = 1.2f, LampRange = 3.8f, PickedBoost = 1.7f;
        /// <summary>The light round a picked deck: how far it reaches in from the deck's edge and over it, and how high it lies (metres).</summary>
        const float RingIn = .5f, RingOut = .9f, RingUp = .12f;

        readonly GameObject[] rigs = new GameObject[Slots], rings = new GameObject[Slots];
        readonly Material[] faces = new Material[Slots];
        readonly LampTuning lampTuning;
        Mesh ringMesh;
        Material blank;

        void BuildStage(Material glow)
        {
            blank = FindMaterial("metal_black");
            ringMesh = Border(PlatformWide / 2f - RingIn, PlatformDeep / 2f - RingIn, PlatformWide / 2f + RingOut, PlatformDeep / 2f + RingOut);
            for (var i = 0; i < Slots; i++)
            {
                if (!anchors[i]) continue;
                if (PlateFace(i) is { } face) faces[i] = face.sharedMaterial;
                rigs[i] = Rig(i, anchors[i].position, room.lossyScale.x);
                rings[i] = Ring(i, glow);
            }
        }

        GameObject Ring(int slot, Material glow)
        {
            var go = new GameObject("Picked " + slot, typeof(MeshFilter), typeof(MeshRenderer)) { layer = picture.Layer };
            go.transform.SetParent(pivots[slot], false);
            go.transform.SetPositionAndRotation(anchors[slot].position + Vector3.up * (RingUp * Metre), Quaternion.LookRotation(Back(), Vector3.up));
            go.transform.localScale = Vector3.one / CellMetres;
            go.GetComponent<MeshFilter>().sharedMesh = ringMesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = glow;
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return go;
        }

        /// <summary>A key lamp and a rim lamp over a platform, off until a module stands on it.</summary>
        GameObject Rig(int slot, Vector3 at, float cell)
        {
            var go = new GameObject("Lamps " + slot) { layer = picture.Layer };
            go.transform.SetParent(pivots[slot], false);
            go.transform.position = at;
            var toward = -Back();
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

        readonly bool[] lit = new bool[Slots];

        /// <summary>The lamps of a platform: on over goods, and only on the side the camera looks at (a camera draws at most 32 lamps on the web).</summary>
        void Shine(int slot)
        {
            var on = lit[slot] && SideOf(slot) == Lighted;
            if (rigs[slot] && rigs[slot].activeSelf != on) { rigs[slot].SetActive(on); dirty = 2; }
            if (lamps.At("light_cool_" + slot) is { } cool) cool.enabled = on;
        }

        /// <summary>A platform with goods has its lamps on and its yellow plate; an empty one is dark with a blank plate.</summary>
        void Lit(int slot, bool goods)
        {
            lit[slot] = goods;
            Shine(slot);
            if (PlateFace(slot) is { } face) face.sharedMaterial = goods || !blank ? faces[slot] : blank;
        }

        /// <summary>Marks the platform the player picked (-1: none).</summary>
        public void Mark(int picked)
        {
            for (var i = 0; i < Slots; i++)
            {
                if (!rings[i] || rings[i].activeSelf == (i == picked)) continue;
                rings[i].SetActive(i == picked);
                foreach (var light in rigs[i].GetComponentsInChildren<Light>(true)) light.intensity *= i == picked ? PickedBoost : 1f / PickedBoost;
                dirty = 2;
            }
        }

        /// <summary>A material of the hall by its name (the finished copy the renderers hold), or null.</summary>
        Material FindMaterial(string name)
        {
            foreach (var r in room.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && m.name == name) return m;
            return null;
        }

        /// <summary>A flat frame in the xz plane facing up, between two rectangles given by half their sides.</summary>
        static Mesh Border(float inX, float inZ, float outX, float outZ)
        {
            var v = new Vector3[8]; var normals = new Vector3[8]; var t = new int[24];
            for (var k = 0; k < 4; k++)
            {
                float sx = k == 0 || k == 3 ? -1f : 1f, sz = k < 2 ? -1f : 1f;   // round the corners, anticlockwise seen from above
                v[2 * k] = new Vector3(sx * inX, 0f, sz * inZ); v[2 * k + 1] = new Vector3(sx * outX, 0f, sz * outZ);
                normals[2 * k] = normals[2 * k + 1] = Vector3.up;
                int a = 2 * k, b = 2 * ((k + 1) % 4), o = 6 * k;
                t[o] = a; t[o + 1] = b; t[o + 2] = b + 1; t[o + 3] = a; t[o + 4] = b + 1; t[o + 5] = a + 1;   // clockwise seen from above: the front face looks up
            }
            return new Mesh { name = "Trade picked", vertices = v, normals = normals, triangles = t };
        }

        void DisposeStage()
        {
            if (ringMesh) Scrap.Kill(ringMesh);
        }
    }
}
