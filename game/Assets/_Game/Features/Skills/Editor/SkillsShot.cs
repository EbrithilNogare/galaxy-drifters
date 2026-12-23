using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Levels.Sim;
using GD.Features.Skills.Sim;
using GD.Features.Skills.View;
using UnityEngine;

namespace GD.Features.Skills.Editor
{
    /// <summary>The skill honeycomb (out/unity/skills*.png): some skills learned and one chosen, on a desktop and two phones, and the sign with the key that takes all points back.</summary>
    public static class SkillsShot
    {
        [SnapshotShot(110)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            var sim = root.Driver.Sim;
            sim.Send(new Command(LevelsFeature.Grant, 1, new Vec2(LevelsFeature.TotalAt(12, LevelTuning.Of(GameData.Load()).PerLevel), 0)));
            root.Driver.Step(2);
            foreach (var id in new[] { "mining-1", "mining-2", "mining-3", "trade-1", "trade-3", "combat-1", "science-1", "science-2" }) { sim.Send(new Command(SkillsFeature.LearnOf(id), 1)); root.Driver.Step(1); }
            HudShot.Crisp(() =>
            {
                void Show(HudView h, string id) { h.Open(SkillsView.Screen); h.GetComponentInChildren<SkillScreen>().Pose(0f, id); }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "skills", h => Show(h, "mining-5"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "skills-scanner", h => Show(h, "mining-1"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "skills-sign", h => Show(h, "Sign"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "skills-phone", h => Show(h, "mining-5"));
                HudShot.Take(root, cam, hud, 844, 390, true, "skills-small", h => Show(h, "free-jumps"));
                HudShot.Take(root, cam, hud, 667, 375, true, "skills-least", h => Show(h, "mining-10"));
            });
            hud.Close();
        }
    }
}
