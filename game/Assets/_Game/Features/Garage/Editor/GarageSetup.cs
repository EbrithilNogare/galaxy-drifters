using System.Collections.Generic;
using GD.EditorTools;

namespace GD.Features.Garage.Editor
{
    /// <summary>Writes the model list of the Garage View (Features/Garage/View/Resources/GarageModels.asset, a ModelSet): the Dry dock place_garage.glb (art/specs/place_garage.md) and its repair robots robot_arm.glb and robot_drone.glb,
    /// with parts.glb (the ships come from App's ShipModels). A model reaches a player only when something refers to it, so this asset is that reference. Safe to run again:
    /// <c>node tools/unity.js run GD.Features.Garage.Editor.GarageSetup.Run</c> (ProjectSetup does not call it; an editmode test fails when the asset is out of date).</summary>
    public static class GarageSetup
    {
        public const string Asset = "Assets/_Game/Features/Garage/View/Resources/GarageModels.asset";

        public static List<string> Wanted() => new List<string> { "place_garage", "robot_arm", "robot_drone" };

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Garage/View/Resources");
            ModelSetups.Run(Asset, Wanted());
        }
    }
}
