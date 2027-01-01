using System;
using System.Collections.Generic;

namespace GD.Core.View
{
    /// <summary>How a screen is explained: each screen names the page that fits it, the feature that explains things opens it (<see cref="Explain"/>). Without that feature no title bar has a help key.</summary>
    public sealed partial class HudSlots
    {
        readonly Dictionary<string, (string page, string words)> helps = new Dictionary<string, (string, string)>();
        readonly HashSet<string> overs = new HashSet<string>();
        readonly Dictionary<string, (string title, string icon)> titles = new Dictionary<string, (string, string)>();
        readonly Dictionary<string, string> letters = new Dictionary<string, string>();

        /// <summary>Opens the explanation at a page (null: where it was left); the feature that explains things sets it.</summary>
        public Action<string> Explain { get; set; }

        /// <summary>The page that explains a screen (null: no certain one); the help key of its title bar shows a question mark, or <paramref name="words"/>.</summary>
        public void About(string screenId, string page, string words = null) => helps[screenId] = (page, words);

        /// <summary>What the help key of a screen opens and says; false when it has none.</summary>
        public bool TryHelp(string screenId, out string page, out string words)
        {
            var has = helps.TryGetValue(screenId, out var help) && Explain != null;
            (page, words) = has ? help : default;
            return has;
        }

        /// <summary>The screens that have a help key, if anybody explains them (the tests ask).</summary>
        public IEnumerable<string> Explained => helps.Keys;

        /// <summary>Marks a screen as one that is opened over another: closing it goes back to the one it was opened from.</summary>
        public void Over(string screenId) => overs.Add(screenId);
        public bool IsOver(string screenId) => overs.Contains(screenId);

        /// <summary>The words and the icon at the top of a screen that has no key in the menu.</summary>
        public void Title(string screenId, string title, string icon) => titles[screenId] = (title, icon);
        public bool TryTitle(string screenId, out string title, out string icon)
        {
            var has = titles.TryGetValue(screenId, out var t);
            (title, icon) = has ? t : default;
            return has;
        }

        /// <summary>The keys of the keyboard for a deed ("steer": "W A S D"), said by the feature that reads them.</summary>
        public void Letters(string deed, string keys) => letters[deed] = keys;
        public string LettersOf(string deed) => letters.TryGetValue(deed, out var keys) ? keys : null;
    }
}
