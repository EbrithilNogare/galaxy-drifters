using System.Collections.Generic;
using GD.EditorTools;

namespace GD.Features.Achievements.Editor
{
    /// <summary>Writes the model list of the Achievements View (Features/Achievements/View/Resources/TagModels.asset, a ModelSet): the wall of shift tags, place_tags.glb (art/specs/place_tags.md). A model reaches a
    /// player only when something refers to it, so this asset is that reference. Safe to run again: <c>node tools/unity.js run GD.Features.Achievements.Editor.TagsSetup.Run</c>.</summary>
    public static class TagsSetup
    {
        public const string Folder = "Assets/_Game/Features/Achievements/View/Resources", Asset = Folder + "/TagModels.asset";

        public static List<string> Wanted() => new List<string> { "place_tags" };

        public static void Run()
        {
            System.IO.Directory.CreateDirectory(Folder);
            ModelSetups.Run(Asset, Wanted());
        }
    }
}
