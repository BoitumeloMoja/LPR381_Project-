using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

namespace LinearProgrammingSolver
{
    public class CuttingPlaneSolver : ISolver
    {
        private const double EPS = 0.000001;
        private const int MAX_ITERATIONS = 30;

        public string GetAlgorithmName() => "Cutting Plane Algorithm (Gomory Cuts)";
        public bool CanHandleIntegerProblems => true;
        public bool CanHandleContinuousProblems => false;

        public UnifiedSolutionResult Solve(LPModel model, StringBuilder log)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            Logger.Log(log, "\n" + new string('=', 70));
            Logger.Log(log, "                       CUTTING PLANE ALGORITHM");
            Logger.Log(log, new string('=', 70));

            if (!CanUseCuttingPlane(model, log))
            {
                return new UnifiedSolutionResult
                {
                    AlgorithmUsed = AlgorithmType.CuttingPlane,
                    IsOptimal = false,
                    SolverMessage = "Cutting Plane currently supports max models with <= constraints and integer/bin non-negative variables."
                };
            }

            Logger.Log(log, "\nORIGINAL INTEGER PROGRAMMING MODEL");
            PrintModel(model, log);

            LPModel relaxedModel = BuildRelaxedModel(model);

            Logger.Log(log, "\nRELAXED PROGRAMMING MODEL");
            PrintModel(relaxedModel, log);

            var work = BuildInitialTableau(relaxedModel);
            Logger.Log(log, "\nCANONICAL FORM");
            PrintTableau(work.Tableau, work.Basis, work.ColumnNames, log);

            Logger.Log(log, "\nINITIAL SIMPLEX");
            if (!RunPrimalSimplex(work, log))
            {
                return BuildFailedResult("LP relaxation could not be solved.", work);
            }

            work.LPRelaxationObjective = work.Tableau[0, LastCol(work)];

            List<Cut> cuts = new List<Cut>();
            int cutNumber = 1;

            while (cutNumber <= MAX_ITERATIONS)
            {
                double[] values = GetDecisionVariableValues(work);

                Logger.Log(log, "\nINTEGER CHECK");
                int selectedVariable = SelectFractionalVariable(model, values, log);

                if (selectedVariable == -1)
                {
                    Logger.LogSuccess(log, "All required integer variables are whole numbers.");
                    Logger.LogSuccess(log, "INTEGER OPTIMUM FOUND.");
                    return BuildOptimalResult(model, work, cuts, cutNumber - 1, log);
                }

                int sourceRow = FindBasicRow(work.Basis, selectedVariable);
                if (sourceRow == -1)
                {
                    return BuildFailedResult("Selected variable was not basic in the final tableau.", work);
                }

                Logger.Log(log, "\n" + new string('-', 60));
                Logger.Log(log, $"CUT {cutNumber}");
                Logger.Log(log, new string('-', 60));
                Logger.Log(log, $"Selected variable: x{selectedVariable + 1}");
                Logger.Log(log, "Reason: fractional part closest to 0.5");
                Logger.Log(log, "Tie-break rule: lower variable subscript selected if distances are equal");

                Cut cut = AddGomoryCut(work, sourceRow, cutNumber, log);
                cuts.Add(cut);

                Logger.Log(log, "\n" + new string('-', 60));
                Logger.Log(log, $"DUAL SIMPLEX AFTER CUT {cutNumber}");
                Logger.Log(log, new string('-', 60));
                if (!RunDualSimplex(work, log))
                {
                    return BuildFailedResult("Dual Simplex could not restore feasibility after the cut.", work);
                }

                cutNumber++;
            }

            return BuildFailedResult("Maximum Cutting Plane iterations reached.", work);
        }

        public UnifiedSolutionResult SolveDualityAnalysis(LPModel model, StringBuilder log)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            if (model.Type != OptimizationType.Max)
            {
                Logger.LogWarning(log, "Duality analysis currently supports max models with <= constraints.");
                return BuildSimpleMessageResult("Duality analysis currently supports max models with <= constraints.");
            }

            for (int i = 0; i < model.NumConstraints; i++)
            {
                if (model.Constraints[i].Rel != Relation.LessEqual || model.Constraints[i].RHS < -EPS)
                {
                    Logger.LogWarning(log, "Duality analysis currently supports <= constraints with non-negative RHS values.");
                    return BuildSimpleMessageResult("Duality analysis currently supports <= constraints with non-negative RHS values.");
                }
            }

            LPModel relaxedModel = BuildRelaxedModel(model);
            var primalWork = BuildInitialTableau(relaxedModel);

            Logger.Log(log, "\nPRIMAL SIMPLEX FOR DUALITY COMPARISON");
            if (!RunPrimalSimplex(primalWork, log))
                return BuildSimpleMessageResult("Primal model could not be solved for duality analysis.");

            var primalResult = BuildRelaxationResult(primalWork);
            RunDualitySection(relaxedModel, primalResult, log);

            return BuildSimpleMessageResult("Duality analysis completed.");
        }

        private LPModel BuildRelaxedModel(LPModel model)
        {
            LPModel relaxedModel = model.Clone();
            for (int i = 0; i < relaxedModel.SignRestrictions.Length; i++)
            {
                if (relaxedModel.SignRestrictions[i] == VariableType.Binary)
                {
                    relaxedModel.Constraints.Add(CreateBinaryLimit(relaxedModel.NumVariables, i));
                    relaxedModel.SignRestrictions[i] = VariableType.StandardPositive;
                }
                else if (relaxedModel.SignRestrictions[i] == VariableType.Integer)
                {
                    relaxedModel.SignRestrictions[i] = VariableType.StandardPositive;
                }
            }

            return relaxedModel;
        }

        private bool CanUseCuttingPlane(LPModel model, StringBuilder log)
        {
            if (model.Type != OptimizationType.Max)
            {
                Logger.LogWarning(log, "This Cutting Plane version currently expects a maximization model.");
                return false;
            }

            if (!model.IsIntegerProblem)
            {
                Logger.LogWarning(log, "Cutting Plane should be used on an integer or binary model.");
                return false;
            }

            for (int i = 0; i < model.NumConstraints; i++)
            {
                if (model.Constraints[i].Rel != Relation.LessEqual || model.Constraints[i].RHS < -EPS)
                {
                    Logger.LogWarning(log, "This Cutting Plane version currently expects <= constraints with non-negative RHS values.");
                    return false;
                }
            }

            for (int i = 0; i < model.SignRestrictions.Length; i++)
            {
                if (model.SignRestrictions[i] != VariableType.Integer &&
                    model.SignRestrictions[i] != VariableType.Binary &&
                    model.SignRestrictions[i] != VariableType.StandardPositive)
                {
                    Logger.LogWarning(log, "This Cutting Plane version currently expects non-negative variables.");
                    return false;
                }
            }

            return true;
        }

        private TableauState BuildInitialTableau(LPModel model)
        {
            int numVars = model.NumVariables;
            int numConstraints = model.NumConstraints;
            List<string> colNames = new List<string>();

            for (int i = 0; i < numVars; i++) colNames.Add($"x{i + 1}");
            for (int i = 0; i < numConstraints; i++) colNames.Add($"s{i + 1}");
            colNames.Add("RHS");

            double[,] tableau = new double[numConstraints + 1, colNames.Count];
            int[] basis = new int[numConstraints];

            for (int j = 0; j < numVars; j++)
                tableau[0, j] = -model.ObjCoefficients[j];

            for (int i = 0; i < numConstraints; i++)
            {
                for (int j = 0; j < numVars; j++)
                    tableau[i + 1, j] = model.Constraints[i].Coefficients[j];

                int slackCol = numVars + i;
                tableau[i + 1, slackCol] = 1;
                tableau[i + 1, colNames.Count - 1] = model.Constraints[i].RHS;
                basis[i] = slackCol;
            }

            return new TableauState
            {
                Tableau = tableau,
                Basis = basis,
                ColumnNames = colNames,
                NumOriginalVariables = numVars,
                NumOriginalConstraints = numConstraints
            };
        }

        private Constraint CreateBinaryLimit(int numVars, int variableIndex)
        {
            double[] coefficients = new double[numVars];
            coefficients[variableIndex] = 1;

            return new Constraint
            {
                Coefficients = coefficients,
                Rel = Relation.LessEqual,
                RHS = 1
            };
        }

        private bool RunPrimalSimplex(TableauState work, StringBuilder log)
        {
            int iteration = 0;
            PrintTableau(work.Tableau, work.Basis, work.ColumnNames, log);

            while (iteration < MAX_ITERATIONS)
            {
                int enteringCol = -1;
                double mostNegative = -EPS;

                for (int j = 0; j < LastCol(work); j++)
                {
                    if (work.Tableau[0, j] < mostNegative)
                    {
                        mostNegative = work.Tableau[0, j];
                        enteringCol = j;
                    }
                }

                if (enteringCol == -1)
                {
                    Logger.LogSuccess(log, $"LP relaxation optimal after {iteration} simplex iterations.");
                    PrintCurrentSolution(work, log);
                    return true;
                }

                int leavingRow = -1;
                double bestRatio = double.MaxValue;

                for (int i = 1; i < Rows(work); i++)
                {
                    if (work.Tableau[i, enteringCol] > EPS)
                    {
                        double ratio = work.Tableau[i, LastCol(work)] / work.Tableau[i, enteringCol];
                        if (ratio < bestRatio)
                        {
                            bestRatio = ratio;
                            leavingRow = i;
                        }
                    }
                }

                if (leavingRow == -1)
                {
                    Logger.LogWarning(log, "LP relaxation is unbounded.");
                    return false;
                }

                iteration++;
                Logger.Log(log, $"\nTableau {iteration}");
                Logger.Log(log, $"Pivot column: {work.ColumnNames[enteringCol]}");
                Logger.Log(log, $"Pivot row: {work.ColumnNames[work.Basis[leavingRow - 1]]}");
                Logger.Log(log, $"Pivot element: {F(work.Tableau[leavingRow, enteringCol])}");

                Pivot(work, leavingRow, enteringCol);
                PrintTableau(work.Tableau, work.Basis, work.ColumnNames, log);
            }

            Logger.LogWarning(log, "Simplex iteration limit reached.");
            return false;
        }

        private Cut AddGomoryCut(TableauState work, int sourceRow, int cutNumber, StringBuilder log)
        {
            int oldRows = Rows(work);
            int oldCols = Cols(work);
            int oldRhsCol = oldCols - 1;
            int newSlackCol = oldCols - 1;
            int newRhsCol = oldCols;
            double[,] newTableau = new double[oldRows + 1, oldCols + 1];

            for (int i = 0; i < oldRows; i++)
            {
                for (int j = 0; j < oldRhsCol; j++)
                    newTableau[i, j] = work.Tableau[i, j];

                newTableau[i, newRhsCol] = work.Tableau[i, oldRhsCol];
            }

            double rhsFraction = Fraction(work.Tableau[sourceRow, oldRhsCol]);
            double[] displayedCoefficients = new double[oldRhsCol];

            Logger.Log(log, "\nSource tableau row:");
            Logger.Log(log, FormatSourceRow(work, sourceRow, oldRhsCol));

            Logger.Log(log, "\nFractional parts:");
            for (int j = 0; j < oldRhsCol; j++)
            {
                double fraction = Fraction(work.Tableau[sourceRow, j]);
                displayedCoefficients[j] = fraction;
                newTableau[oldRows, j] = -fraction;

                if (Math.Abs(fraction) > EPS)
                    Logger.Log(log, $"fraction({F(work.Tableau[sourceRow, j])}) = {F(fraction)}");
            }
            Logger.Log(log, $"fraction({F(work.Tableau[sourceRow, oldRhsCol])}) = {F(rhsFraction)}");

            newTableau[oldRows, newSlackCol] = 1;
            newTableau[oldRows, newRhsCol] = -rhsFraction;

            string cutName = $"g{cutNumber}";
            string generatedCut = FormatEquation(displayedCoefficients, work.ColumnNames, " >= ", rhsFraction, false, "");
            string canonicalCut = FormatEquation(displayedCoefficients, work.ColumnNames, " = ", -rhsFraction, true, cutName);

            work.ColumnNames.Insert(newSlackCol, $"g{cutNumber}");
            int[] newBasis = new int[work.Basis.Length + 1];
            Array.Copy(work.Basis, newBasis, work.Basis.Length);
            newBasis[newBasis.Length - 1] = newSlackCol;

            work.Tableau = newTableau;
            work.Basis = newBasis;

            Logger.Log(log, "\nGenerated Gomory Cut:");
            Logger.Log(log, generatedCut);
            Logger.Log(log, "\nCanonical Cut:");
            Logger.Log(log, canonicalCut);
            Logger.Log(log, "\nTableau after adding the cut:");
            PrintTableau(work.Tableau, work.Basis, work.ColumnNames, log);

            return new Cut
            {
                Iteration = cutNumber,
                Coefficients = displayedCoefficients,
                RHS = rhsFraction,
                CutType = "Gomory Fractional Cut",
                IsValid = true
            };
        }

        private bool RunDualSimplex(TableauState work, StringBuilder log, string variablePrefix = "x", bool printSolution = true)
        {
            int iteration = 0;

            while (iteration < MAX_ITERATIONS)
            {
                int pivotRow = -1;
                double smallestRhs = -EPS;

                for (int i = 1; i < Rows(work); i++)
                {
                    double rhs = work.Tableau[i, LastCol(work)];
                    if (rhs < smallestRhs)
                    {
                        smallestRhs = rhs;
                        pivotRow = i;
                    }
                }

                if (pivotRow == -1)
                {
                    Logger.LogSuccess(log, "No negative RHS values remain. Feasibility restored.");
                    if (printSolution)
                        PrintCurrentSolution(work, log, variablePrefix);
                    return true;
                }

                Logger.Log(log, $"\nDual Simplex Tableau {iteration + 1}");
                Logger.Log(log, "\nPivot Row Selection:");
                Logger.Log(log, $"{work.ColumnNames[work.Basis[pivotRow - 1]]} selected because RHS = {F(smallestRhs)}");
                Logger.Log(log, "\nTheta Calculations:");

                int pivotCol = -1;
                double bestTheta = double.MaxValue;

                for (int j = 0; j < LastCol(work); j++)
                {
                    double rowValue = work.Tableau[pivotRow, j];
                    if (rowValue < -EPS)
                    {
                        double theta = Math.Abs(work.Tableau[0, j] / rowValue);
                        Logger.Log(log, $"  {work.ColumnNames[j]}: |{F(work.Tableau[0, j])} / {F(rowValue)}| = {F(theta)}");

                        if (theta < bestTheta)
                        {
                            bestTheta = theta;
                            pivotCol = j;
                        }
                    }
                }

                if (pivotCol == -1)
                {
                    Logger.LogWarning(log, "No valid pivot column found. Model may be infeasible.");
                    return false;
                }

                Logger.Log(log, $"Pivot column: {work.ColumnNames[pivotCol]}");
                Logger.Log(log, $"Minimum valid theta = {F(bestTheta)}");
                Logger.Log(log, $"Pivot element: {F(work.Tableau[pivotRow, pivotCol])}");

                Pivot(work, pivotRow, pivotCol);
                PrintTableau(work.Tableau, work.Basis, work.ColumnNames, log);
                iteration++;
            }

            Logger.LogWarning(log, "Dual Simplex iteration limit reached.");
            return false;
        }

        private void Pivot(TableauState work, int pivotRow, int pivotCol)
        {
            double pivot = work.Tableau[pivotRow, pivotCol];

            for (int j = 0; j < Cols(work); j++)
                work.Tableau[pivotRow, j] /= pivot;

            for (int i = 0; i < Rows(work); i++)
            {
                if (i == pivotRow) continue;

                double factor = work.Tableau[i, pivotCol];
                for (int j = 0; j < Cols(work); j++)
                    work.Tableau[i, j] -= factor * work.Tableau[pivotRow, j];
            }

            work.Basis[pivotRow - 1] = pivotCol;
        }

        private int SelectFractionalVariable(LPModel model, double[] values, StringBuilder log)
        {
            int selected = -1;
            double bestDistance = double.MaxValue;

            Logger.Log(log, "Fractional integer variables:");

            for (int i = 0; i < model.NumVariables; i++)
            {
                bool mustBeInteger = model.SignRestrictions[i] == VariableType.Integer ||
                                     model.SignRestrictions[i] == VariableType.Binary;

                if (!mustBeInteger) continue;

                double fraction = Fraction(values[i]);
                double distance = Math.Abs(fraction - 0.5);

                if (fraction > EPS && 1 - fraction > EPS)
                {
                    Logger.Log(log, $"x{i + 1} = {F(values[i])} -> FRACTIONAL | fraction = {F(fraction)} | distance from 0.5 = {F(distance)}");

                    if (distance < bestDistance - EPS)
                    {
                        bestDistance = distance;
                        selected = i;
                    }
                }
                else
                {
                    Logger.Log(log, $"x{i + 1} = {F(values[i])} -> INTEGER");
                }
            }

            if (selected != -1)
                Logger.Log(log, $"Selected variable for next cut: x{selected + 1}");

            return selected;
        }

        private void RunDualitySection(LPModel primal, UnifiedSolutionResult primalResult, StringBuilder log)
        {
            Logger.Log(log, "\n" + new string('=', 70));
            Logger.Log(log, "                       DUALITY ANALYSIS");
            Logger.Log(log, new string('=', 70));

            Logger.Log(log, "\nPRIMAL PROGRAMMING MODEL");
            PrintModel(primal, log);

            Logger.Log(log, "\nDUAL PROGRAMMING MODEL");
            if (primal.Type == OptimizationType.Max)
                Logger.Log(log, "Min W = " + string.Join(" + ", primal.Constraints.Select((c, i) => $"{F(c.RHS)}y{i + 1}")));
            else
                Logger.Log(log, "Max W = " + string.Join(" + ", primal.Constraints.Select((c, i) => $"{F(c.RHS)}y{i + 1}")));

            for (int j = 0; j < primal.NumVariables; j++)
            {
                List<string> parts = new List<string>();
                for (int i = 0; i < primal.NumConstraints; i++)
                    parts.Add($"{F(primal.Constraints[i].Coefficients[j])}y{i + 1}");

                string relation = primal.Type == OptimizationType.Max ? ">=" : "<=";
                Logger.Log(log, string.Join(" + ", parts) + $" {relation} {F(primal.ObjCoefficients[j])}");
            }

            Logger.Log(log, "y variables are non-negative for <= primal constraints.");
            Logger.Log(log, "\nMatrix transformation: A becomes A^T");
            Logger.Log(log, "Primal RHS becomes the dual objective coefficients.");
            Logger.Log(log, "Primal objective coefficients become the dual RHS values.");

            Logger.Log(log, "\nDUAL SOLUTION");
            Logger.Log(log, "Solving the dual model by converting it to an equivalent max tableau:");
            Logger.Log(log, "Max (-W), with dual constraints multiplied by -1.");

            var dualWork = BuildDualTableau(primal);
            PrintTableau(dualWork.Tableau, dualWork.Basis, dualWork.ColumnNames, log);

            if (!RunDualSimplex(dualWork, log, "y", false))
            {
                Logger.LogWarning(log, "Dual model could not be solved by the current dual simplex routine.");
                return;
            }

            double[] dualValues = GetDecisionVariableValues(dualWork);
            double dualValue = -dualWork.Tableau[0, LastCol(dualWork)];

            for (int i = 0; i < dualValues.Length; i++)
                Logger.Log(log, $"y{i + 1} = {F(dualValues[i])}");

            Logger.Log(log, $"Dual objective value (W*) = {F(dualValue)}");

            double gap = Math.Abs(primalResult.OptimalValue - dualValue);
            Logger.Log(log, "\nDUALITY VERIFICATION");
            Logger.Log(log, $"Primal optimum = {F(primalResult.OptimalValue)}");
            Logger.Log(log, $"Dual optimum   = {F(dualValue)}");
            Logger.Log(log, $"Duality gap    = {F(gap)}");

            if (primal.Type == OptimizationType.Max && primalResult.OptimalValue <= dualValue + 0.001)
                Logger.LogSuccess(log, "Weak Duality condition satisfied: primal max value <= dual min value.");
            else if (primal.Type == OptimizationType.Min && primalResult.OptimalValue >= dualValue - 0.001)
                Logger.LogSuccess(log, "Weak Duality condition satisfied: primal min value >= dual max value.");

            if (gap <= 0.001)
                Logger.LogSuccess(log, "STRONG DUALITY VERIFIED");
            else
                Logger.LogWarning(log, "Weak Duality condition should be checked because a non-zero gap was found.");
        }

        private UnifiedSolutionResult BuildSimpleMessageResult(string message)
        {
            return new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.None,
                IsOptimal = false,
                IsUnbounded = false,
                IsInfeasible = false,
                SolutionTime = DateTime.Now,
                SolverMessage = message
            };
        }

        private TableauState BuildDualTableau(LPModel primal)
        {
            int dualVariables = primal.NumConstraints;
            int dualConstraints = primal.NumVariables;
            List<string> colNames = new List<string>();

            for (int i = 0; i < dualVariables; i++) colNames.Add($"y{i + 1}");
            for (int i = 0; i < dualConstraints; i++) colNames.Add($"d{i + 1}");
            colNames.Add("RHS");

            double[,] tableau = new double[dualConstraints + 1, colNames.Count];
            int[] basis = new int[dualConstraints];

            for (int j = 0; j < dualVariables; j++)
                tableau[0, j] = primal.Constraints[j].RHS;

            for (int row = 0; row < dualConstraints; row++)
            {
                for (int col = 0; col < dualVariables; col++)
                    tableau[row + 1, col] = -primal.Constraints[col].Coefficients[row];

                int slackCol = dualVariables + row;
                tableau[row + 1, slackCol] = 1;
                tableau[row + 1, colNames.Count - 1] = -primal.ObjCoefficients[row];
                basis[row] = slackCol;
            }

            return new TableauState
            {
                Tableau = tableau,
                Basis = basis,
                ColumnNames = colNames,
                NumOriginalVariables = dualVariables,
                NumOriginalConstraints = dualConstraints
            };
        }

        private UnifiedSolutionResult BuildRelaxationResult(TableauState work)
        {
            return new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.PrimalSimplex,
                IsOptimal = true,
                IsUnbounded = false,
                IsInfeasible = false,
                IsIntegerSolution = false,
                OptimalValue = work.Tableau[0, LastCol(work)],
                VariableValues = GetDecisionVariableValues(work),
                FinalTableau = (double[,])work.Tableau.Clone(),
                ColumnNames = new List<string>(work.ColumnNames),
                Basis = (int[])work.Basis.Clone(),
                ShadowPrices = GetShadowPrices(work),
                SolutionTime = DateTime.Now,
                SolverMessage = "LP relaxation optimal solution found."
            };
        }

        private UnifiedSolutionResult BuildOptimalResult(LPModel model, TableauState work, List<Cut> cuts, int iterations, StringBuilder log)
        {
            double[] values = GetDecisionVariableValues(work);
            int[] integerValues = values.Select(v => (int)Math.Round(v)).ToArray();
            double optimalValue = work.Tableau[0, LastCol(work)];

            var result = new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.CuttingPlane,
                IsOptimal = true,
                IsUnbounded = false,
                IsInfeasible = false,
                IsIntegerSolution = true,
                OptimalValue = optimalValue,
                VariableValues = values,
                IntegerVariableValues = integerValues,
                FinalTableau = (double[,])work.Tableau.Clone(),
                ColumnNames = new List<string>(work.ColumnNames),
                Basis = (int[])work.Basis.Clone(),
                GeneratedCuts = cuts,
                TotalIterations = iterations,
                LPRelaxationObjective = work.LPRelaxationObjective,
                ShadowPrices = Array.Empty<double>(),
                SolutionTime = DateTime.Now,
                SolverMessage = "Integer optimal solution found using Gomory Cutting Plane."
            };

            return result;
        }

        private UnifiedSolutionResult BuildFailedResult(string message, TableauState work)
        {
            return new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.CuttingPlane,
                IsOptimal = false,
                FinalTableau = work.Tableau,
                ColumnNames = work.ColumnNames,
                Basis = work.Basis,
                SolutionTime = DateTime.Now,
                SolverMessage = message
            };
        }

        private void PrintModel(LPModel model, StringBuilder log)
        {
            string objective = model.Type == OptimizationType.Max ? "Max Z = " : "Min Z = ";
            objective += string.Join(" + ", model.ObjCoefficients.Select((c, i) => $"{F(c)}x{i + 1}"));
            Logger.Log(log, objective);

            for (int i = 0; i < model.NumConstraints; i++)
            {
                string left = string.Join(" + ", model.Constraints[i].Coefficients.Select((c, j) => $"{F(c)}x{j + 1}"));
                string rel = model.Constraints[i].Rel == Relation.LessEqual ? "<=" :
                             model.Constraints[i].Rel == Relation.GreaterEqual ? ">=" : "=";
                Logger.Log(log, $"{left} {rel} {F(model.Constraints[i].RHS)}");
            }

            Logger.Log(log, "Signs: " + string.Join(" ", model.SignRestrictions.Select(s => s.ToString())));
        }

        private string FormatSourceRow(TableauState work, int sourceRow, int rhsCol)
        {
            string basicName = work.ColumnNames[work.Basis[sourceRow - 1]];
            List<string> terms = new List<string>();

            for (int j = 0; j < rhsCol; j++)
            {
                if (j == work.Basis[sourceRow - 1]) continue;

                double value = work.Tableau[sourceRow, j];
                if (Math.Abs(value) <= EPS) continue;

                string sign = value >= 0 ? "+ " : "- ";
                terms.Add($"{sign}{F(Math.Abs(value))}{work.ColumnNames[j]}");
            }

            string left = basicName;
            if (terms.Count > 0)
                left += " " + string.Join(" ", terms);

            return $"{left} = {F(work.Tableau[sourceRow, rhsCol])}";
        }

        private string FormatEquation(double[] coefficients, List<string> columnNames, string relation, double rhs, bool makeNegative, string extraVariable)
        {
            List<string> terms = new List<string>();

            for (int i = 0; i < coefficients.Length; i++)
            {
                double value = makeNegative ? -coefficients[i] : coefficients[i];
                if (Math.Abs(value) <= EPS) continue;

                terms.Add(FormatTerm(value, columnNames[i], terms.Count == 0));
            }

            if (!string.IsNullOrEmpty(extraVariable))
                terms.Add(terms.Count == 0 ? extraVariable : $"+ {extraVariable}");

            if (terms.Count == 0)
                terms.Add("0.000");

            string left = string.Join(" ", terms);

            return $"{left}{relation}{F(rhs)}";
        }

        private string FormatTerm(double value, string variableName, bool isFirstTerm)
        {
            if (isFirstTerm)
            {
                string firstSign = value < 0 ? "-" : "";
                return $"{firstSign}{F(Math.Abs(value))}{variableName}";
            }

            string sign = value >= 0 ? "+" : "-";
            return $"{sign} {F(Math.Abs(value))}{variableName}";
        }

        private void PrintCurrentSolution(TableauState work, StringBuilder log, string variablePrefix = "x")
        {
            double[] values = GetDecisionVariableValues(work);
            Logger.Log(log, "\nCURRENT SOLUTION");
            for (int i = 0; i < values.Length; i++)
                Logger.Log(log, $"{variablePrefix}{i + 1} = {F(values[i])}");
            Logger.Log(log, $"z = {F(work.Tableau[0, LastCol(work)])}");
        }

        private double[] GetDecisionVariableValues(TableauState work)
        {
            double[] values = new double[work.NumOriginalVariables];

            for (int i = 0; i < work.Basis.Length; i++)
            {
                if (work.Basis[i] < work.NumOriginalVariables)
                    values[work.Basis[i]] = work.Tableau[i + 1, LastCol(work)];
            }

            return values;
        }

        private double[] GetShadowPrices(TableauState work)
        {
            double[] values = new double[work.NumOriginalConstraints];

            for (int i = 0; i < values.Length; i++)
            {
                int slackCol = work.NumOriginalVariables + i;
                if (slackCol < LastCol(work))
                    values[i] = work.Tableau[0, slackCol];
            }

            return values;
        }

        private int FindBasicRow(int[] basis, int selectedVariable)
        {
            for (int i = 0; i < basis.Length; i++)
                if (basis[i] == selectedVariable)
                    return i + 1;
            return -1;
        }

        private double Fraction(double value)
        {
            double fraction = value - Math.Floor(value);
            if (fraction < EPS || 1 - fraction < EPS)
                return 0;
            return fraction;
        }

        private string F(double value)
        {
            return NumberFormatter.Format(value);
        }

        private void PrintTableau(double[,] tableau, int[] basis, List<string> colNames, StringBuilder log)
        {
            TableauPrinter.PrintTableau(tableau, basis, colNames, log);
        }

        private int Rows(TableauState work) => work.Tableau.GetLength(0);
        private int Cols(TableauState work) => work.Tableau.GetLength(1);
        private int LastCol(TableauState work) => work.Tableau.GetLength(1) - 1;

        private class TableauState
        {
            public double[,] Tableau { get; set; } = new double[0, 0];
            public int[] Basis { get; set; } = Array.Empty<int>();
            public List<string> ColumnNames { get; set; } = new List<string>();
            public int NumOriginalVariables { get; set; }
            public int NumOriginalConstraints { get; set; }
            public double LPRelaxationObjective { get; set; }
        }
    }
}
