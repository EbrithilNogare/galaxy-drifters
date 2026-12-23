using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Throwing away what a View made (an object, a component, a mesh, a material, a texture), in the one way that works in the game and in edit mode.</summary>
    public static class Scrap
    {
        /// <summary>At the end of the frame while the game runs, at once in edit mode (the tests and the editor's pictures), where Destroy is refused. Nothing happens for what is already gone.</summary>
        public static void Kill(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        /// <summary><see cref="Kill"/> for what must not count or show in the rest of this frame: a GameObject is switched off first.</summary>
        public static void OffAndKill(Object o)
        {
            if (!o) return;
            if (o is GameObject go) go.SetActive(false);
            Kill(o);
        }
    }
}
