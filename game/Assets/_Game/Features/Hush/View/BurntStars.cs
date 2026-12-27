using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hush.Sim;
using UnityEngine;

namespace GD.Features.Hush.View
{
    /// <summary>The burned-out stars on the play plane, under everything that flies: black shells whose cracks hardly glow, until one wakes. Then the coal inside it and after that its cracks grow brighter, slowly and without a beat, and the light shines through the dark of the system, so it is seen from
    /// where the sight has long ended. While its swarm is out the light sinks again; when they are home it dies down.</summary>
    public sealed class BurntStars
    {
        public const string Crack = "star_crack", Ember = "star_ember", Crust = "star_crust", CrustLight = "star_crust_light";
        const float Ebb = .5f, EbbSeconds = 12f, BreathSeconds = 7f, Breath = .06f;
        static readonly int GlowId = Shader.PropertyToID("emissiveFactor"), SkinId = Shader.PropertyToID("baseColorFactor");

        sealed class Star
        {
            public Transform Model;
            public Vector3 Middle;
            public float Cells, Lit;   // Lit: how awake it is, 0 to 1
            public Material Crack, Ember, Crust, CrustLight;
            public Color CrackGlow, CrackSkin, EmberGlow, EmberSkin;
        }

        readonly List<Star> stars = new List<Star>();
        readonly HushPlan plan;
        readonly HushLook look;
        float last = -1f;

        public int Count => stars.Count;
        /// <summary>How awake a star is drawn, 0 to 1 (the tests).</summary>
        public float LitOf(int star) => stars[star].Lit;
        /// <summary>The glow its cracks have now (the tests).</summary>
        public Color CrackOf(int star) => stars[star].Crack.GetColor(GlowId);
        public Transform ModelOf(int star) => stars[star].Model;

        public BurntStars(Transform parent, HushPlan plan, HushLook look, GameObject model, float shipHeight)
        {
            this.plan = plan; this.look = look;
            foreach (var s in plan.Stars)
            {
                var root = Object.Instantiate(model, parent, false);
                root.name = s.Name;
                var size = ModelParts.BoundsOf(root).size;
                var scale = s.Cells / Mathf.Max(.01f, Mathf.Max(size.x, size.z));
                root.transform.localScale = Vector3.one * scale;
                root.transform.rotation = Quaternion.Euler(0f, s.Turn, 0f);
                var top = ModelParts.BoundsOf(root).max.y;
                var y = -look.Deep - top;   // its highest plate lies that far under the plane
                root.transform.position = new Vector3(s.At.X, y, s.At.Y + CameraRig.Lift(shipHeight - y));   // the camera looks down at a slant: moved, so that its middle is seen under a ship that stands over it
                var own = ModelTint.Own(root, Crack, Ember, Crust, CrustLight);
                WorldLook.Finish(root);
                var star = new Star { Model = root.transform, Middle = root.transform.position, Cells = s.Cells };
                if (own.TryGetValue(Crack, out star.Crack)) { star.CrackGlow = star.Crack.GetColor(GlowId); star.CrackSkin = star.Crack.GetColor(SkinId); }
                if (own.TryGetValue(Ember, out star.Ember)) { star.EmberGlow = star.Ember.GetColor(GlowId); star.EmberSkin = star.Ember.GetColor(SkinId); }
                if (own.TryGetValue(Crust, out star.Crust)) ModelTint.Surface(star.Crust, Times(star.Crust.GetColor(SkinId), look.Crust));   // no sun lights it: darker than any planet
                if (own.TryGetValue(CrustLight, out star.CrustLight)) ModelTint.Surface(star.CrustLight, Times(star.CrustLight.GetColor(SkinId), look.Crust));
                stars.Add(star);
                Light(star, 0f);
            }
        }

        /// <summary>One frame at the time <paramref name="now"/> (ticks): the light of each star, those near the camera's <paramref name="focus"/> drawn, and what shines through the dark into <paramref name="dark"/>.</summary>
        public void Draw(in HushSwarm swarm, float now, Vector3 focus, List<DarkMark> dark)
        {
            var dt = last < 0f || now < last ? 0f : (now - last) / Simulation.TickRate;
            last = now;
            for (int i = 0; i < stars.Count; i++)
            {
                var s = stars[i];
                var its = i == swarm.Star;
                if (its && swarm.Phase == HushPhase.Waking) s.Lit = Mathf.Max(s.Lit, 1f - Mathf.Clamp01(swarm.Left / (plan.WarnSeconds * Simulation.TickRate)));
                else
                {
                    var rest = its && swarm.Phase != HushPhase.Calm ? Ebb : 0f;
                    s.Lit = Mathf.MoveTowards(s.Lit, rest, dt / (rest > 0f ? EbbSeconds : look.FadeSeconds));
                }
                var shown = new Vector2(s.Middle.x - focus.x, s.Middle.z - focus.z).magnitude <= look.Reach + s.Cells * .5f;
                if (s.Model.gameObject.activeSelf != shown) s.Model.gameObject.SetActive(shown);
                if (!shown) continue;
                Light(s, s.Lit * (1f + Breath * Mathf.Sin(now / Simulation.TickRate * Mathf.PI * 2f / BreathSeconds)));
                if (s.Lit > 0f) dark.Add(new DarkMark { Kind = DarkKind.Glow, At = s.Middle, Radius = s.Cells * .62f, Strength = look.Through * Mathf.SmoothStep(0f, 1f, s.Lit) });
            }
        }

        void Light(Star s, float lit)
        {
            Set(s.Ember, s.EmberGlow, s.EmberSkin, Mathf.Lerp(look.EmberIdle, look.EmberAwake, Mathf.Sqrt(Mathf.Clamp01(lit))));   // the coal first
            Set(s.Crack, s.CrackGlow, s.CrackSkin, Mathf.Lerp(look.CrackIdle, look.CrackAwake, lit * lit));
        }

        static void Set(Material m, Color glow, Color skin, float light)
        {
            if (!m) return;
            m.SetColor(GlowId, Times(glow, light));
            ModelTint.Surface(m, Times(skin, Mathf.Clamp(light, .04f, .5f)));   // the painted light on it goes with the glow, or a cold crack would still be orange
        }

        static Color Times(Color c, float by) => new Color(c.r * by, c.g * by, c.b * by, c.a);

        public void Destroy()
        {
            foreach (var s in stars) { ModelTint.Remove(s.Crack); ModelTint.Remove(s.Ember); ModelTint.Remove(s.Crust); ModelTint.Remove(s.CrustLight); if (s.Model) ModelTint.Remove(s.Model.gameObject); }
            stars.Clear();
        }
    }
}
