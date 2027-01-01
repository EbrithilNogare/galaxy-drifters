using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Guide.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Guide.View
{
    /// <summary>The large picture of a page: the model of the thing itself, drawn once and kept until the page is turned (only the page in sight holds a picture, so reading them all costs no memory), an icon of the GUI, or a part of the
    /// HUD drawn large: the four bars with the ship's own numbers, the keys of the keyboard, the round map over the sky of a system the pilot has been in.</summary>
    public sealed partial class GuideScreen
    {
        /// <summary>The name of the model list in Resources (GuideSetup writes it).</summary>
        public const string Models = "GuideModels";
        const string Cell = "fuel_cell";

        readonly PictureQueue pictures = new PictureQueue();
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();   // the materials of a rock's veins

        void Update() { if (pictures.Busy) pictures.Next(); }

        /// <summary>Draws the picture now (the editor's pictures run no frames).</summary>
        public void Finish() => pictures.Finish();

        void OnDestroy() => Clear();

        void Clear()
        {
            pictures.Dispose();
            foreach (var m in made) Scrap.Kill(m);
            made.Clear();
        }

        void Draw(GuideSheet sheet, float x, float y, float width, float height)
        {
            var box = Kit.Rect("Picture", page, x, y, width, height);
            if (sheet.Icon != null) { Large(box, sheet.Icon, width / 2f, height / 2f, height * .78f); return; }
            switch (sheet.Draw)
            {
                case "bars": Bars(box, width, height); return;
                case "beams": Beams(box, sheet, width, height); return;
                case "keys": Letters(box, width, height); return;
                case "map": RoundMap(box, sheet, width, height); return;
            }
            var ship = sheet.Draw == "ship" ? view.Driver.Sim.World.Ships.Get(view.Player).Class : null;
            Model(box, ship ?? (sheet.Draw == "module" ? ModelOf(sheet.Entry) : sheet.Model), ship, sheet, width, height);
        }

        string ModelOf(string module)
        {
            var kind = ModuleKind.Find(view.Data, module);
            var number = words.MarkOf(module);
            var (cellsW, cellsH) = Mark.Find(view.Data, number).SizeFor(kind);
            return kind.ModelOf(cellsW, cellsH, number);
        }

        void Model(RectTransform box, string id, string ship, GuideSheet sheet, float width, float height)
        {
            var set = Resources.Load<ModelSet>(Models);
            var model = set ? set.Find(id) : null;
            if (!model) { Debug.LogError($"cheat sheet: no model \"{id}\" ({sheet.Id}): run GuideSetup"); return; }
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            var image = box.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var paint = ship != null ? view.Paint.Of(view.Driver.Sim, view.Player, ship) : sheet.Paint != null ? new PaintColours(Ink(sheet.Paint[0]), Ink(sheet.Paint[1])) : (PaintColours?)null;
            pictures.Show(image, sheet.Id, () =>
            {
                var picture = ShipPicture.OfModel(view, model, set.parts, "Guide " + id, Mathf.RoundToInt(width * scale), Mathf.RoundToInt(height * scale), paint: paint);
                if (picture == null) return null;
                if (sheet.Vein != null) ModelTint.Veins(picture.Copy, Ink(sheet.Vein), made);
                if (id == Cell) CellStar.Light(picture.Copy);
                picture.FrameAslant(1f);
                Closer(picture);
                return picture;
            });
        }

        /// <summary>Moves the camera to the model's own outline: the box round a model is larger than what is seen of it, so it would stand small and off the middle.</summary>
        static void Closer(ShipPicture picture)
        {
            var eye = picture.Camera.transform;
            Vector2 least = Vector2.one * float.MaxValue, most = Vector2.one * float.MinValue;
            foreach (var filter in picture.Copy.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh || !filter.TryGetComponent<Renderer>(out var r) || !r.enabled) continue;
                if (!filter.sharedMesh.isReadable) return;
                foreach (var v in filter.sharedMesh.vertices)
                {
                    Vector2 at = eye.InverseTransformPoint(filter.transform.TransformPoint(v));
                    least = Vector2.Min(least, at); most = Vector2.Max(most, at);
                }
            }
            if (least.x > most.x) return;
            var size = (most - least) / 2f;
            eye.position += eye.rotation * ((least + most) / 2f);
            picture.Camera.orthographicSize = Mathf.Max(.01f, Mathf.Max(size.y, size.x / picture.Aspect) / Fill);
            if (ShipPicture.CanDraw) picture.Camera.Render();
        }

        const float Fill = .96f;

        static void Large(RectTransform box, string icon, float cx, float cy, float side)
        {
            var image = Kit.Icon(box, icon, cx, cy, side / Icons.Size);
            image.sprite = Icons.Large(icon, 4);
        }

        void Bars(RectTransform box, float width, float height)
        {
            var rows = new[] { (HudSlots.Hp, "Hp", BarKind.Hp), (HudSlots.Shield, "Shield", BarKind.Shield), (HudSlots.Energy, "Energy", BarKind.Energy), (HudSlots.Cargo, "Cargo", BarKind.Cargo) };
            int high = Mathf.FloorToInt(Mathf.Min(height * .2f, 44f * z)), wide = Mathf.RoundToInt(Mathf.Min(width * .8f, high * 11f)), bar = Mathf.RoundToInt(high * .78f);
            var size = bar * .5f / UiFont.Cap;
            var y = (height - rows.Length * high) / 2f;
            foreach (var (stat, icon, kind) in rows)
            {
                var (value, max) = view.Hud.ReadStat(stat, view.Driver.Sim, view.Player) ?? (0f, 0f);
                var row = Kit.StatRow(box, (width - wide) / 2f, y, wide, high, bar, icon, Palette.Of(kind), size, Mathf.CeilToInt(UiFont.Width("/" + Mathf.RoundToInt(max), size) + bar * .5f));
                row.Set(value, max, 0f);
                y += high;
            }
        }

        /// <summary>A beam for each line of the page in its colour and as wide as in the game, one under the other; what the pilot has not met is only a thin dark line.</summary>
        void Beams(RectTransform box, GuideSheet sheet, float width, float height)
        {
            var sum = 0f;
            foreach (var m in sheet.Marks) sum += Width(m);
            float one = height * .5f / sum, between = height * .5f / (sheet.Marks.Length + 1), y = between, left = width * .14f, length = width * .72f;
            foreach (var m in sheet.Marks)
            {
                var high = Width(m) * one;
                if (words.Line(sheet, m, _ => true)?.word == GuideWords.Unmet) Kit.Rule(box, left, y + high / 2f, length, .2f);
                else
                {
                    var colour = Ink(m.Colour);
                    Kit.Glow(box, left, y, length, high, 2, Palette.A(colour, .5f), Mathf.Max(3, Mathf.RoundToInt(high * .6f)));
                    Kit.Track(box, left, y, length, high, new FrameStyle(colour, colour, colour));
                    Kit.Track(box, left, y + high * .32f, length, high * .36f, new FrameStyle(Palette.White, Palette.White, Palette.White));
                }
                y += high + between;
            }
        }

        static float Width(GuideMark m) => m.Wide == null ? 1f : float.Parse(m.Wide, System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The keys that steer as they lie on a keyboard: the first above the others.</summary>
        void Letters(RectTransform box, float width, float height)
        {
            var letters = (view.Hud.LettersOf("steer") ?? "").Split(' ');
            float side = Mathf.Floor(height * .36f), between = side * .1f, row = letters.Length - 1, x = (width - row * side - (row - 1) * between) / 2f, y = (height - 2 * side - between) / 2f;
            for (var i = 0; i < letters.Length; i++)
            {
                float kx = i == 0 ? (width - side) / 2f : x + (i - 1) * (side + between), ky = i == 0 ? y : y + side + between;
                var key = Kit.Card(box, kx, ky, side, side, 5, FrameStyle.Lit);
                Kit.Text(key.transform, letters[i], side / 2f, side * .32f, Palette.White, side * .36f / UiFont.Cap, .5f, TextLook.Glow);
            }
        }

        /// <summary>The HUD's round map, its edge in the page's colour, over the sky of the system there the pilot has been in.</summary>
        void RoundMap(RectTransform box, GuideSheet sheet, float width, float height)
        {
            const int Drawn = 120;   // the sprites are made once at this size and blown up: four texels a unit are enough for it
            var hex = Kit.Rect("Map", box, width / 2f, height / 2f, Frames.HexWidth(Drawn), Drawn);
            hex.pivot = new Vector2(.5f, .5f);
            hex.localScale = Vector3.one * (height * .96f / Drawn);
            var window = hex.gameObject.AddComponent<Image>();
            window.sprite = Frames.Hex(Drawn, new FrameStyle(Palette.Space, Palette.Space, Palette.Space)); window.raycastTarget = false;
            hex.gameObject.AddComponent<Mask>();
            var sky = Kit.Rect("Sky", hex, -Drawn * .5f, 0, Drawn * 16f / 9f, Drawn).gameObject.AddComponent<RawImage>();
            sky.texture = Nebula.Small(view.Data, words.SystemOf(sheet)); sky.raycastTarget = false;
            var edge = Kit.Rect("Edge", box, width / 2f, height / 2f, Frames.HexWidth(Drawn), Drawn);
            edge.pivot = new Vector2(.5f, .5f);
            edge.localScale = hex.localScale;
            var ring = edge.gameObject.AddComponent<Image>();
            ring.sprite = Frames.HexRing(Drawn, 2.5f); ring.raycastTarget = false;
            ring.color = Ink(sheet.Marks[0].Colour);
        }
    }
}
