using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lairs.Sim;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>The mines of one lair: the model mine_raider at every place of <see cref="Lair.Mines"/>, its lamp dim while it lies there. An armed one (<see cref="Lair.Fuse"/> above 0) blinks hard and ever faster, and a red circle stands on the plane
    /// where its blast will end, a line closing in on the mine as the fuse runs out. One that went off is gone (the blast itself: <see cref="LairsView"/>); when the boss is dead the lamps go out and the mines shrink away.
    /// Made when the camera first comes near a field, kept for its next life; nothing is allocated while they are drawn.</summary>
    public sealed class LairMines
    {
        public const string Model = "mine_raider";
        const string Lamp = "lamp_r";
        const int Marks = 6;   // more armed at once than the spacing of any field lets a ship reach
        static readonly int LeftId = Shader.PropertyToID("_Left"), LitId = Shader.PropertyToID("_Lit"), ColorId = Shader.PropertyToID("_Color");

        sealed class Mine { public Transform Body; public Renderer[] Parts; public Material[][] Dim, Lit; public bool On; public float Dead = -1f; }

        readonly Transform root;
        readonly GameObject model;
        readonly LairLook look;
        readonly MineField field;
        readonly float ship;
        readonly Material dim, lit;
        readonly Mesh square;
        readonly MeshRenderer[] marks = new MeshRenderer[Marks];
        readonly Material[] markMaterials = new Material[Marks];
        Mine[] mines = System.Array.Empty<Mine>();
        Vec2[] laid;

        /// <summary>Mines drawn, those whose lamp is lit and the warnings shown in the last frame (the tests).</summary>
        public int Shown { get; private set; }
        public int LampsLit { get; private set; }
        public int Warnings { get; private set; }

        public LairMines(Transform parent, GameObject model, Shader mark, LairLook look, MineField field, float ship)
        {
            this.model = model; this.look = look; this.field = field; this.ship = ship;
            root = new GameObject("Mines").transform;
            root.SetParent(parent, false);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && m.name == Lamp && !dim) { dim = Glow(m, look.LampDim); ModelTint.Surface(dim, LairPlace.Hex(look.Warn) * 0.45f); lit = Glow(m, look.LampLit); }
            if (!dim) Debug.LogError($"Lairs: the model {Model} has no material {Lamp}: its lamp cannot blink");
            square = LairPlace.Square("Mine warning", 1.12f);
            for (int i = 0; i < Marks; i++)
            {
                markMaterials[i] = new Material(mark) { name = "Mine warning" };
                markMaterials[i].SetColor(ColorId, LairPlace.Hex(look.Warn));
                marks[i] = LairPlace.Sheet("Mine warning", root, square, markMaterials[i]);
                marks[i].transform.localScale = Vector3.one * field.Blast;
                marks[i].gameObject.SetActive(false);
            }
        }

        Material Glow(Material m, float share)
        {
            var copy = new Material(WorldLook.Finished(m) ?? m) { name = m.name };
            if (copy.HasProperty("emissiveFactor")) copy.SetColor("emissiveFactor", copy.GetColor("emissiveFactor") * share);
            return copy;
        }

        /// <summary>Where a mine is drawn.</summary>
        public Vector3 PlaceOf(Vec2 mine) => LairPlace.Under(mine, look.MineHeight, ship);

        void Lay(Vec2[] places)
        {
            laid = places;
            if (mines.Length != places.Length)
            {
                foreach (var m in mines) ModelTint.Remove(m.Body.gameObject);
                mines = new Mine[places.Length];
                for (int i = 0; i < mines.Length; i++) mines[i] = Make();
            }
            for (int i = 0; i < mines.Length; i++)
            {
                mines[i].Dead = -1f;
                mines[i].Body.position = PlaceOf(places[i]);
                mines[i].Body.rotation = Quaternion.Euler(8f * Mathf.Sin(i * 2.4f), i * 137.5f, 8f * Mathf.Cos(i * 1.7f));   // none stands like its neighbour
                mines[i].Body.localScale = Vector3.one * look.MineSize;
            }
        }

        Mine Make()
        {
            var body = Object.Instantiate(model, root, false);
            body.name = Model;
            WorldLook.Finish(body);
            var parts = body.GetComponentsInChildren<Renderer>(true);
            var mine = new Mine { Body = body.transform, Parts = parts, Dim = new Material[parts.Length][], Lit = new Material[parts.Length][] };
            var original = model.GetComponentsInChildren<Renderer>(true);
            for (int p = 0; p < parts.Length; p++)
            {
                mine.Dim[p] = parts[p].sharedMaterials; mine.Lit[p] = parts[p].sharedMaterials;
                var names = original[p].sharedMaterials;
                for (int k = 0; k < names.Length; k++) if (names[k] && names[k].name == Lamp && dim) { mine.Dim[p][k] = dim; mine.Lit[p][k] = lit; }
                parts[p].sharedMaterials = mine.Dim[p];
            }
            return mine;
        }

        static void Light(Mine m, bool on)
        {
            if (m.On == on) return;
            m.On = on;
            for (int p = 0; p < m.Parts.Length; p++) m.Parts[p].sharedMaterials = on ? m.Lit[p] : m.Dim[p];
        }

        /// <summary>One frame; <paramref name="now"/> is the Sim's tick plus the share of the frame.</summary>
        public void Draw(in Lair l, float now, float alpha)
        {
            Shown = LampsLit = Warnings = 0;
            if (l.Mines.Length == 0) { Hide(); return; }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (l.Mines != laid) Lay(l.Mines);
            for (int i = 0; i < mines.Length; i++)
            {
                var m = mines[i];
                var fuse = l.Fuse[i];
                var size = 1f;
                if (fuse == Lair.Gone && l.Boss == 0 && m.Body.gameObject.activeSelf)   // the field dies with its boss: it did not go off
                {
                    if (m.Dead < 0f) m.Dead = now;
                    size = 1f - Mathf.Clamp01((now - m.Dead) / Simulation.TickRate / Mathf.Max(look.FadeSeconds, 1e-3f));
                }
                else if (fuse == Lair.Gone) size = 0f;
                var on = size > 0f;
                if (m.Body.gameObject.activeSelf != on) m.Body.gameObject.SetActive(on);
                if (!on) { Light(m, false); continue; }
                Shown++;
                if (m.Dead >= 0f) m.Body.localScale = Vector3.one * (look.MineSize * size);
                var blink = fuse > 0 && Blink(Mathf.Clamp(field.ArmTicks - fuse + alpha, 0f, field.ArmTicks) / field.ArmTicks);
                Light(m, blink);
                if (blink) LampsLit++;
                if (fuse > 0 && Warnings < Marks) Warn(Warnings++, m.Body.position, Mathf.Clamp01((fuse - alpha) / field.ArmTicks), blink);
            }
            for (int k = Warnings; k < Marks; k++) if (marks[k].gameObject.activeSelf) marks[k].gameObject.SetActive(false);
        }

        /// <summary>Whether the lamp is lit a share <paramref name="u"/> of the way through the fuse: on at once, then ever faster.</summary>
        bool Blink(float u)
        {
            var seconds = u * field.ArmTicks / Simulation.TickRate;
            return Mathf.Repeat(seconds * (look.BlinkHz + (look.BlinkEndHz - look.BlinkHz) * u * 0.5f), 1f) < 0.55f;
        }

        void Warn(int k, Vector3 at, float left, bool blink)
        {
            if (!marks[k].gameObject.activeSelf) marks[k].gameObject.SetActive(true);
            marks[k].transform.position = at;
            markMaterials[k].SetFloat(LeftId, left);
            markMaterials[k].SetFloat(LitId, blink ? 1f : 0f);
        }

        /// <summary>Nothing of the field is drawn (it is far away).</summary>
        public void Hide()
        {
            Shown = LampsLit = Warnings = 0;
            if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            if (root) ModelTint.Remove(root.gameObject);
            foreach (var m in markMaterials) ModelTint.Remove(m);
            ModelTint.Remove(square); ModelTint.Remove(dim); ModelTint.Remove(lit);
        }
    }
}
