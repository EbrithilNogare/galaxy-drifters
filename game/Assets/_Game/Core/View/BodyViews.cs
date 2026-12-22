using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Draws entities that have a body: each one's object follows its body, between the last two ticks. When the entity
    /// dies or loses its body, its object is destroyed. Reads the Sim, never changes it.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class BodyViews : MonoBehaviour
    {
        readonly Dictionary<int, Transform> views = new Dictionary<int, Transform>();
        readonly Dictionary<int, float> heights = new Dictionary<int, float>();
        readonly List<int> gone = new List<int>();
        TickDriver driver;

        public int Count => views.Count;

        /// <summary>The entities that have an object here (a feature may leave a body undrawn: Mining makes no object for a rock far from the ship).</summary>
        public IEnumerable<int> Entities => views.Keys;

        /// <summary>True when the entity has an object here.</summary>
        public bool Drawn(int entity) => views.ContainsKey(entity);

        public static BodyViews Create(TickDriver driver, Transform parent = null)
        {
            var go = new GameObject("Bodies");
            go.transform.SetParent(parent, false);
            var self = go.AddComponent<BodyViews>();
            self.driver = driver;
            return self;
        }

        /// <summary>Draws <paramref name="view"/> at the body of <paramref name="entity"/> from now on (placed at once), <paramref name="height"/> cells above the play plane
        /// (data/heights.json: the layers of what is drawn, so nothing visually collides).</summary>
        public void Add(int entity, GameObject view, float height = 0f)
        {
            views[entity] = view.transform;
            heights[entity] = height;
            WorldLook.Finish(view);   // the materials' finish of data/light.json (metal, smoothness, glow)
            view.transform.SetParent(transform, true);
            Place(1f);
        }

        /// <summary>How high the entity is drawn above the plane (0 for none).</summary>
        public float HeightOf(int entity) => heights.TryGetValue(entity, out var h) ? h : 0f;

        /// <summary>The object drawn for the entity, or null (features turn it, the camera follows it).</summary>
        public Transform Of(int entity) => views.TryGetValue(entity, out var view) && view ? view : null;

        void LateUpdate() => Draw();

        /// <summary>One frame of placing (the editmode tests and the editor's pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw() => Place(driver.Alpha);

        void Place(float alpha)
        {
            var world = driver.Sim.World;
            foreach (var pair in views)
            {
                if (!world.Alive(pair.Key) || !world.Bodies.Has(pair.Key)) { gone.Add(pair.Key); continue; }
                var at = SimSpace.Drawn(world.Bodies.Get(pair.Key), alpha);
                at.y = heights[pair.Key];
                pair.Value.position = at;
            }
            foreach (var id in gone)
            {
                if (views[id]) ModelTint.Remove(views[id].gameObject);
                views.Remove(id);
                heights.Remove(id);
            }
            gone.Clear();
        }
    }
}
