using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.SystemRules.View
{
    /// <summary>The short sight of a dark system (docs/design/03-universe-zones.md → Zone rules): clear at the ship, which is always the middle of the screen, then fading into black space fog until nothing is left.
    /// One layer over the picture and the ships' labels, under the whole HUD. Its size belongs to the screen, so zooming does not change it; the wisps of its edge drift, and stay behind as the ship flies.</summary>
    [DefaultExecutionOrder(118)]
    public sealed class DarkSight : MonoBehaviour
    {
        /// <summary>Under every canvas of the HUD (they begin at 8).</summary>
        public const int Order = 1;
        const float FullHd = 1920f;
        /// <summary>How far the wisps move, in their own size, for each cell the ship flies, and after how many they repeat (the shader's noise).</summary>
        const float Behind = .05f, Repeat = 256f;

        static readonly int Clear = Shader.PropertyToID("_Clear"), Dark = Shader.PropertyToID("_Dark"), Tall = Shader.PropertyToID("_Tall"), Past = Shader.PropertyToID("_Past"),
            Marks = Shader.PropertyToID("_Marks"), MarkAt = Shader.PropertyToID("_MarkAt"), MarkWay = Shader.PropertyToID("_MarkWay"), MarkTint = Shader.PropertyToID("_MarkTint"), Clock = Shader.PropertyToID("_Clock"),
            Eye = Shader.PropertyToID("_Eye"), Ahead = Shader.PropertyToID("_Ahead"), Right = Shader.PropertyToID("_Right"), Up = Shader.PropertyToID("_Up");

        readonly Vector4[] markAt = new Vector4[DarkMarks.Most], markWay = new Vector4[DarkMarks.Most], markTint = new Vector4[DarkMarks.Most];

        ViewContext view;
        UiRoot root;
        Material fog;

        /// <summary>True while the sight is short.</summary>
        public bool Shown => root && root.gameObject.activeSelf;
        public Material Fog => fog;

        public static DarkSight Start(ViewContext view, Transform parent)
        {
            var self = new GameObject("Dark sight").AddComponent<DarkSight>();
            self.transform.SetParent(parent, false);
            self.view = view;
            self.Draw();
            return self;
        }

        void LateUpdate() => Draw();

        /// <summary>One frame (the tests and the pictures call it).</summary>
        public void Draw()
        {
            var world = view.Driver.Sim?.World;
            var here = world != null && world.Conditions.Has(view.Player) ? world.Conditions.Get(view.Player) : default;
            if (here.View <= 0f) { if (root) root.gameObject.SetActive(false); return; }
            if (!root) Make();
            root.gameObject.SetActive(true);
            fog.SetFloat(Clear, here.Clear / FullHd);
            fog.SetFloat(Dark, here.View / FullHd);
            fog.SetFloat(Tall, root.FullHeight / (float)Mathf.Max(1, root.FullWidth));
            var at = world.Bodies.Has(view.Player) ? world.Bodies.Get(view.Player).Pos : default;
            fog.SetVector(Past, new Vector4(Mathf.Repeat(at.X * Behind, Repeat), Mathf.Repeat(at.Y * Behind, Repeat), 0f, 0f));
            Mark();
        }

        /// <summary>What features show in the darkness (Core.View's <see cref="DarkMarks"/>) and the camera's eye, by which the shader finds the place in the world behind a pixel.</summary>
        void Mark()
        {
            var n = view.Dark.Fill(markAt, markWay, markTint);
            fog.SetFloat(Marks, n);
            if (n == 0) return;
            fog.SetVectorArray(MarkAt, markAt); fog.SetVectorArray(MarkWay, markWay); fog.SetVectorArray(MarkTint, markTint);
            fog.SetFloat(Clock, (view.Driver.Sim.Tick + view.Driver.Alpha) / Simulation.TickRate);
            var cam = view.Camera.transform;
            var tall = Mathf.Tan(view.Camera.Camera.fieldOfView * Mathf.Deg2Rad / 2f);
            fog.SetVector(Eye, cam.position); fog.SetVector(Ahead, cam.forward); fog.SetVector(Up, cam.up * tall);
            fog.SetVector(Right, cam.right * (tall * root.FullWidth / Mathf.Max(1, root.FullHeight)));
        }

        void Make()
        {
            root = UiRoot.Create("Dark sight", Order, transform);
            var caster = root.GetComponent<GraphicRaycaster>();
            if (caster) caster.enabled = false;   // it is only looked at
            fog = new Material(Resources.Load<Shader>("DarkSight")) { hideFlags = HideFlags.HideAndDontSave };
            var image = new GameObject("Fog", typeof(RectTransform)).AddComponent<RawImage>();
            image.raycastTarget = false;
            image.material = fog;
            var rect = image.rectTransform;
            rect.SetParent(root.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        void OnDestroy() => Scrap.Kill(fog);
    }
}
