using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace LinearProgrammingSolver
{
    public class RevisedSimplexSolver : ISolver
    {
        public string GetAlgorithmName() => "Revised Primal Simplex Algorithm";
        public bool CanHandleIntegerProblems => false;
        public bool CanHandleContinuousProblems => true;

        public UnifiedSolutionResult Solve(LPModel model, StringBuilder log)
        {
            Logger.Log(log, "\n" + new string('=', 60));
            Logger.Log(log, "        REVISED PRIMAL SIMPLEX ALGORITHM                      ");
            Logger.Log(log, new string('=', 60));

            var result = SolveRevisedSimplex(model, log);
            return result;
        }

        private UnifiedSolutionResult SolveRevisedSimplex(LPModel model, StringBuilder log)
        {
            int m = model.NumConstraints;
            int n = model.NumVariables;
            double[,] A = new double[m, n];
            double[] b = new double[m];
            double[] c = model.ObjCoefficients;

            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                    A[i, j] = model.Constraints[i].Coefficients[j];
                b[i] = model.Constraints[i].RHS;
            }

            int[] basis = new int[m];
            for (int i = 0; i < m; i++)
                basis[i] = n + i;

            double[,] B_inv = IdentityMatrix(m);
            double[] xB = Multiply(B_inv, b);

            Logger.Log(log, "\nInitial Basis:");
            string basisStr = string.Join(", ", basis.Select(i => $"x{i + 1}"));
            Logger.Log(log, $"  Basic variables: {basisStr}");
            Logger.Log(log, $"  Basic solution: [{string.Join(", ", xB.Select(v => $"{v:F3}"))}]");

            int iter = 0;
            const int maxIter = 200;
            bool isOptimal = false;
            bool isUnbounded = false;

            while (iter < maxIter && !isOptimal && !isUnbounded)
            {
                iter++;
                Logger.Log(log, $"\n=== Iteration {iter} ===");

                double[] cB = GetBasicCosts(c, basis, n);
                double[] pi = Multiply(cB, B_inv);

                Logger.Log(log, $"  Shadow prices (π): [{string.Join(", ", pi.Select(v => $"{v:F3}"))}]");

                double[] reducedCosts = new double[n + m];
                int enteringCol = -1;
                double minReducedCost = -1e-6;

                for (int j = 0; j < n + m; j++)
                {
                    if (!IsBasic(j, basis))
                    {
                        double[] A_j = GetColumn(A, j, n, m);
                        double rj = DotProduct(pi, A_j) - GetObjectiveCoeff(c, j, n);
                        reducedCosts[j] = rj;

                        if (rj < minReducedCost)
                        {
                            minReducedCost = rj;
                            enteringCol = j;
                        }
                    }
                }

                var nonBasicReducedCosts = new List<string>();
                for (int j = 0; j < n + m; j++)
                {
                    if (!IsBasic(j, basis))
                        nonBasicReducedCosts.Add($"x{j + 1}: {reducedCosts[j]:F3}");
                }
                Logger.Log(log, $"  Reduced costs: {string.Join(", ", nonBasicReducedCosts)}");

                if (enteringCol == -1)
                {
                    Logger.Log(log, $"[✓] Optimal solution found at iteration {iter}!");
                    isOptimal = true;
                    break;
                }

                Logger.Log(log, $"  Entering variable: x{enteringCol + 1} (reduced cost = {minReducedCost:F3})");

                double[] A_entering = GetColumn(A, enteringCol, n, m);
                double[] d = Multiply(B_inv, A_entering);

                Logger.Log(log, $"  Direction vector (d): [{string.Join(", ", d.Select(v => $"{v:F3}"))}]");

                int leavingRow = -1;
                double minRatio = double.MaxValue;

                for (int i = 0; i < m; i++)
                {
                    if (d[i] > 1e-8)
                    {
                        double ratio = xB[i] / d[i];
                        if (ratio < minRatio)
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

                Logger.Log(log, $"  Leaving variable: x{basis[leavingRow] + 1} (θ = {minRatio:F3})");

                for (int i = 0; i < m; i++)
                    xB[i] -= minRatio * d[i];
                xB[leavingRow] = minRatio;
                B_inv = UpdateBasisInverse(B_inv, d, leavingRow);
                basis[leavingRow] = enteringCol;

                Logger.Log(log, $"  Updated basis: [{string.Join(", ", basis.Select(i => $"x{i + 1}"))}]");
                Logger.Log(log, $"  Basic solution: [{string.Join(", ", xB.Select(v => $"{v:F3}"))}]");

                Logger.Log(log, "  B⁻¹ (Basis Inverse):");
                for (int i = 0; i < m; i++)
                {
                    string row = string.Join(", ", Enumerable.Range(0, m).Select(j => $"{B_inv[i, j]:F3}"));
                    Logger.Log(log, $"    [{row}]");
                }
            }

            if (isUnbounded)
            {
                return new UnifiedSolutionResult
                {
                    IsOptimal = false,
                    IsUnbounded = true,
                    IsInfeasible = false,
                    AlgorithmUsed = AlgorithmType.RevisedSimplex,
                    SolverMessage = "Problem is unbounded."
                };
            }

            if (iter >= maxIter)
            {
                return new UnifiedSolutionResult
                {
                    IsOptimal = false,
                    IsUnbounded = false,
                    IsInfeasible = false,
                    AlgorithmUsed = AlgorithmType.RevisedSimplex,
                    SolverMessage = "Maximum iterations reached."
                };
            }

            double[] solution = new double[n];
            for (int i = 0; i < m; i++)
            {
                if (basis[i] < n)
                    solution[basis[i]] = xB[i];
            }

            double optimalValue = 0;
            for (int j = 0; j < n; j++)
                optimalValue += c[j] * solution[j];

            double[] cB_final = GetBasicCosts(c, basis, n);
            double[] shadowPrices = Multiply(cB_final, B_inv);

            Logger.Log(log, $"\nOptimal Objective Value (Z*) = {optimalValue:F3}");
            for (int v = 0; v < n; v++)
                Logger.Log(log, $"x{v + 1} = {solution[v]:F3}");

            List<string> colNames = new List<string>();
            for (int i = 0; i < n; i++) colNames.Add($"x{i + 1}");
            for (int i = 1; i <= m; i++) colNames.Add($"s{i}");
            colNames.Add("RHS");

            double[,] finalTableau = BuildFinalTableau(A, B_inv, basis, xB, c, n, m, colNames);

            return new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.RevisedSimplex,
                IsOptimal = true,
                IsUnbounded = false,
                IsInfeasible = false,
                OptimalValue = optimalValue,
                VariableValues = solution,
                ShadowPrices = shadowPrices,
                FinalTableau = finalTableau,
                ColumnNames = colNames,
                Basis = basis,
                SolutionTime = DateTime.Now,
                IsIntegerSolution = false,
                SolverMessage = "Optimal solution found."
            };
        }

        private double[,] IdentityMatrix(int size)
        {
            double[,] I = new double[size, size];
            for (int i = 0; i < size; i++)
                I[i, i] = 1.0;
            return I;
        }

        private double[] Multiply(double[,] matrix, double[] vector)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);
            double[] result = new double[rows];

            for (int i = 0; i < rows; i++)
            {
                double sum = 0;
                for (int j = 0; j < cols; j++)
                    sum += matrix[i, j] * vector[j];
                result[i] = sum;
            }
            return result;
        }

        private double[] Multiply(double[] vector, double[,] matrix)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);
            double[] result = new double[cols];

            for (int j = 0; j < cols; j++)
            {
                double sum = 0;
                for (int i = 0; i < rows; i++)
                    sum += vector[i] * matrix[i, j];
                result[j] = sum;
            }
            return result;
        }

        private double[,] Multiply(double[,] A, double[,] B)
        {
            int rows = A.GetLength(0);
            int cols = B.GetLength(1);
            int inner = A.GetLength(1);
            double[,] result = new double[rows, cols];

            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    for (int k = 0; k < inner; k++)
                        result[i, j] += A[i, k] * B[k, j];
            return result;
        }

        private double DotProduct(double[] a, double[] b)
        {
            double sum = 0;
            for (int i = 0; i < a.Length; i++)
                sum += a[i] * b[i];
            return sum;
        }

        private bool IsBasic(int col, int[] basis)
        {
            for (int i = 0; i < basis.Length; i++)
                if (basis[i] == col)
                    return true;
            return false;
        }

        private double[] GetBasicCosts(double[] c, int[] basis, int numVars)
        {
            double[] cB = new double[basis.Length];
            for (int i = 0; i < basis.Length; i++)
            {
                if (basis[i] < numVars)
                    cB[i] = c[basis[i]];
                else
                    cB[i] = 0;
            }
            return cB;
        }

        private double GetObjectiveCoeff(double[] c, int col, int numVars)
        {
            if (col < numVars)
                return c[col];
            else
                return 0;
        }

        private double[] GetColumn(double[,] A, int col, int numVars, int numConstraints)
        {
            if (col < numVars)
            {
                double[] result = new double[numConstraints];
                for (int i = 0; i < numConstraints; i++)
                    result[i] = A[i, col];
                return result;
            }
            else
            {
                int slackIndex = col - numVars;
                double[] result = new double[numConstraints];
                result[slackIndex] = 1.0;
                return result;
            }
        }

        private double[,] UpdateBasisInverse(double[,] B_inv, double[] d, int pivotRow)
        {
            int m = B_inv.GetLength(0);
            double[,] E = IdentityMatrix(m);

            for (int i = 0; i < m; i++)
            {
                if (i == pivotRow)
                    E[pivotRow, i] = 1.0 / d[pivotRow];
                else
                    E[i, pivotRow] = -d[i] / d[pivotRow];
            }

            return Multiply(E, B_inv);
        }

        private double[,] BuildFinalTableau(double[,] A, double[,] B_inv, int[] basis,
                                            double[] xB, double[] c, int numVars,
                                            int numConstraints, List<string> colNames)
        {
            int totalCols = numVars + numConstraints + 1;
            int totalRows = numConstraints + 1;
            double[,] tableau = new double[totalRows, totalCols];

            for (int i = 0; i < numConstraints; i++)
                tableau[i + 1, totalCols - 1] = xB[i];

            for (int i = 0; i < numConstraints; i++)
            {
                for (int j = 0; j < numVars + numConstraints; j++)
                {
                    double[] A_j = GetColumn(A, j, numVars, numConstraints);
                    double val = 0;
                    for (int k = 0; k < numConstraints; k++)
                        val += B_inv[i, k] * A_j[k];
                    tableau[i + 1, j] = val;
                }
            }

            double[] cB = GetBasicCosts(c, basis, numVars);
            double[] pi = Multiply(cB, B_inv);

            for (int j = 0; j < numVars + numConstraints; j++)
            {
                double[] A_j = GetColumn(A, j, numVars, numConstraints);
                tableau[0, j] = DotProduct(pi, A_j) - GetObjectiveCoeff(c, j, numVars);
            }
            tableau[0, totalCols - 1] = DotProduct(cB, xB);

            return tableau;
        }
    }
}