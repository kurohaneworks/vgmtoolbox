using System;
using System.Globalization;

namespace VGMToolbox.util
{
    // Parses only numeric offset expressions. The caller has already substituted $V.
    internal sealed class OffsetExpression
    {
        private const int MaxDepth = 64;
        private readonly string text;
        private int position;

        private OffsetExpression(string expression)
        {
            text = expression;
        }

        public static ulong Evaluate(string expression)
        {
            var parser = new OffsetExpression(expression);
            var result = parser.Parse(1, 0);
            if (parser.position != expression.Length) throw new FormatException();
            return Convert.ToUInt64(result, CultureInfo.InvariantCulture);
        }

        private char Current
        {
            get { return position < text.Length ? text[position] : '\0'; }
        }

        private void SkipSpace()
        {
            while (Char.IsWhiteSpace(Current)) position++;
        }

        // Precedence climbing keeps equal-precedence operators left-associative.
        private object Parse(int minimum, int depth)
        {
            if (depth > MaxDepth) throw new FormatException();
            SkipSpace();
            object left;
            char first = Current;
            if (first == '(')
            {
                position++;
                left = Parse(1, depth + 1);
                if (Current != ')') throw new FormatException();
                position++;
            }
            else if (first == '+' || first == '-' || first == '~')
            {
                position++;
                if (first != '~' && Current == first) throw new FormatException();
                left = Parse(7, depth + 1);
                if (first == '-')
                {
                    if (left is ulong && (ulong)left <= Int64.MaxValue)
                        left = -(long)(ulong)left;
                    else
                        left = -Convert.ToDouble(left);
                }
                if (first == '~') left = ~ToInt32(left);
            }
            else
            {
                left = Number();
            }

            while (true)
            {
                SkipSpace();
                int precedence;
                string op = Operator(out precedence);
                if (precedence < minimum) return left;
                position += op.Length;
                object right = Parse(precedence + 1, depth + 1);
                left = Apply(op, left, right);
            }
        }

        private string Operator(out int precedence)
        {
            switch (Current)
            {
                case '|': precedence = 1; return "|";
                case '^': precedence = 2; return "^";
                case '&': precedence = 3; return "&";
                case '<':
                case '>':
                    precedence = 4;
                    if (position + 1 >= text.Length || text[position + 1] != Current)
                        throw new FormatException();
                    if (Current == '<') return "<<";
                    return position + 2 < text.Length && text[position + 2] == '>' ? ">>>" : ">>";
                case '+':
                case '-':
                    if (position + 1 < text.Length && text[position + 1] == Current)
                        throw new FormatException();
                    precedence = 5;
                    return Current.ToString();
                case '*':
                case '/':
                case '%':
                    precedence = 6;
                    return Current.ToString();
                default: precedence = 0; return null;
            }
        }

        private object Number()
        {
            int start = position;
            if (Current == '0' && position + 1 < text.Length &&
                (text[position + 1] == 'x' || text[position + 1] == 'X'))
            {
                position += 2;
                start = position;
                while (Uri.IsHexDigit(Current)) position++;
                return UInt64.Parse(text.Substring(start, position - start),
                    NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            }

            bool octal = Current == '0';
            while (Char.IsDigit(Current))
            {
                if (Current > '7') octal = false;
                position++;
            }
            if (Current != '.' && Current != 'e' && Current != 'E')
            {
                if (start == position) throw new FormatException();
                string digits = text.Substring(start, position - start);
                return octal ? Convert.ToUInt64(digits, 8) :
                    UInt64.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
            }
            if (Current == '.')
            {
                position++;
                while (Char.IsDigit(Current)) position++;
            }
            if (Current == 'e' || Current == 'E')
            {
                position++;
                if (Current == '+' || Current == '-') position++;
                while (Char.IsDigit(Current)) position++;
            }
            return Double.Parse(text.Substring(start, position - start),
                NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        // Bitwise operators truncate and wrap to 32 bits, including for unsigned shifts.
        private static int ToInt32(object value)
        {
            if (value is ulong) return unchecked((int)(ulong)value);
            if (value is decimal) return unchecked((int)(long)((decimal)value % 4294967296m));
            if (value is long) return unchecked((int)(long)value);
            double number = Convert.ToDouble(value);
            if (Double.IsNaN(number) || Double.IsInfinity(number)) return 0;
            return unchecked((int)(long)(number % 4294967296.0));
        }

        private static object Apply(string op, object left, object right)
        {
            double a = Convert.ToDouble(left);
            double b = Convert.ToDouble(right);
            // Large integer literals were evaluated as Int64/UInt64. Avoid losing
            // low bits above 2^53 before the final conversion or a bit mask.
            if (!(left is double) && !(right is double) &&
                (Math.Abs(a) > Int32.MaxValue || Math.Abs(b) > Int32.MaxValue))
            {
                try
                {
                    decimal x = Convert.ToDecimal(left);
                    decimal y = Convert.ToDecimal(right);
                    switch (op)
                    {
                        case "+": return x + y;
                        case "-": return x - y;
                        case "*": return x * y;
                        case "%": if (y != 0) return x % y; break;
                    }
                }
                catch (OverflowException)
                {
                    // Intermediate results outside the integer range use floating point.
                }
            }
            switch (op)
            {
                case "+": return a + b;
                case "-": return a - b;
                case "*": return a * b;
                case "/": return a / b;
                case "%": return a % b;
                case "<<": return ToInt32(left) << ToInt32(right);
                case ">>": return ToInt32(left) >> ToInt32(right);
                case ">>>": return unchecked((uint)ToInt32(left)) >> ToInt32(right);
                case "&": return ToInt32(left) & ToInt32(right);
                case "|": return ToInt32(left) | ToInt32(right);
                case "^": return ToInt32(left) ^ ToInt32(right);
                default: throw new FormatException();
            }
        }
    }
}
