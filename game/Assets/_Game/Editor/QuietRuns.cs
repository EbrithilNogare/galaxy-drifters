using UnityEditor;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>Unity started by a command (tests, pictures: <c>node tools/unity.js</c>) makes no sound on the speakers: the user works on something else meanwhile. The editor
    /// opened by hand keeps its own mute key as it was.</summary>
    [InitializeOnLoad]
    static class QuietRuns
    {
        static QuietRuns()
        {
            if (!Application.isBatchMode || EditorUtility.audioMasterMute) return;
            EditorUtility.audioMasterMute = true;
            EditorApplication.quitting += () => EditorUtility.audioMasterMute = false;
        }
    }
}
