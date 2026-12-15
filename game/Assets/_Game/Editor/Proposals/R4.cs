using System.IO;
using GD.App.View;
using GD.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Design proposals, round 4 (design/proposals.html): pictures only, drawn by the editor into out/unity/r4/&lt;topic&gt;/. Nothing here runs in the game: each variant changes the scene
    /// for one picture and puts it back. Run one topic with the editor (not -nographics), e.g. <c>Unity -batchmode -projectPath game -executeMethod GD.Proposals.R4.Stars -quit</c>.</summary>
    public static class R4
    {
        public static void All() { Stars(); Achievements(); }
        public static void Stars() => Run(StarsR4.Shots);
        public static void Achievements() => Run(AchR4.Shots);
        public static void Achievements3D() { AchR4.Only = "3d"; Run(AchR4.Shots); }

        /// <summary>Opens the game in the editor, frozen after one step, and runs the pictures (round 5 uses it too).</summary>
        internal static void Run(System.Action<GameRoot, Camera> shots)
        {
            ShaderUtil.allowAsyncCompilation = false;
            DataBake.Run();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            LookShot.Warm(cam);
            shots(root, cam);
        }

        /// <summary>out/unity/r4/&lt;topic&gt;/&lt;name&gt;.png (made if missing).</summary>
        public static string Out(string topic, string name)
        {
            var dir = Path.GetFullPath("../out/unity/r4/" + topic);
            Directory.CreateDirectory(dir);
            return dir + "/" + name;
        }

        /// <summary>Moves out/unity/&lt;name&gt;.png (a HudShot picture) into the topic's folder.</summary>
        public static void Keep(string from, string topic, string name)
        {
            var src = Path.GetFullPath("../out/unity/" + from + ".png");
            var dst = Out(topic, name + ".png");
            if (File.Exists(dst)) File.Delete(dst);
            if (File.Exists(src)) File.Move(src, dst);
            var corner = Path.GetFullPath("../out/unity/" + from + "-corner.png");
            if (File.Exists(corner)) File.Delete(corner);
            Debug.Log("R4: " + topic + "/" + name);
        }
    }
}
