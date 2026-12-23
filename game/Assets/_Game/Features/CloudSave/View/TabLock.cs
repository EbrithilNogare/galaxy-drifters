using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GD.Features.CloudSave.View
{
    public enum TabState { Asking, Ours, Theirs }

    /// <summary>Which browser tab keeps the cloud copy (docs/design/12-save.md → Sync): the first to take the Web Lock keeps it until its page goes (Plugins/TabLock.jslib);
    /// a tab opened after it plays and sends nothing, and the Account screen says so. Elsewhere than the web there are no tabs.</summary>
    public static class TabLock
    {
        /// <summary>The line in the place of the last cloud copy, in a tab that keeps none.</summary>
        public const string OtherTabLine = "Another tab is open: no cloud copy from this one";

        /// <summary>Tests and pictures: the answer in place of the browser's.</summary>
        public static Func<TabState> Read = Browser;

        public static TabState State => Read();

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int GD_SaveTab();
        public static TabState Browser() => (TabState)GD_SaveTab();
#else
        public static TabState Browser() => TabState.Ours;
#endif
    }
}
