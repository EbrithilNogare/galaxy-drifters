using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Features.Intro.View
{
    /// <summary>A prop of the film, built from boxes (data/intro.json names it "prop:..."): what no model of the game is. Posed by how far its move is (0 to 1) and the shot's time.</summary>
    abstract class FilmProp
    {
        public abstract void Pose(float through, float time);

        /// <summary>The prop of that name under <paramref name="parent"/>, <paramref name="size"/> cells big (the bay's length, the grid's cells, the marker's width).</summary>
        public static FilmProp Make(string name, Transform parent, float size, FilmMeshes meshes) =>
            name == "prop:bay" ? new Bay(parent, size > 0f ? size : 2.6f, meshes) :
            name == "prop:grid" ? new Grid(parent, size > 0f ? Mathf.RoundToInt(size) : 3, meshes) : (FilmProp)new Marker(parent, size > 0f ? size : 3f, meshes);

        /// <summary>The belly doors under the ship, swinging open over the hold's amber light; the hinges run along the ship.</summary>
        sealed class Bay : FilmProp
        {
            const float Half = .62f, Open = 68f;
            readonly Transform[] doors = new Transform[2];

            public Bay(Transform parent, float length, FilmMeshes meshes)
            {
                var hull = meshes.Paint(new Color(.16f, .18f, .22f), Color.black, .6f, .4f);
                var trim = meshes.Paint(new Color(.85f, .55f, .12f), Color.black);
                meshes.Box(parent, Vector3.zero, new Vector3(Half * 1.8f, .04f, length * .86f), meshes.Paint(new Color(.2f, .12f, .04f), new Color(2.4f, 1.3f, .35f)));
                for (var i = 0; i < 2; i++)
                {
                    var side = i == 0 ? -1f : 1f;
                    var hinge = new GameObject("hinge").transform;
                    hinge.SetParent(parent, false);
                    hinge.localPosition = new Vector3(side * Half, -.03f, 0f);
                    meshes.Box(hinge, new Vector3(-side * Half / 2f, 0f, 0f), new Vector3(Half, .07f, length), hull);
                    meshes.Box(hinge, new Vector3(-side * (Half - .05f), -.04f, 0f), new Vector3(.07f, .03f, length * .94f), trim);   // the hazard edge of the door
                    doors[i] = hinge;
                }
            }

            public override void Pose(float through, float time)
            {
                for (var i = 0; i < 2; i++) doors[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? -1f : 1f) * Open * FilmTime.Ease(through));
            }
        }

        /// <summary>The module places of a ship: outlines of one cell each along the ship, the middle one orange while the module is on its way (the GUI's "aimed at"), then cyan.</summary>
        sealed class Grid : FilmProp
        {
            readonly List<Renderer> middle = new List<Renderer>();
            readonly Material aimed, set;

            public Grid(Transform parent, int cells, FilmMeshes meshes)
            {
                set = meshes.Paint(Color.black, (Color)Palette.Holo * 1.4f);
                aimed = meshes.Paint(Color.black, (Color)Palette.Chosen * 1.8f);
                for (var c = 0; c < cells; c++)
                {
                    var z = c - (cells - 1) / 2f;
                    var at = new[] { new Vector3(0f, 0f, z - .46f), new Vector3(0f, 0f, z + .46f), new Vector3(-.46f, 0f, z), new Vector3(.46f, 0f, z) };
                    for (var k = 0; k < 4; k++)
                    {
                        var box = meshes.Box(parent, at[k], k < 2 ? new Vector3(.96f, .03f, .045f) : new Vector3(.045f, .03f, .96f), set);
                        if (c == cells / 2) middle.Add(box.GetComponent<Renderer>());
                    }
                }
            }

            public override void Pose(float through, float time)
            {
                foreach (var r in middle) r.sharedMaterial = through < 1f ? aimed : set;
            }
        }

        /// <summary>The marker of a tap: four corner brackets flat round the spot, blinking.</summary>
        sealed class Marker : FilmProp
        {
            readonly GameObject all;

            public Marker(Transform parent, float width, FilmMeshes meshes)
            {
                all = new GameObject("marker");
                all.transform.SetParent(parent, false);
                var light = meshes.Paint(Color.black, (Color)Palette.Holo * 2.2f);
                float h = width / 2f, arm = h * .6f, thick = width * .045f;
                for (var sx = -1; sx <= 1; sx += 2)
                    for (var sz = -1; sz <= 1; sz += 2)
                    {
                        meshes.Box(all.transform, new Vector3(sx * (h - arm / 2f), 0f, sz * h), new Vector3(arm, thick, thick), light);
                        meshes.Box(all.transform, new Vector3(sx * h, 0f, sz * (h - arm / 2f)), new Vector3(thick, thick, arm), light);
                    }
            }

            public override void Pose(float through, float time)
            {
                all.SetActive(Mathf.Repeat(time * 2.4f, 1f) < .72f);
                all.transform.localScale = Vector3.one * (1f + .18f * Mathf.Repeat(time * 2.4f, 1f));
            }
        }
    }
}
