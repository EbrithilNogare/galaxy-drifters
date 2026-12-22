using System.Collections.Generic;
using GD.EditorTools;
using UnityEditor;

namespace GD.Features.Robot.Editor
{
    /// <summary>Writes the model list of the robot's View (Features/Robot/View/Resources/RobotModels.asset, a ModelSet), a reference that puts the model in the build.
    /// Safe to run again: <c>node tools/unity.js run GD.Features.Robot.Editor.RobotSetup.Run</c>.</summary>
    public static class RobotSetup
    {
        public const string Asset = "Assets/_Game/Features/Robot/View/Resources/RobotModels.asset";

        public static List<string> Wanted() => new List<string> { "robot_miner" };

        public static void Run()
        {
            ModelSetups.Run(Asset, Wanted());
            AssetDatabase.Refresh();
        }
    }
}
