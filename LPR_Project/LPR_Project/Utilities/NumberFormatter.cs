using System;
using System.Globalization;

namespace LinearProgrammingSolver
{
    public static class NumberFormatter
    {
        private const double EPS = 0.0000001;

        public static string Format(double value)
        {
            double displayValue = Math.Abs(value) < EPS ? 0 : value;
            return displayValue.ToString("F3", CultureInfo.InvariantCulture);
        }
    }
}
