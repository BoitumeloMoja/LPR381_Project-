using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace LinearProgrammingSolver
{
    public class SimplexSolver : ISolver
    {
        public string GetAlgorithmName() => "Primal Simplex Algorithm";
        public bool CanHandleIntegerProblems => false;
        public bool CanHandleContinuousProblems => true;

        public UnifiedSolutionResult Solve(LPModel model, StringBuilder log)
        {
            Logger.Log(log, "\n" + new string('=', 60));
            Logger.Log(log, "            PRIMAL SIMPLEX ALGORITHM EXECUTION               ");
            Logger.Log(log, new string('=', 60));

            for (int i = 0; i < model.NumConstraints; i++)
            {
                if (model.Constraints[i].Rel == Relation.GreaterEqual ||
                    model.Constraints[i].Rel == Relation.Equal)
                {
                    string errorMsg = $"Primal Simplex cannot handle '{model.Constraints[i].Rel}' constraints.\n";
                    Logger.LogError(log, errorMsg);

                    return new UnifiedSolutionResult
                    {
                        IsOptimal = false,
                        IsInfeasible = false,
                        IsUnbounded = false,
                        AlgorithmUsed = AlgorithmType.PrimalSimplex,
                        SolverMessage = "Primal Simplex only supports <= constraints. Use Two-Phase method for >= or = constraints."
                    };
                }
            }

            var result = SolveStandardPrimalSimplex(model, log);
            return result;
        }

        private UnifiedSolutionResult SolveStandardPrimalSimplex(LPModel model, StringBuilder log)
        {
            int numVars = model.NumVariables;
            int numConstraints = model.NumConstraints;
            List<string> colNames = new List<string>();
            for (int i = 0; i < numVars; i++) colNames.Add($"x{i + 1}");
            for (int i = 1; i <= numConstraints; i++) colNames.Add($"s{i}");
            colNames.Add("RHS");

            int totalCols = colNames.Count;
            int totalRows = numConstraints + 1;

            double[,] tableau = new double[totalRows, totalCols];
            int[] basis = new int[numConstraints];
            int sIdx = numVars;

            for (int i = 0; i < numConstraints; i++)
            {
                var c = model.Constraints[i];

                for (int j = 0; j < numVars; j++)
                    tableau[i + 1, j] = c.Coefficients[j];

                tableau[i + 1, sIdx + i] = 1.0;

                tableau[i + 1, totalCols - 1] = c.RHS;

                basis[i] = sIdx + i;
            }

            for (int j = 0; j < numVars; j++)
            {
                tableau[0, j] = (model.Type == OptimizationType.Max) ? -model.ObjCoefficients[j] : model.ObjCoefficients[j];
            }

            for (int j = numVars; j < totalCols - 1; j++)
            {
                tableau[0, j] = 0;
            }

            Logger.Log(log, "\nInitial Tableau:");
            PrintTableau(tableau, basis, colNames, log);

            int iter = 1;
            const int maxIter = 200;
            bool isUnbounded = false;

            while (iter <= maxIter && !isUnbounded)
            {

                int enteringCol = -1;
                double minVal = -1e-6;

                for (int j = 0; j < totalCols - 1; j++)
                {
                    if (tableau[0, j] < minVal)
                    {
                        minVal = tableau[0, j];
                        enteringCol = j;
                    }
                }

                if (enteringCol == -1)
                {
                    Logger.Log(log, $"[✓] Optimality reached at iteration {iter - 1}.");
                    break;
                }


                int leavingRow = -1;
                double minRatio = double.MaxValue;

                for (int i = 1; i < totalRows; i++)
                {
                    if (tableau[i, enteringCol] > 1e-8)
                    {
                        double ratio = tableau[i, totalCols - 1] / tableau[i, enteringCol];
                        if (ratio < minRatio - 1e-10)
                        {
                            minRatio = ratio;
                            leavingRow = i;
                        }
                    }
                }

                if (leavingRow == -1)
                {
                    Logger.Log(log, "[!] Problem is UNBOUNDED.");
                    isUnbounded = true;
                    break;
                }

                Logger.Log(log, $"Iteration {iter}: Entering {colNames[enteringCol]}, " +
                                $"Leaving {colNames[basis[leavingRow - 1]]}");

                double pivotVal = tableau[leavingRow, enteringCol];
                for (int j = 0; j < totalCols; j++)
                    tableau[leavingRow, j] /= pivotVal;

                for (int i = 0; i < totalRows; i++)
                {
                    if (i != leavingRow)
                    {
                        double factor = tableau[i, enteringCol];
                        for (int j = 0; j < totalCols; j++)
                            tableau[i, j] -= factor * tableau[leavingRow, j];
                    }
                }

                basis[leavingRow - 1] = enteringCol;
                PrintTableau(tableau, basis, colNames, log);
                iter++;
            }

            if (isUnbounded)
            {
                return new UnifiedSolutionResult
                {
                    IsOptimal = false,
                    IsUnbounded = true,
                    IsInfeasible = false,
                    AlgorithmUsed = AlgorithmType.PrimalSimplex,
                    SolverMessage = "Problem is unbounded."
                };
            }

            var result = new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.PrimalSimplex,
                IsOptimal = true,
                IsUnbounded = false,
                IsInfeasible = false,
                OptimalValue = tableau[0, totalCols - 1],
                VariableValues = new double[numVars],
                ShadowPrices = new double[numConstraints],
                ReducedCosts = new double[numVars],
                FinalTableau = (double[,])tableau.Clone(),
                ColumnNames = new List<string>(colNames),
                Basis = (int[])basis.Clone(),
                SolutionTime = DateTime.Now,
                IsIntegerSolution = false,
                SolverMessage = "Optimal solution found."
            };

            for (int v = 0; v < numVars; v++)
            {
                for (int i = 0; i < numConstraints; i++)
                {
                    if (basis[i] == v)
                    {
                        result.VariableValues[v] = tableau[i + 1, totalCols - 1];
                        break;
                    }
                }
            }

            for (int i = 0; i < numConstraints; i++)
            {
                int slackIndex = numVars + i;
                if (slackIndex < totalCols - 1)
                    result.ShadowPrices[i] = tableau[0, slackIndex];
            }

            for (int v = 0; v < numVars; v++)
                result.ReducedCosts[v] = tableau[0, v];

            Logger.Log(log, $"\nOptimal Objective Value (Z*) = {result.OptimalValue:F3}");
            for (int v = 0; v < numVars; v++)
                Logger.Log(log, $"x{v + 1} = {result.VariableValues[v]:F3}");

            return result;
        }

        private void PrintTableau(double[,] tableau, int[] basis, List<string> colNames, StringBuilder log)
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
            Logger.Log(log, sb.ToString());
        }
    }
}