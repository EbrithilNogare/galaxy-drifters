using System.Text;

namespace GD.Data
{
    /// <summary>Strict JSON (RFC 8259) into a <see cref="Json"/> tree: no comments, no trailing commas, no NaN or Infinity, no number with a
    /// leading zero, no unescaped control character in a string, no key twice in one object. Depth, text length and number length are
    /// bounded, and the recursion is bounded by the depth, so hostile text cannot freeze the game or fill its memory.</summary>
    sealed class JsonParser
    {
        const int MaxNumberLength = 40;

        readonly string s;
        readonly int maxDepth;
        int pos;

        JsonParser(string text, int maxDepth) { s = text; this.maxDepth = maxDepth; }

        internal static Json Parse(string text, int maxDepth, int maxLength)
        {
            if (text == null) throw new JsonException("there is no text");
            if (text.Length > maxLength) throw new JsonException($"the text has {text.Length} characters; the limit is {maxLength}");
            var p = new JsonParser(text, maxDepth);
            if (text.Length > 0 && text[0] == '﻿') p.pos = 1;
            p.Space();
            var value = p.Value(0);
            p.Space();
            if (p.pos < text.Length) throw p.Fail("there is more text after the value");
            return value;
        }

        JsonException Fail(string what)
        {
            int line = 1, column = 1;
            for (int i = 0; i < pos && i < s.Length; i++)
            {
                if (s[i] == '\n') { line++; column = 1; }
                else column++;
            }
            return new JsonException($"{what} (line {line}, column {column})");
        }

        void Space()
        {
            while (pos < s.Length && (s[pos] == ' ' || s[pos] == '\n' || s[pos] == '\r' || s[pos] == '\t')) pos++;
        }

        char Here() => pos < s.Length ? s[pos] : throw Fail("the text ends too soon");

        Json Value(int depth)
        {
            char c = Here();
            switch (c)
            {
                case '{': return Object(depth + 1);
                case '[': return Array(depth + 1);
                case '"': return Json.Of(String());
                case 't': Word("true"); return Json.Of(true);
                case 'f': Word("false"); return Json.Of(false);
                case 'n': Word("null"); return Json.Null();
                default:
                    if (c == '-' || (c >= '0' && c <= '9')) return Number();
                    throw Fail($"unexpected '{c}' where a value should be");
            }
        }

        void Word(string word)
        {
            if (string.CompareOrdinal(s, pos, word, 0, word.Length) != 0) throw Fail($"unexpected text, \"{word}\" expected");
            pos += word.Length;
        }

        void Enter(int depth)
        {
            if (depth > maxDepth) throw Fail($"nested deeper than {maxDepth} levels");
        }

        Json Array(int depth)
        {
            Enter(depth);
            pos++;
            var array = Json.Arr();
            Space();
            if (Here() == ']') { pos++; return array; }
            while (true)
            {
                Space();
                array.Add(Value(depth));
                Space();
                char c = Here();
                pos++;
                if (c == ']') return array;
                if (c != ',') { pos--; throw Fail("',' or ']' expected"); }
            }
        }

        Json Object(int depth)
        {
            Enter(depth);
            pos++;
            var obj = Json.Obj();
            Space();
            if (Here() == '}') { pos++; return obj; }
            while (true)
            {
                Space();
                if (Here() != '"') throw Fail("a name in quotes expected");
                int at = pos;
                var key = String();
                if (obj.Has(key)) { pos = at; throw Fail($"the name \"{key}\" is twice in one object"); }
                Space();
                if (Here() != ':') throw Fail("':' expected");
                pos++;
                Space();
                obj.Add(key, Value(depth));
                Space();
                char c = Here();
                pos++;
                if (c == '}') return obj;
                if (c != ',') { pos--; throw Fail("',' or '}' expected"); }
            }
        }

        string String()
        {
            int open = pos;
            pos++;
            int from = pos;
            StringBuilder sb = null;
            while (true)
            {
                if (pos >= s.Length) { pos = open; throw Fail("a string is not closed"); }
                char c = s[pos];
                if (c == '"')
                {
                    var text = sb == null ? s.Substring(from, pos - from) : sb.Append(s, from, pos - from).ToString();
                    pos++;
                    return text;
                }
                if (c < ' ') throw Fail("a control character in a string must be escaped");
                if (c != '\\') { pos++; continue; }
                sb = (sb ?? new StringBuilder()).Append(s, from, pos - from);
                pos++;
                sb.Append(Escape());
                from = pos;
            }
        }

        /// <summary>The character after a backslash; leaves pos after the escape.</summary>
        char Escape()
        {
            char c = Here();
            pos++;
            switch (c)
            {
                case '"': return '"';
                case '\\': return '\\';
                case '/': return '/';
                case 'b': return '\b';
                case 'f': return '\f';
                case 'n': return '\n';
                case 'r': return '\r';
                case 't': return '\t';
                case 'u':
                    int code = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        int digit = Hex(Here());
                        if (digit < 0) throw Fail("\\u needs four hex digits");
                        code = code * 16 + digit;
                        pos++;
                    }
                    return (char)code;
                default:
                    pos--;
                    throw Fail($"'\\{c}' is not an escape JSON knows");
            }
        }

        static int Hex(char c) => c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1;

        Json Number()
        {
            int start = pos;
            if (s[pos] == '-') pos++;
            if (pos < s.Length && s[pos] == '0') pos++;
            else Digits();
            if (pos < s.Length && s[pos] == '.') { pos++; Digits(); }
            if (pos < s.Length && (s[pos] == 'e' || s[pos] == 'E'))
            {
                pos++;
                if (pos < s.Length && (s[pos] == '+' || s[pos] == '-')) pos++;
                Digits();
            }
            if (pos - start > MaxNumberLength) { pos = start; throw Fail($"a number of more than {MaxNumberLength} characters"); }
            return Json.NumberText(s.Substring(start, pos - start));
        }

        void Digits()
        {
            if (pos >= s.Length || s[pos] < '0' || s[pos] > '9') throw Fail("a digit expected");
            while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') pos++;
        }
    }
}
