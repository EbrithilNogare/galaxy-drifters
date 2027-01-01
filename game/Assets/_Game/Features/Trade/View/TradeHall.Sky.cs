using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Trade.View
{
    /// <summary>What is far outside the bay door (card #502): the Earth, the whole ball in the middle of the picture, from the side the space view shows (the user, 2027-01-01), and the stars. They are so far away that they go with the camera: on the way from Buy to Sell the
    /// hall slides past before them, and they stand at the same place of the picture on both sides.</summary>
    sealed partial class TradeHall
    {
        const string Earth = "globe_terran";   // the Earth of the space view, finer: here it fills the picture
        /// <summary>How far away the ball is (metres, behind everything of the hall), how much of the picture's height it takes, how far under the picture's middle it stands (a share of that height), and how much of its colours' light it keeps, so the goods stay the brightest.</summary>
        const float EarthFar = 420f, EarthHigh = .86f, EarthUnder = .05f, EarthLight = .8f;
        /// <summary>The space view at the start of Sol (cells): from the Earth to the camera, and the way the camera looks (data/systems.json earth, gdd-data.js art.camera; the model is turned for it: art/space.py earth_view).</summary>
        static readonly Vector3 SeenFrom = new Vector3(-37f, 68f + 130f, -30f - 115f), Looks = new Vector3(0f, -68f, 30f);

        readonly Transform[] far = new Transform[2];   // the Earth, the stars
        readonly Vector3[] farFrom = new Vector3[2];   // where each is from the camera
        Material earthPaint;

        /// <summary>Hangs the Earth and ties it and the stars to the camera. The camera rests before Buy, whose picture says where they are.</summary>
        void BuildSky()
        {
            far[0] = MakeEarth();
            far[1] = Node("trade_stars");
            for (var i = 0; i < far.Length; i++) if (far[i]) farFrom[i] = far[i].position - eyes[Buying];
            if (far[0]) farthest = Mathf.Max(farthest, farFrom[0].magnitude * 1.5f);
            picture.Camera.farClipPlane = farthest;
        }

        Transform MakeEarth()
        {
            var model = set ? set.Find(Earth) : null;
            if (!model) return null;
            var go = UnityEngine.Object.Instantiate(model, room, false);
            go.name = "Earth";
            ModelParts.Fill(go, set.parts);
            WorldLook.Finish(go);
            earthPaint = PlanetLook.Dress(go, Earth, Color.white * EarthLight, 0f, "earth");
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var cam = picture.Camera;
            float half = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), radius = EarthFar * Mathf.Sin(Mathf.Atan(half * EarthHigh));
            go.transform.localScale *= 2f * radius * Metre / Mathf.Max(ModelParts.BoundsOf(go).size.x, 1e-4f);
            var way = cam.transform.forward - cam.transform.up * (2f * half * EarthUnder);
            var spaceUp = Quaternion.LookRotation(Looks, Vector3.up) * Vector3.up;
            go.transform.rotation = Quaternion.LookRotation(way, cam.transform.up) * Quaternion.Inverse(Quaternion.LookRotation(-SeenFrom, spaceUp));   // the same side, the same way up
            go.transform.position = eyes[Buying] + way.normalized * (EarthFar * Metre);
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
