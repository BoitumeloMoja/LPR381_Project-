using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LinearProgrammingSolver
{
    public class LPModel
    {
        public OptimizationType Type { get; set; }
        public double[] ObjCoefficients { get; set; } = Array.Empty<double>();
        public List<Constraint> Constraints { get; set; } = new List<Constraint>();
        public VariableType[] SignRestrictions { get; set; } = Array.Empty<VariableType>();

        public int NumVariables => ObjCoefficients.Length;
        public int NumConstraints => Constraints.Count;
        public bool IsIntegerProblem => SignRestrictions.Any(s => s == VariableType.Integer || s == VariableType.Binary);

        public void PrintModelSummary()
        {
            Console.WriteLine($"\nProblem Type: {Type}");
            Console.Write("Objective: " + (Type == OptimizationType.Max ? "Max" : "Min") + " Z = ");
            for (int j = 0; j < NumVariables; j++)
            {
                Console.Write($"{(ObjCoefficients[j] >= 0 ? "+" : "")}{ObjCoefficients[j]:F3}*x{j + 1} ");
            }
            Console.WriteLine("\nConstraints:");
            for (int i = 0; i < NumConstraints; i++)
            {
                Console.Write($"  C{i + 1}: ");
                for (int j = 0; j < NumVariables; j++)
                {
                    Console.Write($"{(Constraints[i].Coefficients[j] >= 0 ? "+" : "")}{Constraints[i].
                        
                        Coefficients[j]:F3}*x{j + 1} ");
                }
                string relStr = Constraints[i].Rel == Relation.LessEqual ? "<=" :
                               (Constraints[i].Rel == Relation.GreaterEqual ? ">=" : "=");
                Console.WriteLine($"{relStr} {Constraints[i].RHS:F3}");
            }
            Console.Write("Sign Restrictions: ");
            for (int j = 0; j < NumVariables; j++)
            {
                Console.Write($"x{j + 1}: {SignRestrictions[j]} ");
            }
            Console.WriteLine();
        }

        public LPModel Clone()
        {
            return new LPModel
            {
                Type = this.Type,
                ObjCoefficients = (double[])this.ObjCoefficients.Clone(),
                SignRestrictions = (VariableType[])this.SignRestrictions.Clone(),
                Constraints = this.Constraints.Select(c => c.Clone()).ToList()
            };
        }
    }

    public class Constraint
    {
        public double[] Coefficients { get; set; } = Array.Empty<double>();
        public Relation Rel { get; set; } // Added this line this:)
        public double RHS { get; set; }
        public int VariableIndex { get; set; } // Added this for branch constraints:)

        public Constraint Clone()
        {
            return new Constraint
            {
                Coefficients = (double[])this.Coefficients.Clone(),
                Rel = this.Rel,
                RHS = this.RHS,
                VariableIndex = this.VariableIndex
            };
        }
    }
}
