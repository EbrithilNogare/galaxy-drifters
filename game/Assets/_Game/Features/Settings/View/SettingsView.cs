using GD.Core.View;
using GD.Features.Settings.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>Settings' View (docs/design/07-ui-controls.md → GUI): reads the player's graphics choices and applies them when the game starts (<see cref="GraphicsPrefs"/>), and puts the Settings screen on the HUD's
    /// gear button. The sections it lists are the screens that features mark with <see cref="HudSlots.Section"/> and the ones plugins add (<see cref="SettingsSections"/>), so removing any of them
    /// just removes its section. No object of its own: it has nothing to draw while the screen is closed.</summary>
    public static class SettingsView
    {
        public const string ScreenId = "Settings";

        public static void Start(ViewContext view)
        {
            var phone = Pixel.IsBig(UnityEngine.Screen.width, UnityEngine.Screen.height, UnityEngine.Screen.dpi, Application.isMobilePlatform);
            SettingsSections.Data = view.Data;
            if (Application.isPlaying)
            {
                var tuning = GraphicsTuning.Of(view.Data);
                GraphicsPrefs.Start(tuning, phone);
                if (GraphicsPrefs.Found is { } found) FoundLine.Show(view, char.ToUpperInvariant(found[0]) + found.Substring(1), tuning.FoundSeconds);
            }
            view.Hud.Screen(ScreenId, (content, big) => content.gameObject.AddComponent<SettingsScreen>().Init(view.Hud, big), SettingsScreen.Wish);
            view.Hud.About(ScreenId, null, "Cheat sheet");
        }
    }
}
