using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LinearProgrammingSolver
{
    public class SensitivityResult
    {
        public string VariableName { get; set; } = string.Empty;
        public bool IsBasic { get; set; }
        public double CurrentValue { get; set; }
        public double LowerBound { get; set; } = double.NegativeInfinity;
        public double UpperBound { get; set; } = double.PositiveInfinity;
        public double ShadowPrice { get; set; }
        public double ReducedCost { get; set; }
        public string Recommendation { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"Variable: {VariableName}\n" +
                   $"  Current Value: {CurrentValue:F3}\n" +
                   $"  Range: [{LowerBound:F3}, {UpperBound:F3}]\n" +
                   $"  Shadow Price: {ShadowPrice:F3}\n" +
                   $"  Reduced Cost: {ReducedCost:F3}\n" +
                   $"  Recommendation: {Recommendation}";
        }
    }
}
