using System;
using System.Text;

namespace GD.Features.CloudSave.Sim
{
    /// <summary>One field of an Account form: its label, whether it shows stars, and what it is to a password manager on the web (the HTML field's name and its autocomplete word).</summary>
    public readonly struct AccountField
    {
        public readonly string Label, Name, Autocomplete;
        public readonly bool Secret;

        AccountField(string label, string name, string autocomplete, bool secret) { Label = label; Name = name; Autocomplete = autocomplete; Secret = secret; }

        /// <summary>The most characters the field takes; the rules (<see cref="AccountRules"/>) judge what is typed.</summary>
        public int Most => Secret ? 2 * AccountRules.PasswordMax : AccountRules.NicknameMax;

        public static AccountField Nickname => new AccountField("Nickname", "username", "username", false);
        /// <summary>The password the account has now.</summary>
        public static AccountField Password(string label) => new AccountField(label, "password", "current-password", true);
        public static AccountField NewPassword(string label) => new AccountField(label, "new-password", "new-password", true);
        public static AccountField Again(string label) => new AccountField(label, "new-password-again", "new-password", true);
    }

    /// <summary>What the web page is told about a form (View/Plugins/PageForm.jslib): a line with the form's name, its action's words and the nickname the passwords belong to
    /// (null when the player types it), then a line per field; tabs between the parts.</summary>
    public static class AccountFields
    {
        public static string Page(string form, string action, string whose, AccountField[] fields)
        {
            var text = new StringBuilder().Append(form).Append('\t').Append(action).Append('\t').Append(whose);
            foreach (var f in fields)
                text.Append('\n').Append(f.Name).Append('\t').Append(f.Autocomplete).Append('\t').Append(f.Secret ? "secret" : "plain").Append('\t').Append(f.Most).Append('\t').Append(f.Label);
            return text.ToString();
        }
    }

    /// <summary>Where a part of the GUI lies on the web page: its box in parts of the canvas (0 to 1, from the top left), so it holds for every pixel density.</summary>
    public readonly struct PagePlace : IEquatable<PagePlace>
    {
        public readonly float Left, Top, Width, Height, Side, Letters;

        PagePlace(float left, float top, float width, float height, float side, float letters) { Left = left; Top = top; Width = width; Height = height; Side = side; Letters = letters; }

        /// <summary>From the box's corners in the screen's pixels (origin at the bottom left); <paramref name="side"/> is the space beside the text and <paramref name="letters"/> the font size, both in parts of the box's height.</summary>
        public static PagePlace Of(float xMin, float yMin, float xMax, float yMax, float side, float letters, int screenW, int screenH)
        {
            float w = Math.Max(1, screenW), h = Math.Max(1, screenH), high = (yMax - yMin) / h;
            return new PagePlace(xMin / w, 1f - yMax / h, (xMax - xMin) / w, high, side * high, letters * high);
        }

        public bool Equals(PagePlace o) => Left == o.Left && Top == o.Top && Width == o.Width && Height == o.Height && Side == o.Side && Letters == o.Letters;
        public override bool Equals(object o) => o is PagePlace p && Equals(p);
        public override int GetHashCode() => ((Left.GetHashCode() * 31 + Top.GetHashCode()) * 31 + Width.GetHashCode()) * 31 + Height.GetHashCode();
    }
}
