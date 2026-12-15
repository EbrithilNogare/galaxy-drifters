using System.IO;
using UnityEditor;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Design proposals, round 5 (design/proposals.html): pictures only, drawn by the editor into out/unity/r5/&lt;topic&gt;/. Nothing here runs in the game.
    /// Run with the editor (not -nographics): <c>Unity -batchmode -projectPath game -executeMethod GD.Proposals.R5.LabMenu -quit</c>.</summary>
    public static class R5
    {
        /// <summary>The Lab screen's menu over the Warm workshop room: twenty designs (LabMenuR5). Needs the room picture first: <c>blender -b --factory-startup -P art/lab_r4.py -- menu</c>.</summary>
        public static void LabMenu()
        {
            ShaderUtil.allowAsyncCompilation = false;
            LabMenuR5.Shots();
        }

        /// <summary>A system's label on the galaxy map: ten designs over today's Map screen (SysLabelR5).</summary>
        public static void SystemLabel() => R4.Run(SysLabelR5.Shots);

        /// <summary>Moves out/unity/&lt;from&gt;.png (a HudShot picture) to out/unity/r5/&lt;topic&gt;/&lt;name&gt;.png.</summary>
        public static void Keep(string from, string topic, string name)
        {
            var src = Path.GetFullPath("../out/unity/" + from + ".png");
            var dst = Out(topic, name + ".png");
            if (File.Exists(dst)) File.Delete(dst);
            if (File.Exists(src)) File.Move(src, dst);
            var corner = Path.GetFullPath("../out/unity/" + from + "-corner.png");
            if (File.Exists(corner)) File.Delete(corner);
            Debug.Log("R5: " + topic + "/" + name);
        }

        /// <summary>out/unity/r5/&lt;topic&gt;/&lt;name&gt; (the folder made if missing).</summary>
        public static string Out(string topic, string name)
        {
            var dir = Path.GetFullPath("../out/unity/r5/" + topic);
            Directory.CreateDirectory(dir);
            return dir + "/" + name;
        }
    }
}
