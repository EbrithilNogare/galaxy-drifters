using GD.App.Sim;
using GD.Core.View;
using GD.Features.Map.Sim;

namespace GD.App.View
{
    /// <summary>The View features that are on, one line each (docs/architecture.md → Features); the Sim's list is App/Sim/FeatureList.cs.</summary>
    public static class FeatureList
    {
        public static void Start(ViewContext view)
        {
            GD.Features.Flight.View.FlightView.Start(view);
            GD.Features.Sol.View.SolView.Start(view);
            GD.Features.Mining.View.MiningView.Start(view);
            GD.Features.Combat.View.CombatView.Start(view);
            GD.Features.Fit.View.FitView.Start(view);
            GD.Features.Trade.View.TradeView.Start(view);
            GD.Features.Garage.View.GarageView.Start(view);
            GD.Features.Paints.View.PaintsView.Start(view, () => Travel.Galaxy(view.Data, view.Hud.Here?.Id));
            GD.Features.Levels.View.LevelsView.Start(view);
            GD.Features.Daily.View.DailyView.Start(view);
            GD.Features.Keys.View.KeysView.Start(view);   // after Trade (it adds to what a station sells) and Daily (its bar stands on that panel), before Jump (whose panel stands on the bar)
            GD.Features.Achievements.View.AchievementsView.Start(view);
            GD.Features.Settings.View.SettingsView.Start(view);
            GD.Features.Sound.View.SoundView.Start(view);
            GD.Features.Lab.View.LabView.Start(view);
            GD.Features.Skills.View.SkillsView.Start(view);
            GD.Features.Cloak.View.CloakView.Start(view);
            GD.Features.Bell.View.BellView.Start(view);
            GD.Features.Robot.View.RobotView.Start(view);
            GD.Features.Missions.View.MissionsView.Start(view);
            GD.Features.CloudSave.View.CloudSaveView.Start(view);
            GD.Features.Map.View.MapView.Start(view);
            GD.Features.Rim.View.RimView.Start(view);
            GD.Features.Jump.View.JumpView.Start(view);
            GD.Features.IceField.View.IceFieldView.Start(view);
            GD.Features.Webs.View.WebsView.Start(view);
            GD.Features.Books.View.BooksView.Start(view);
            GD.Features.Lairs.View.LairsView.Start(view);   // after Paints (its ships ask for a paint by name) and Combat (it draws their blasts)
            GD.Features.Hush.View.HushView.Start(view);   // after Sol (it adds to who lives in a system)
            GD.Features.SystemRules.View.SystemRulesView.Start(view, RuleText(view));   // after Sol: it says which system this is
            GD.Features.Intro.View.IntroView.Start(view);   // the film of a first new game, over everything (it holds the clock while it plays)
            GD.Features.Guide.View.GuideView.Start(view, new Met(view.Data, view.Hud.Here?.Id));
            GD.Features.Hud.View.HudView.Start(view);   // last: the other Views have put their numbers on view.Hud by now
        }

        /// <summary>The words for the rule of the system the game is in (data/starmap.json "rule", maptuning.json "ruleTexts"); empty without one.</summary>
        static string RuleText(ViewContext view) => MapTuning.Of(view.Data).Rule(Travel.Rule(view.Data, view.Hud.Here?.Id));
    }
}
