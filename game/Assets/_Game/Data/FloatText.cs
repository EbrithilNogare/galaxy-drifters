using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GD.Data
{
    /// <summary>A float as JSON text, the same on every runtime. The class library's own "R" is not: Mono rounds twice and prints
    /// 7.53046274 where CoreCLR prints 7.5304627 (and 1.56129625E+29 for 1.5612962E+29), and it loses the sign of -0, so a save would change
    /// text with the runner. Here the float's exact decimal value is worked out with whole numbers, rounded to 1 to 9 digits until the
    /// number reads back as the same float, and laid out by one rule: plain from 0.0001 up to 999999999, else digits, "E", a sign and at
    /// least two exponent digits (1E-05, 3.4E+38), as CoreCLR's "R" does. A plain whole number ends in ".0".</summary>
    static class FloatText
    {
        const int LargestPlain = 8;    // 123456790.0 is plain, 1.2345679E+09 is not
        const int SmallestPlain = -4;  // 0.0001 is plain, 1E-05 is not
        const uint Base = 1000000000;

        internal static string Of(float value)
        {
            int bits = BitConverter.SingleToInt32Bits(value);
            int biased = (bits >> 23) & 0xFF, fraction = bits & 0x7FFFFF;
            bool negative = bits < 0;
            if (biased == 0 && fraction == 0) return negative ? "-0.0" : "0.0";

            // value = mantissa * 2^power; as decimal digits times 10^scale: 2^power is whole, or 5^-power / 10^-power.
            uint mantissa = (uint)(biased == 0 ? fraction : fraction | 0x800000);
            int power = (biased == 0 ? 1 : biased) - 150;
            var limbs = new List<uint> { mantissa % Base, mantissa / Base };
            int scale = 0;
            if (power >= 0) for (int left = power; left > 0; left -= 29) Multiply(limbs, 1u << Math.Min(left, 29));
            else
            {
                scale = power;
                for (int left = -power; left > 0; left -= 13) Multiply(limbs, Pow5(Math.Min(left, 13)));
            }
            var exact = Digits(limbs);
            int exponent = exact.Length - 1 + scale;   // of the first digit

            string d = null;
            for (int count = 1; count <= 9 && d == null; count++)
            {
                // The two count-digit numbers around the exact value; the nearer one if it reads back, else the other (just above a power of two
                // the gap below is half the gap above, so the farther one can be the only one that does: 1.2621775E-29 and not 1.26217745E-29).
                var down = exact.Length <= count ? exact : exact.Substring(0, count);
                string up = null;
                int upCarry = 0;
                if (down.Length < exact.Length) up = Increment(down, out upCarry);
                bool nearerUp = up != null && RoundsUp(exact, count);
                for (int turn = 0; turn < 2 && d == null; turn++)
                {
                    bool useUp = nearerUp == (turn == 0);
                    var digits = useUp ? up : down;
                    if (digits == null) continue;
                    int carry = useUp ? upCarry : 0;
                    if (!Reads(digits, exponent + carry - (digits.Length - 1), value, negative) && count < 9) continue;
                    exponent += carry;
                    d = digits.TrimEnd('0');
                    if (d.Length == 0) d = "0";
                }
            }

            var sb = new StringBuilder(negative ? "-" : "");
            if (exponent > LargestPlain || exponent < SmallestPlain)
            {
                sb.Append(d[0]);
                if (d.Length > 1) sb.Append('.').Append(d, 1, d.Length - 1);
                sb.Append('E').Append(exponent < 0 ? '-' : '+').Append(Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture));
            }
            else if (exponent >= 0)
            {
                if (d.Length <= exponent + 1) sb.Append(d).Append('0', exponent + 1 - d.Length).Append(".0");
                else sb.Append(d, 0, exponent + 1).Append('.').Append(d, exponent + 1, d.Length - exponent - 1);
            }
            else sb.Append("0.").Append('0', -exponent - 1).Append(d);
            return sb.ToString();
        }

        static uint Pow5(int n)
        {
            uint p = 1;
            for (int i = 0; i < n; i++) p *= 5;
            return p;
        }

        /// <summary>Little-endian base 1 000 000 000 number times a small one.</summary>
        static void Multiply(List<uint> limbs, uint by)
        {
            ulong carry = 0;
            for (int i = 0; i < limbs.Count; i++)
            {
                ulong v = (ulong)limbs[i] * by + carry;
                limbs[i] = (uint)(v % Base);
                carry = v / Base;
            }
            while (carry > 0) { limbs.Add((uint)(carry % Base)); carry /= Base; }
        }

        static string Digits(List<uint> limbs)
        {
            int top = limbs.Count - 1;
            while (limbs[top] == 0) top--;
            var sb = new StringBuilder(limbs[top].ToString(CultureInfo.InvariantCulture));
            for (int i = top - 1; i >= 0; i--) sb.Append(limbs[i].ToString("000000000", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>Does rounding to <paramref name="count"/> digits go up? To nearest, a tie to the even digit.</summary>
        static bool RoundsUp(string exact, int count)
        {
            if (exact[count] != '5') return exact[count] > '5';
            for (int i = count + 1; i < exact.Length; i++) if (exact[i] != '0') return true;
            return (exact[count - 1] - '0') % 2 == 1;
        }

        /// <summary>One more in the last digit; carry is 1 when 9.99 became 10.0 (the digits stay as long, the exponent goes up).</summary>
        static string Increment(string digits, out int carry)
        {
            carry = 0;
            var chars = digits.ToCharArray();
            int at = chars.Length - 1;
            while (at >= 0 && chars[at] == '9') chars[at--] = '0';
            if (at >= 0) { chars[at]++; return new string(chars); }
            carry = 1;
            chars[0] = '1';
            return new string(chars);
        }

        /// <summary>Does the digits-times-power-of-ten read back as this float? (Through double: every runtime parses the same, and a text just
        /// over the float range is still a float.)</summary>
        static bool Reads(string digits, int power, float value, bool negative)
        {
            double parsed = double.Parse(digits + "E" + power.ToString(CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
            return (float)(negative ? -parsed : parsed) == value;
        }

        /// <summary>Reads a number's text as a float; false when it is out of the float range. Through double, like <see cref="Reads"/>.</summary>
        internal static bool TryParse(string text, out float result)
        {
            result = 0f;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return false;
            result = (float)d;
            if (result == 0f && text.StartsWith("-", StringComparison.Ordinal)) result = BitConverter.Int32BitsToSingle(int.MinValue);   // Mono reads -0 as 0
            return !float.IsInfinity(result) && !float.IsNaN(result);
        }
    }
}
