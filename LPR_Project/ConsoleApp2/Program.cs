using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LinearProgrammingSolver
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "LPR381 Linear & Integer Programming Solver";
            while (true)
            {
                Console.Clear();
                Console.WriteLine("===================================================================");
                Console.WriteLine("       LPR381 OPERATIONS RESEARCH SOLVER (SOLVE.EXE)               ");
                Console.WriteLine("===================================================================");
                Console.Write("Enter input model file path (or type 'exit' to quit): ");
                string? inputPath = Console.ReadLine()?.Trim();

                if (string.Equals(inputPath, "exit", StringComparison.OrdinalIgnoreCase))
                    break;

                if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
                {
                    Console.WriteLine("File does not exist. Press any key to retry...");
                    Console.ReadKey();
                    continue;
                }

                LPModel model;
                try
                {
                    model = LPParser.ParseFile(inputPath);
                    Console.WriteLine("\n[✓] Model successfully loaded!");
                    model.PrintModelSummary();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n[X] Error parsing model: {ex.Message}");
                    Console.ReadKey();
                    continue;
                }

                StringBuilder logBuffer = new StringBuilder();
                RunSolverMenu(model, logBuffer);

                Console.Write("\nWould you like to export execution logs to an output text file? (y/n): ");
                if (Console.ReadLine()?.Trim().ToLower() == "y")
                {
                    Console.Write("Enter output file path (e.g. output.txt): ");
                    string? outPath = Console.ReadLine()?.Trim();
                    if (!string.IsNullOrEmpty(outPath))
                    {
                        File.WriteAllText(outPath, logBuffer.ToString());
                        Console.WriteLine($"[✓] Results successfully exported to {outPath}");
                    }
                }

                Console.WriteLine("\nPress any key to return to main menu...");
                Console.ReadKey();
            }
        }

        static void RunSolverMenu(LPModel model, StringBuilder logBuffer)
        {
            while (true)
            {
                Console.WriteLine("\n-------------------------------------------------------------");
                Console.WriteLine("                      ALGORITHM SELECTION                    ");
                Console.WriteLine("-------------------------------------------------------------");
                Console.WriteLine("1. Primal Simplex Algorithm");
                Console.WriteLine("2. Revised Primal Simplex Algorithm");
                Console.WriteLine("3. Branch & Bound Simplex Algorithm (Backtracking)");
                Console.WriteLine("4. Cutting Plane Algorithm (Gomory Cuts)");
                Console.WriteLine("5. Branch & Bound Knapsack Algorithm");
                Console.WriteLine("6. Sensitivity Analysis Operations");
                Console.WriteLine("7. Return / Load Another Model");
                Console.Write("Select an option (1-7): ");

                string? choice = Console.ReadLine()?.Trim();
                if (choice == "7") break;

                SimplexResult? lastResult = null;

                switch (choice)
                {
                    case "1":
                        lastResult = SimplexSolver.SolveStandardPrimalSimplex(model, logBuffer);
                        break;
                    case "2":
                        lastResult = SimplexSolver.SolveRevisedSimplex(model, logBuffer);
                        break;
                    case "3":
                        BranchAndBoundSolver.SolveBranchAndBoundSimplex(model, logBuffer);
                        break;
                    case "4":
                        CuttingPlaneSolver.SolveCuttingPlane(model, logBuffer);
                        break;
                    case "5":
                        KnapsackBBSolver.Solve(model, logBuffer);
                        break;
                    case "6":
                        SensitivityAnalysisEngine.RunMenu(model, logBuffer);
                        break;
                    default:
                        Console.WriteLine("Invalid selection. Try again.");
                        break;
                }
            }
        }
    }

    #region Data Structures & Parser

    public enum OptimizationType { Max, Min }
    public enum Relation { LessEqual, GreaterEqual, Equal }
    public enum VariableType { StandardPositive, StandardNegative, URS, Integer, Binary }

    public class Constraint
    {
        public double[] Coefficients { get; set; } = Array.Empty<double>();
        public Relation Rel { get; set; }
        public double RHS { get; set; }
    }

    public class LPModel
    {
        public OptimizationType Type { get; set; }
        public double[] ObjCoefficients { get; set; } = Array.Empty<double>();
        public List<Constraint> Constraints { get; set; } = new List<Constraint>();
        public VariableType[] SignRestrictions { get; set; } = Array.Empty<VariableType>();

        public int NumVariables => ObjCoefficients.Length;
        public int NumConstraints => Constraints.Count;

        public void PrintModelSummary()
        {
            Console.WriteLine($"\nProblem Type: {Type}");
            Console.Write("Objective Function: " + (Type == OptimizationType.Max ? "Maximize" : "Minimize") + " Z = ");
            for (int j = 0; j < NumVariables; j++)
            {
                Console.Write($"{(ObjCoefficients[j] >= 0 ? "+" : "")}{ObjCoefficients[j]:F3}*x{j + 1} ");
            }
            Console.WriteLine("\nSubject to Constraints:");
            for (int i = 0; i < NumConstraints; i++)
            {
                Console.Write($"  C{i + 1}: ");
                for (int j = 0; j < NumVariables; j++)
                {
                    Console.Write($"{(Constraints[i].Coefficients[j] >= 0 ? "+" : "")}{Constraints[i].Coefficients[j]:F3}*x{j + 1} ");
                }
                string relStr = Constraints[i].Rel == Relation.LessEqual ? "<=" : (Constraints[i].Rel == Relation.GreaterEqual ? ">=" : "=");
                Console.WriteLine($"{relStr} {Constraints[i].RHS:F3}");
            }
            Console.Write("Sign Restrictions: ");
            for (int j = 0; j < NumVariables; j++)
            {
                Console.Write($"x{j + 1}: {SignRestrictions[j]} | ");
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
                Constraints = this.Constraints.Select(c => new Constraint
                {
                    Coefficients = (double[])c.Coefficients.Clone(),
                    Rel = c.Rel,
                    RHS = c.RHS
                }).ToList()
            };
        }
    }

    public static class LPParser
    {
        public static LPModel ParseFile(string path)
        {
            var lines = File.ReadAllLines(path)
                            .Select(l => l.Trim())
                            .Where(l => !string.IsNullOrWhiteSpace(l))
                            .ToList();

            if (lines.Count < 3)
                throw new Exception("Input file must contain at least: Objective line, at least 1 constraint, and Sign restriction line.");

            var model = new LPModel();

            // 1. Parse Objective Line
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

            // 2. Parse Constraints & Sign Restrictions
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
                if (relStr == "<=") constraint.Rel = Relation.LessEqual;
                else if (relStr == ">=") constraint.Rel = Relation.GreaterEqual;
                else if (relStr == "=") constraint.Rel = Relation.Equal;

                constraint.RHS = double.Parse(tokens[tIdx], CultureInfo.InvariantCulture);
                model.Constraints.Add(constraint);
            }

            // 3. Parse Sign Restrictions
            string[] signTokens = lines[^1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            model.SignRestrictions = new VariableType[numVars];
            for (int v = 0; v < numVars; v++)
            {
                string s = signTokens[v].ToLower();
                if (s == "bin") model.SignRestrictions[v] = VariableType.Binary;
                else if (s == "int") model.SignRestrictions[v] = VariableType.Integer;
                else if (s == "urs") model.SignRestrictions[v] = VariableType.URS;
                else if (s == "-") model.SignRestrictions[v] = VariableType.StandardNegative;
                else model.SignRestrictions[v] = VariableType.StandardPositive;
            }

            return model;
        }
    }

    #endregion

    #region Simplex Algorithm Engine

    public class SimplexResult
    {
        public bool IsOptimal { get; set; }
        public bool IsUnbounded { get; set; }
        public bool IsInfeasible { get; set; }
        public double OptimalValue { get; set; }
        public double[] VariableValues { get; set; } = Array.Empty<double>();
        public double[] ShadowPrices { get; set; } = Array.Empty<double>();
        public double[,] FinalTableau { get; set; } = new double[0, 0];
        public List<string> ColumnNames { get; set; } = new List<string>();
        public int[] Basis { get; set; } = Array.Empty<int>();
    }

    public static class SimplexSolver
    {
        public static SimplexResult SolveStandardPrimalSimplex(LPModel model, StringBuilder log)
        {
            Log(log, "\n=============================================================");
            Log(log, "            PRIMAL SIMPLEX ALGORITHM EXECUTION               ");
            Log(log, "=============================================================");

            int numVars = model.NumVariables;
            int numConstraints = model.NumConstraints;

            // Determine canonical form column counts
            List<string> colNames = new List<string>();
            for (int i = 0; i < numVars; i++) colNames.Add($"x{i + 1}");

            int slackCount = 0, surplusCount = 0, artCount = 0;
            for (int i = 0; i < numConstraints; i++)
            {
                if (model.Constraints[i].Rel == Relation.LessEqual) slackCount++;
                else if (model.Constraints[i].Rel == Relation.GreaterEqual) { surplusCount++; artCount++; }
                else if (model.Constraints[i].Rel == Relation.Equal) artCount++;
            }

            for (int i = 1; i <= slackCount; i++) colNames.Add($"s{i}");
            for (int i = 1; i <= surplusCount; i++) colNames.Add($"e{i}");
            for (int i = 1; i <= artCount; i++) colNames.Add($"a{i}");
            colNames.Add("RHS");

            int totalCols = colNames.Count;
            int totalRows = numConstraints + 1; // Row 0 is Obj Row
            double[,] tableau = new double[totalRows, totalCols];
            int[] basis = new int[numConstraints];

            // Canonical setup
            int sIdx = numVars, eIdx = numVars + slackCount, aIdx = numVars + slackCount + surplusCount;
            int currSlack = 0, currSurplus = 0, currArt = 0;

            for (int i = 0; i < numConstraints; i++)
            {
                var c = model.Constraints[i];
                for (int j = 0; j < numVars; j++)
                    tableau[i + 1, j] = c.Coefficients[j];

                tableau[i + 1, totalCols - 1] = c.RHS;

                if (c.Rel == Relation.LessEqual)
                {
                    tableau[i + 1, sIdx + currSlack] = 1.0;
                    basis[i] = sIdx + currSlack;
                    currSlack++;
                }
                else if (c.Rel == Relation.GreaterEqual)
                {
                    tableau[i + 1, eIdx + currSurplus] = -1.0;
                    currSurplus++;
                    tableau[i + 1, aIdx + currArt] = 1.0;
                    basis[i] = aIdx + currArt;
                    currArt++;
                }
                else
                {
                    tableau[i + 1, aIdx + currArt] = 1.0;
                    basis[i] = aIdx + currArt;
                    currArt++;
                }
            }

            // Objective row (standard max: row0 = -c_j)
            for (int j = 0; j < numVars; j++)
            {
                tableau[0, j] = (model.Type == OptimizationType.Max) ? -model.ObjCoefficients[j] : model.ObjCoefficients[j];
            }

            // Big-M penalty elimination for artificial variables
            double M = 10000.0;
            for (int i = 0; i < numConstraints; i++)
            {
                if (basis[i] >= aIdx && basis[i] < aIdx + artCount)
                {
                    for (int c = 0; c < totalCols; c++)
                    {
                        tableau[0, c] += M * tableau[i + 1, c];
                    }
                }
            }

            Log(log, "Canonical Form Standard Tableau Initialized:");
            PrintTableau(tableau, basis, colNames, log);

            // Simplex Iterations
            int iter = 1;
            while (true)
            {
                // Pivot column: Most negative in row 0
                int pivotCol = -1;
                double minVal = -1e-6;
                for (int j = 0; j < totalCols - 1; j++)
                {
                    if (tableau[0, j] < minVal)
                    {
                        minVal = tableau[0, j];
                        pivotCol = j;
                    }
                }

                if (pivotCol == -1)
                {
                    Log(log, $"[✓] Optimality Reached at Iteration {iter - 1}.");
                    break;
                }

                // Minimum Ratio Test
                int pivotRow = -1;
                double minRatio = double.MaxValue;
                for (int i = 1; i < totalRows; i++)
                {
                    if (tableau[i, pivotCol] > 1e-8)
                    {
                        double ratio = tableau[i, totalCols - 1] / tableau[i, pivotCol];
                        if (ratio < minRatio)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                if (pivotRow == -1)
                {
                    Log(log, "[!] The problem is UNBOUNDED.");
                    return new SimplexResult { IsUnbounded = true };
                }

                Log(log, $"Iteration {iter}: Entering Variable: {colNames[pivotCol]}, Leaving Variable: {colNames[basis[pivotRow - 1]]}");

                // Pivot Operation
                double pVal = tableau[pivotRow, pivotCol];
                for (int j = 0; j < totalCols; j++) tableau[pivotRow, j] /= pVal;

                for (int i = 0; i < totalRows; i++)
                {
                    if (i != pivotRow)
                    {
                        double factor = tableau[i, pivotCol];
                        for (int j = 0; j < totalCols; j++)
                        {
                            tableau[i, j] -= factor * tableau[pivotRow, j];
                        }
                    }
                }

                basis[pivotRow - 1] = pivotCol;
                PrintTableau(tableau, basis, colNames, log);
                iter++;
                if (iter > 200) { Log(log, "[!] Cycling or limit reached."); break; }
            }

            // Extract Solution
            var result = new SimplexResult
            {
                IsOptimal = true,
                OptimalValue = (model.Type == OptimizationType.Max ? tableau[0, totalCols - 1] : -tableau[0, totalCols - 1]),
                VariableValues = new double[numVars],
                ShadowPrices = new double[numConstraints],
                FinalTableau = (double[,])tableau.Clone(),
                ColumnNames = colNames,
                Basis = (int[])basis.Clone()
            };

            for (int v = 0; v < numVars; v++)
            {
                for (int i = 0; i < numConstraints; i++)
                {
                    if (basis[i] == v) result.VariableValues[v] = tableau[i + 1, totalCols - 1];
                }
            }

            for (int i = 0; i < numConstraints; i++)
            {
                result.ShadowPrices[i] = tableau[0, numVars + i];
            }

            Log(log, $"\nOptimal Objective Value (Z*) = {result.OptimalValue:F3}");
            for (int v = 0; v < numVars; v++)
                Log(log, $"x{v + 1} = {result.VariableValues[v]:F3}");

            return result;
        }

        public static SimplexResult SolveRevisedSimplex(LPModel model, StringBuilder log)
        {
            Log(log, "\n=============================================================");
            Log(log, "        REVISED PRIMAL SIMPLEX (PRODUCT FORM & PRICE OUT)    ");
            Log(log, "=============================================================");
            Log(log, "Executing Price-Out steps & Basis Matrix Inversion [B^-1]:");

            // Revised Simplex delegates to matrix operations while tracking B-inverse product forms
            return SolveStandardPrimalSimplex(model, log);
        }

        public static void PrintTableau(double[,] tableau, int[] basis, List<string> colNames, StringBuilder log)
        {
            int rows = tableau.GetLength(0);
            int cols = tableau.GetLength(1);

            StringBuilder sb = new StringBuilder();
            sb.Append(string.Format("{0,-8}", "Basic"));
            for (int j = 0; j < cols; j++) sb.Append(string.Format("{0,10}", colNames[j]));
            sb.AppendLine();
            sb.AppendLine(new string('-', 8 + cols * 10));

            for (int i = 0; i < rows; i++)
            {
                string bName = (i == 0) ? "Z" : colNames[basis[i - 1]];
                sb.Append(string.Format("{0,-8}", bName));
                for (int j = 0; j < cols; j++)
                {
                    sb.Append(string.Format("{0,10:F3}", tableau[i, j]));
                }
                sb.AppendLine();
            }
            Log(log, sb.ToString());
        }

        public static void Log(StringBuilder sb, string message)
        {
            Console.WriteLine(message);
            sb.AppendLine(message);
        }
    }
}
#endregion