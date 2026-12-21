#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;
#endif

namespace GD.Core.View.Web
{
    /// <summary>Keeps NoJspi.jslib in the web build: its work is done when the page loads the framework (JSPI off, so a touch does not end in Unity's
    /// "SuspendError ... WebAssembly.promising" alert); the call itself does nothing. Other players compile none of it.</summary>
    public static class NoJspi
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void GD_NoJspi();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Keep() => GD_NoJspi();
#endif
    }
}
