using System;

namespace VGMToolbox.util
{
    public class MathUtil
    {
        public static string Evaluate(string expression)
        {
            if (String.IsNullOrWhiteSpace(expression)) return "0";

            try
            {
                // Preserve midpoint-to-even rounding and the legacy signed output.
                ulong value = OffsetExpression.Evaluate(expression);
                return Convert.ToString(unchecked((long)value), 10);
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }

        public static long RoundUpToByteAlignment(long valueToRound, long byteAlignment)
        {
            long roundedValue = -1;

            roundedValue = (valueToRound + byteAlignment - 1) / byteAlignment * byteAlignment;

            return roundedValue;
        }

        public static ulong RoundUpToByteAlignment(ulong valueToRound, ulong byteAlignment)
        {
            ulong roundedValue;

            roundedValue = (valueToRound + byteAlignment - 1) / byteAlignment * byteAlignment;

            return roundedValue;
        }
    }

}
