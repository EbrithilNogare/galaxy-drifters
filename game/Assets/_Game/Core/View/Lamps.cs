using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The lamps of a model on a screen that shows an inside (decisions 2026-12-18; the Lab picture and the Fit screen's decks, never in flight): a real-time point light, no shadows, at every anchor
    /// light_&lt;kind&gt;_&lt;n&gt; under a root, of its kind's colour and range (Core.Sim's <see cref="LampTuning"/>, data/lights.json), intensity by the one rule. URP's Forward+ (Editor/LookSetup) lights them
    /// with the cluster loop of GD/Model and URP's own shaders. Each light is a child of its anchor, so a hidden part of the model (a lab stack of another level) takes its lamp with it, and the lamps go
    /// when the model goes; <see cref="Dispose"/> removes them sooner. A lamp kind the data lacks is skipped. The owner (a screen's picture) decides when they are on.</summary>
    public sealed class Lamps : IDisposable
    {
        public const string Prefix = "light_";

        readonly List<(Light light, string kind, string tag)> made = new List<(Light, string, string)>();

        public int Count => made.Count;

        /// <summary>The most lights URP's Forward+ draws for one camera here: 32 on web and phones, 16 on low-end GLES 3.0, 256 on desktop.</summary>
        public static int MostPerCamera => UnityEngine.Rendering.Universal.UniversalRenderPipeline.maxVisibleAdditionalLights;

        /// <summary>Lamps at the anchors under <paramref name="root"/>, the model built at <paramref name="cellWorld"/> world units a cell, on <paramref name="layer"/>. URP's Forward+ draws at most
        /// <paramref name="most"/> lights a camera (32 on web and phones): in a root with more anchors the closest two of a kind become one lamp between them, as strong as both, until that many are left, so no room goes dark. All are on.</summary>
        public static Lamps Of(DataSet data, Transform root, float cellWorld, int layer, int most = int.MaxValue) => new Lamps(LampTuning.Of(data), root, cellWorld, layer, most);

        Lamps(LampTuning tuning, Transform root, float cellWorld, int layer, int most)
        {
            var anchors = new List<(Transform anchor, LampTuning.Kind kind, string tag)>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                var parts = t.name.Split('_');   // light, kind, then the number (a lab tank: light_gas_<gas>_<level>)
                if (parts.Length < 3 || tuning.Of(parts[1]) is not { } kind) continue;
                anchors.Add((t, kind, parts[2]));
            }
            foreach (var (places, kind, tag) in Joined(anchors, most))
            {
                var go = new GameObject("lamp " + places[0].name) { layer = layer };
                go.transform.SetParent(places[0], false);
                if (places.Count > 1) go.transform.position = Middle(places);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = ColorUtility.TryParseHtmlString(kind.Colour, out var c) ? c : Color.white;
                light.range = tuning.Range(kind, cellWorld);
                light.intensity = tuning.Intensity(light.range) * places.Count;
                light.shadows = LightShadows.None;
                made.Add((light, kind.Name, tag));
            }
        }

        /// <summary>The anchors as at most <paramref name="most"/> lamps: one each, or groups of near ones of the same kind.</summary>
        static List<(List<Transform> places, LampTuning.Kind kind, string tag)> Joined(List<(Transform anchor, LampTuning.Kind kind, string tag)> anchors, int most)
        {
            var lamps = new List<(List<Transform> places, LampTuning.Kind kind, string tag)>();
            foreach (var (anchor, kind, tag) in anchors) lamps.Add((new List<Transform> { anchor }, kind, tag));
            while (lamps.Count > most)
            {
                int a = -1, b = -1;
                var near = float.MaxValue;
                for (var i = 0; i < lamps.Count; i++)
                    for (var j = i + 1; j < lamps.Count; j++)
                    {
                        if (lamps[i].kind.Name != lamps[j].kind.Name) continue;
                        var apart = (Middle(lamps[i].places) - Middle(lamps[j].places)).sqrMagnitude * (lamps[i].places.Count + lamps[j].places.Count);   // small groups first: no lamp grows far stronger than the rest
                        if (apart < near) { near = apart; a = i; b = j; }
                    }
                if (a < 0) break;   // one of each kind is left
                lamps[a].places.AddRange(lamps[b].places);
                lamps.RemoveAt(b);
            }
            return lamps;
        }

        static Vector3 Middle(List<Transform> places)
        {
            var sum = Vector3.zero;
            foreach (var p in places) sum += p.position;
            return sum / places.Count;
        }

        /// <summary>Switches every lamp on or off.</summary>
        public void On(bool on)
        {
            foreach (var (light, _, _) in made) if (light) light.enabled = on;
        }

        /// <summary>Makes the lamps of a kind (or, <paramref name="but"/>, all the others) shine that many times as strong.</summary>
        public void Gain(string kind, float times, bool but = false)
        {
            foreach (var (light, k, _) in made) if (light && k == kind != but) light.intensity *= times;
        }

        /// <summary>The lamps of a kind whose name goes on with <paramref name="tag"/> (a lab tank's light_gas_&lt;gas&gt;_&lt;level&gt;: kind "gas", tag the gas) take this colour and are on or off.</summary>
        public void Tint(string kind, string tag, Color colour, bool on)
        {
            foreach (var (light, k, t) in made)
                if (light && k == kind && t == tag) { light.color = colour; light.enabled = on; }
        }

        /// <summary>The lights that are switched on and in a shown part of the model (the tests read it).</summary>
        public int Lit
        {
            get
            {
                var n = 0;
                foreach (var (light, _, _) in made) if (light && light.enabled && light.gameObject.activeInHierarchy) n++;
                return n;
            }
        }

        /// <summary>The light of an anchor of that name (the tests read it); null when none.</summary>
        public Light At(string anchor)
        {
            foreach (var (light, _, _) in made) if (light && light.transform.parent && light.transform.parent.name == anchor) return light;
            return null;
        }

        public void Dispose()
        {
            foreach (var (light, _, _) in made)
                if (light) { if (Application.isPlaying) UnityEngine.Object.Destroy(light.gameObject); else UnityEngine.Object.DestroyImmediate(light.gameObject); }
            made.Clear();
        }
    }
}
