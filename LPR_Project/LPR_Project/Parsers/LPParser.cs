using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace LinearProgrammingSolver
{
    public static class LPParser
    {
        public static LPModel ParseFile(string path)
        {
            var lines = File.ReadAllLines(path)
                            .Select(l => l.Trim())
                            .Where(l => !string.IsNullOrWhiteSpace(l))
                            .ToList();

            if (lines.Count < 3)
                throw new Exception("Input file must contain: Objective line, constraints, and sign restrictions.");

            var model = new LPModel();

            string[] objTokens = lines[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            model.Type = objTokens[0].ToLower().StartsWith("max") ? OptimizationType.Max : OptimizationType.Min;

            List<double> objCoeffs = new List<double>();
            for (int i = 1; i < objTokens.Length; i++)
            {
                if (double.TryParse(objTokens[i], NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
                {
                    objCoeffs.Add(val);
                }
            }
            model.ObjCoefficients = objCoeffs.ToArray();
            int numVars = model.ObjCoefficients.Length;

            for (int idx = 1; idx < lines.Count - 1; idx++)
            {
                string line = lines[idx];
                string[] tokens = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                var constraint = new Constraint { Coefficients = new double[numVars] };

                int tIdx = 0;
                for (int v = 0; v < numVars; v++)
                {
                    constraint.Coefficients[v] = double.Parse(tokens[tIdx++], CultureInfo.InvariantCulture);
                }

                string relStr = tokens[tIdx++];
                constraint.Rel = relStr switch
                {
                    "<=" => Relation.LessEqual,
                    ">=" => Relation.GreaterEqual,
                    "=" => Relation.Equal,
                    _ => throw new Exception($"Invalid relation '{relStr}'")
                };

                constraint.RHS = double.Parse(tokens[tIdx], CultureInfo.InvariantCulture);
                model.Constraints.Add(constraint);
            }

            string[] signTokens = lines[^1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            model.SignRestrictions = new VariableType[numVars];

            for (int v = 0; v < Math.Min(numVars, signTokens.Length); v++)
            {
                string s = signTokens[v].ToLower();
                model.SignRestrictions[v] = s switch
                {
                    "bin" => VariableType.Binary,
                    "int" => VariableType.Integer,
                    "urs" => VariableType.URS,
                    "-" => VariableType.StandardNegative,
                    "+" or _ => VariableType.StandardPositive
                };
            }

            return model;
        }
    }
}
