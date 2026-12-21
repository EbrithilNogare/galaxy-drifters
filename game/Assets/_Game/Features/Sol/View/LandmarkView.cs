using GD.Core.View;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>A landmark (data/systems.json "landmarks") drawn on the play plane as wide as the data says, like a station but with no entity behind it: nothing moves it, nothing collides with it.</summary>
    public static class LandmarkView
    {
        /// <summary>The model made as wide as <see cref="Landmark.Cells"/>, its parts filled in, standing at the landmark's place under <paramref name="parent"/>.</summary>
        public static Transform Create(Transform parent, Landmark data, GameObject model, GameObject parts)
        {
            model.name = data.Id;
            ModelParts.Fill(model, parts);
            ModelParts.Show(model, Side.Outside);
            var size = ModelParts.BoundsOf(model).size;
            model.transform.localScale = Vector3.one * (data.Cells / Mathf.Max(0.01f, Mathf.Max(size.x, size.z)));
            WorldLook.Finish(model);   // the materials' finish of data/light.json, as for every model of the world
            model.transform.SetParent(parent, false);
            model.transform.position = new Vector3(data.At.X, 0f, data.At.Y);
            return model.transform;
        }
    }
}
