using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Trade.View
{
    /// <summary>What is far outside the bay door (card #502): the Earth of the space view, the whole ball with the same look, and the stars. They are so far away that they go with the camera: on the way from Buy to Sell the
    /// hall slides past before them, and they stand at the same place of the picture on both sides.</summary>
    sealed partial class TradeHall
    {
        const string Earth = "planet_terran";
        /// <summary>The ball's radius, how far behind the front row and how far under its decks its middle is (metres); how much of its colours' light it keeps, so the goods stay the brightest.</summary>
        const float EarthRadius = 165f, EarthBehind = 188f, EarthUnder = 225f, EarthLight = .8f;

        readonly Transform[] far = new Transform[2];   // the Earth, the stars
        readonly Vector3[] farFrom = new Vector3[2];   // where each is from the camera
        Material earthPaint;

        /// <summary>Hangs the Earth and ties it and the stars to the camera. The camera rests before Buy, whose picture says where they are.</summary>
        void BuildSky()
        {
            far[0] = MakeEarth();
            far[1] = Node("trade_stars");
            for (var i = 0; i < far.Length; i++) if (far[i]) farFrom[i] = far[i].position - eyes[Buying];
            if (far[0]) farthest = Mathf.Max(farthest, farFrom[0].magnitude + EarthRadius * Metre);
            picture.Camera.farClipPlane = farthest;
        }

        Transform MakeEarth()
        {
            var model = set ? set.Find(Earth) : null;
            if (!model || !anchors[0] || !anchors[BuySlots / 2 - 1]) return null;
            var go = UnityEngine.Object.Instantiate(model, room, false);
            go.name = "Earth";
            ModelParts.Fill(go, set.parts);
            WorldLook.Finish(go);
            earthPaint = PlanetLook.Dress(go, Earth, Color.white * EarthLight, 0f, "earth");
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.localScale *= 2f * EarthRadius * Metre / Mathf.Max(ModelParts.BoundsOf(go).size.x, 1e-4f);
            var at = (anchors[0].position + anchors[BuySlots / 2 - 1].position) * .5f + (Back() * EarthBehind + Vector3.down * EarthUnder) * Metre;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, (eyes[Buying] - at).normalized);   // the side the space view shows from above
            go.transform.position = at;
            return go.transform;
        }

        void PlaceSky(Vector3 eye)
        {
            for (var i = 0; i < far.Length; i++) if (far[i]) far[i].position = eye + farFrom[i];
        }

        void DisposeSky()
        {
            if (earthPaint) Scrap.Kill(earthPaint);
        }
    }
}
