using UnityEngine;

namespace GD.Core.View
{
    /// <summary>How many frames a second the game asks for. A phone build that asks for nothing is held at 30 by Unity; it asks for 60 (not more: the battery). On the web and a desktop the browser or the screen decides. Set once before the first scene, so it
    /// holds in every scene. The Sim keeps its own 30 ticks a second (<see cref="TickDriver"/>).</summary>
    public static class FrameRate
    {
        public const int Phone = 60;

        /// <summary>What <c>Application.targetFrameRate</c> is on this platform (-1: the platform decides).</summary>
        public static int For(RuntimePlatform platform) => platform == RuntimePlatform.Android || platform == RuntimePlatform.IPhonePlayer ? Phone : -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Ask() => Application.targetFrameRate = For(Application.platform);
    }
}
