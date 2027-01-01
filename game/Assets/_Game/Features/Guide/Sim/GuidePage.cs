using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Guide.Sim
{
    /// <summary>A line under a page's name: a dot in a colour, one word and a few more. <see cref="Colour"/> is "#rrggbb" or a colour of the GUI by its name.</summary>
    public sealed class GuideMark
    {
        public string Colour { get; }
        public string Word { get; }
        public string Text { get; }
        /// <summary>"topic/id": until the pilot has met that, the line is ???; null: always shown.</summary>
        public string Met { get; }

        /// <summary>How wide the beam of this line is, as a number in words (the drawing "beams"); null: none.</summary>
        public string Wide { get; }

        public GuideMark(string colour, string word, string text, string met, string wide) { Colour = colour; Word = word; Text = text; Met = met; Wide = wide; }
    }

    /// <summary>One page as it is shown, every quote of the data looked up. What is left in braces ("{found}") depends on the pilot: the View writes it.</summary>
    public sealed class GuideSheet
    {
        public string Id { get; internal set; }
        public string Group { get; internal set; }
        public string Name { get; internal set; }
        /// <summary>At most one sentence under the lines; null: none.</summary>
        public string Text { get; internal set; }
        public GuideMark[] Marks { get; internal set; }
        /// <summary>The entry the page is about, when the data made it (<see cref="GuidePage.Each"/>), else null: until the pilot has met it, the page is ???.</summary>
        public string Topic { get; internal set; }
        public string Entry { get; internal set; }
        /// <summary>The picture: a model of Art/Models, an icon of the GUI, or something the View draws (<see cref="GuidePage.Drawn"/>). One of the three.</summary>
        public string Model { get; internal set; }
        public string Icon { get; internal set; }
        public string Draw { get; internal set; }
        /// <summary>The model's paint (colour, accent) and the colour of a rock's veins; null: as it was built.</summary>
        public string[] Paint { get; internal set; }
        public string Vein { get; internal set; }
    }

    /// <summary>An entry of data/guide.json. Without a group it is one itself when it has a name, else words the pages share. With a group it is a page, or with <see cref="Each"/> one page for every entry of a topic, so a new ore has its
    /// page without work. Texts hold no number: they quote it from the data (<see cref="Quotes"/>).</summary>
    public sealed class GuidePage : IEntry, IQuotes, ILinks
    {
        /// <summary>What the View can draw itself: the four bars, a beam for each line, the keys of the keyboard, the ship flown, a module at the pilot's level, the round map over a system's sky.</summary>
        public static string[] Drawn() => new[] { "bars", "beams", "keys", "ship", "module", "map" };

        public string Id { get; }
        public string Group { get; }
        public string Name { get; }
        public string Text { get; private set; }
        public string Each { get; }
        public string Only { get; }
        public bool IsGroup => Group == null && Name != null;
        public bool IsWords => Group == null && Name == null;
        /// <summary>The pages this entry makes (none: a group, words).</summary>
        public IReadOnlyList<GuideSheet> Sheets => sheets;

        readonly List<GuideSheet> sheets = new List<GuideSheet>();
        readonly (string colour, string word, string text, string when, string met, string wide)[] marks;
        readonly string model, icon, draw, vein;
        readonly string[] paint;

        public GuidePage(Fields f)
        {
            Id = f.String("id");
            Group = Maybe(f, "group"); Name = Maybe(f, "name"); Text = Maybe(f, "text");
            Each = Maybe(f, "each"); Only = Maybe(f, "only");
            model = Maybe(f, "model"); icon = Maybe(f, "icon"); draw = Maybe(f, "draw"); vein = Maybe(f, "vein");
            paint = f.Has("paint") ? f.Strings("paint") : null;
            marks = f.Has("marks") ? f.Records("marks", m => (m.String("colour"), m.String("word"), m.String("text"), Maybe(m, "when"), Maybe(m, "met"), Maybe(m, "wide"))) : Array.Empty<(string, string, string, string, string, string)>();
            if (Group == null)
            {
                if (marks.Length > 0 || Each != null || model != null || icon != null || draw != null) throw f.Bad("id", $"is \"{Id}\": only a page (it has a group) has lines and a picture");
                if ((Name == null) == (Text == null)) throw f.Bad("id", $"is \"{Id}\": a group has a name, shared words have a text");
                return;
            }
            if (Name == null) throw f.Bad("name", $"is missing");
            if (marks.Length == 0 || marks.Length > Most) throw f.Bad("marks", $"has {marks.Length}, must be 1 to {Most}");
            if ((model != null ? 1 : 0) + (icon != null ? 1 : 0) + (draw != null ? 1 : 0) != 1) throw f.Bad("id", $"is \"{Id}\": a page has one picture, a model, an icon or a drawing");
            if (draw != null && Array.IndexOf(Drawn(), draw) < 0) throw f.Bad("draw", $"is \"{draw}\", must be one of {string.Join(", ", Drawn())}");
            if (paint != null && paint.Length != 2) throw f.Bad("paint", $"has {paint.Length} colours, must be two");
            if (Only != null && Each == null) throw f.Bad("only", $"is set without \"each\"");
        }

        /// <summary>The most lines of a page: more do not fit under a picture on a small phone.</summary>
        public const int Most = 5;

        static string Maybe(Fields f, string name) => f.Has(name) ? f.String(name) : null;

        public IEnumerable<(string Topic, string Id)> Links() { if (Group != null) yield return ("guide", Group); }

        public void Fill(Quotes from)
        {
            if (Group == null) { Text = from.Fill(Text); return; }
            sheets.Clear();
            if (Each == null) { Add(from, null); return; }
            List<string> ids;
            try { ids = from.Ids(Each, Only); }
            catch (NotInGameException) { return; }   // that feature is not in the game
            foreach (var id in ids) Add(from, id);
        }

        /// <summary>Adds the page, unless it is about something that is not in this game: another feature can go without breaking the cheat sheet (a test says that no page is missing in the whole game).</summary>
        void Add(Quotes from, string entry)
        {
            try { sheets.Add(Sheet(from, entry)); }
            catch (NotInGameException) { }
        }

        GuideSheet Sheet(Quotes from, string entry)
        {
            string Say(string text) => from.Fill(text, Each, entry);
            var lines = new List<GuideMark>();
            foreach (var m in marks)
                if (m.when == null || !(Say(m.when) is "0" or "false" or "")) lines.Add(new GuideMark(Say(m.colour), Say(m.word), Say(m.text), m.met, Say(m.wide)));
            return new GuideSheet
            {
                Id = entry == null ? Id : Id + "." + entry, Group = Group, Name = Say(Name), Text = Say(Text), Marks = lines.ToArray(), Topic = Each, Entry = entry,
                Model = Say(model), Icon = icon, Draw = draw, Vein = Say(vein), Paint = paint == null ? null : Array.ConvertAll(paint, p => Say(p)),
            };
        }

        public static Topic<GuidePage> Topic() => new Topic<GuidePage>("guide", f => new GuidePage(f));
    }
}
