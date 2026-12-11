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
        readonly List<int> gone = new List<int>();
        TickDriver driver;

        public int Count => views.Count;

        public static BodyViews Create(TickDriver driver, Transform parent = null)
        {
            var go = new GameObject("Bodies");
            go.transform.SetParent(parent, false);
            var self = go.AddComponent<BodyViews>();
            self.driver = driver;
            return self;
        }

        /// <summary>Draws <paramref name="view"/> at the body of <paramref name="entity"/> from now on (placed at once).</summary>
        public void Add(int entity, GameObject view)
        {
            views[entity] = view.transform;
            view.transform.SetParent(transform, true);
            Place(1f);
        }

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
                pair.Value.position = SimSpace.Drawn(world.Bodies.Get(pair.Key), alpha);
            }
            foreach (var id in gone)
            {
                if (views[id]) Destroy(views[id].gameObject);
                views.Remove(id);
            }
            gone.Clear();
        }
    }
}
