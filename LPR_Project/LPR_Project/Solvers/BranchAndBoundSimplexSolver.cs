using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LinearProgrammingSolver
{
    public class BranchAndBoundSimplexSolver : ISolver
    {
        private LPModel Model;
        private const double TOL = 1e-5;

        // ISolver Properties
        public bool CanHandleIntegerProblems => true;
        public bool CanHandleContinuousProblems => true;

        // Tracking lists
        public List<BranchNode> CandidateNodes { get; private set; } = new List<BranchNode>();
        public List<string> TableauLogs { get; private set; } = new List<string>();
        public List<BranchNode> AllNodes { get; private set; } = new List<BranchNode>();
        public UnifiedSolutionResult Result { get; private set; } = new UnifiedSolutionResult
        {
            AlgorithmUsed = AlgorithmType.BranchAndBoundSimplex
        };

        public BranchAndBoundSimplexSolver()
        {
        }

        public BranchAndBoundSimplexSolver(LPModel model)
        {
            Model = model;
        }

        public string GetAlgorithmName()
        {
            return "Branch & Bound Simplex Algorithm";
        }

        public UnifiedSolutionResult Solve(LPModel model, StringBuilder log)
        {
            Model = model;
            var result = Solve();

            if (log != null && result.IterationLogs != null)
            {
                foreach (var line in result.IterationLogs)
                {
                    log.AppendLine(line);
                }
            }

            return result;
        }

        public UnifiedSolutionResult Solve()
        {
            if (Model == null)
            {
                throw new InvalidOperationException("Model has not been initialized. Please pass an LPModel.");
            }

            int nodeIdCounter = 0;
            bool isMax = Model.Type == OptimizationType.Max;
            Result.OptimalValue = isMax ? double.NegativeInfinity : double.PositiveInfinity;
            Result.IsOptimal = false;
            Result.IterationLogs.Clear();
            TableauLogs.Clear();
            AllNodes.Clear();
            CandidateNodes.Clear();

            var stack = new Stack<BranchNode>();

            var rootNode = new BranchNode
            {
                NodeId = nodeIdCounter++,
                ParentId = -1,
                BranchingVariable = "Root Node (Continuous LP Relaxation)",
                BranchingValue = 0,
                AddedConstraints = new List<Constraint>(),
                VariableValues = new double[Model.NumVariables],
                ObjectiveValue = isMax ? double.NegativeInfinity : double.PositiveInfinity,
                IsFathomed = false
            };

            stack.Push(rootNode);

            string startMsg = "================ STARTING BRANCH & BOUND SIMPLEX ================";
            Console.WriteLine("\n" + startMsg);
            Result.IterationLogs.Add(startMsg);

            while (stack.Count > 0)
            {
                var currentNode = stack.Pop();
                AllNodes.Add(currentNode);
                Result.NodesExplored++;

                Console.WriteLine($"\n=======================================================");
                Console.WriteLine($"  EXPLORING NODE {currentNode.NodeId} ({currentNode.BranchingVariable})");
                Console.WriteLine($"=======================================================");

                // 1. Solve sub-problem LP Relaxation using Simplex and log tableaus
                var lpResult = SolveLPRelaxation(currentNode);

                // 2. Unboundedness Detection
                if (lpResult.IsUnbounded)
                {
                    Result.IsUnbounded = true;
                    Result.SolverMessage = $"Model is Unbounded (detected at Node {currentNode.NodeId}).";
                    Console.WriteLine($"[Node {currentNode.NodeId}] {Result.SolverMessage}");
                    Result.IterationLogs.Add($"[Node {currentNode.NodeId}] {Result.SolverMessage}");
                    return Result;
                }

                // 3. Fathom Rule 1: Infeasibility
                if (lpResult.IsInfeasible)
                {
                    currentNode.IsFathomed = true;
                    currentNode.FathomReason = "Fathomed by Infeasibility";
                    string msg = $"[Node {currentNode.NodeId}] ❌ Fathomed: Sub-problem is infeasible.";
                    Console.WriteLine(msg);
                    Result.IterationLogs.Add(msg);
                    continue;
                }

                currentNode.ObjectiveValue = lpResult.ObjectiveValue;
                currentNode.VariableValues = (double[])lpResult.VariableValues.Clone();

                Console.WriteLine($"[Node {currentNode.NodeId}] Relaxed LP Solution: Z = {currentNode.ObjectiveValue:F3}, Variables: [{string.Join(", ", currentNode.VariableValues.Select((v, i) => $"x{i + 1}={v:F3}"))}]");

                // 4. Fathom Rule 2: Bound worse than or equal to current best integer candidate
                if (Result.IsOptimal)
                {
                    bool worseBound = isMax
                        ? (currentNode.ObjectiveValue <= Result.OptimalValue + TOL)
                        : (currentNode.ObjectiveValue >= Result.OptimalValue - TOL);

                    if (worseBound)
                    {
                        currentNode.IsFathomed = true;
                        currentNode.FathomReason = $"Fathomed by Bound (Z = {currentNode.ObjectiveValue:F3} worse than Best Z = {Result.OptimalValue:F3})";
                        string msg = $"[Node {currentNode.NodeId}] ✂️ {currentNode.FathomReason}";
                        Console.WriteLine(msg);
                        Result.IterationLogs.Add(msg);
                        continue;
                    }
                }

                // 5. Integrality Check (restricted to Integer/Binary variables only)
                int fracIdx = GetFractionalVariableIndex(currentNode.VariableValues);

                if (fracIdx == -1)
                {
                    // 6. Fathom Rule 3: Integrality reached -> Update candidate
                    currentNode.IsIntegerSolution = true;
                    currentNode.IsFathomed = true;
                    currentNode.FathomReason = "Fathomed by Integrality";

                    bool isBetter = !Result.IsOptimal || (isMax ? currentNode.ObjectiveValue > Result.OptimalValue
                                                                : currentNode.ObjectiveValue < Result.OptimalValue);

                    if (isBetter)
                    {
                        Result.OptimalValue = currentNode.ObjectiveValue;
                        Result.VariableValues = (double[])currentNode.VariableValues.Clone();
                        Result.IntegerVariableValues = currentNode.VariableValues.Select(v => (int)Math.Round(v)).ToArray();
                        Result.IsOptimal = true;
                        Result.IsIntegerSolution = true;
                        Result.SolutionTime = DateTime.Now;
                        CandidateNodes.Add(currentNode.Clone());

                        string candidateMsg = $"[Node {currentNode.NodeId}] 🎯 *** NEW BEST INTEGER CANDIDATE FOUND ***: Z = {Result.OptimalValue:F3}";
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine(candidateMsg);
                        Console.ResetColor();
                        Result.IterationLogs.Add(candidateMsg);
                    }
                    else
                    {
                        string intMsg = $"[Node {currentNode.NodeId}] Integer solution found (Z = {currentNode.ObjectiveValue:F3}), but not better than current best (Z = {Result.OptimalValue:F3}). Fathomed.";
                        Console.WriteLine(intMsg);
                        Result.IterationLogs.Add(intMsg);
                    }
                }
                else
                {
                    // 7. Branch on fractional variable
                    double fracVal = currentNode.VariableValues[fracIdx];
                    double floorVal = Math.Floor(fracVal);
                    double ceilVal = Math.Ceiling(fracVal);

                    string branchMsg = $"[Node {currentNode.NodeId}] 🌿 Branching on x{fracIdx + 1} = {fracVal:F3} -> (Branch 1: <= {floorVal}, Branch 2: >= {ceilVal})";
                    Console.WriteLine(branchMsg);
                    Result.IterationLogs.Add(branchMsg);

                    // Right branch: x_i >= ceil(fracVal)
                    var rightNode = currentNode.Clone();
                    rightNode.NodeId = nodeIdCounter++;
                    rightNode.ParentId = currentNode.NodeId;
                    rightNode.BranchingVariable = $"x{fracIdx + 1} >= {ceilVal}";
                    rightNode.BranchingValue = ceilVal;

                    var rightCoeffs = new double[Model.NumVariables];
                    rightCoeffs[fracIdx] = 1.0;
                    rightNode.AddedConstraints.Add(new Constraint
                    {
                        Coefficients = rightCoeffs,
                        Rel = Relation.GreaterEqual,
                        RHS = ceilVal,
                        VariableIndex = fracIdx
                    });

                    // Left branch: x_i <= floor(fracVal)
                    var leftNode = currentNode.Clone();
                    leftNode.NodeId = nodeIdCounter++;
                    leftNode.ParentId = currentNode.NodeId;
                    leftNode.BranchingVariable = $"x{fracIdx + 1} <= {floorVal}";
                    leftNode.BranchingValue = floorVal;

                    var leftCoeffs = new double[Model.NumVariables];
                    leftCoeffs[fracIdx] = 1.0;
                    leftNode.AddedConstraints.Add(new Constraint
                    {
                        Coefficients = leftCoeffs,
                        Rel = Relation.LessEqual,
                        RHS = floorVal,
                        VariableIndex = fracIdx
                    });

                    stack.Push(rightNode);
                    stack.Push(leftNode);
                }
            }

            if (!Result.IsOptimal)
            {
                Result.IsInfeasible = true;
                Result.SolverMessage = "No feasible integer solution exists.";
            }
            else
            {
                Result.SolverMessage = "Optimal integer solution identified.";
            }

            Result.BranchNodes = AllNodes;
            Result.BestBound = Result.OptimalValue;
            Result.IterationLogs.AddRange(TableauLogs);
            return Result;
        }

        // Solves the sub-problem LP relaxation using standard Gauss-Jordan Simplex pivots
        private (bool IsInfeasible, bool IsUnbounded, double ObjectiveValue, double[] VariableValues) SolveLPRelaxation(BranchNode node)
        {
            bool isMax = Model.Type == OptimizationType.Max;
            int n = Model.NumVariables;

            var allConstraints = new List<Constraint>(Model.Constraints);
            allConstraints.AddRange(node.AddedConstraints);

            int m = allConstraints.Count;
            int totalCols = n + m + 1; // [Decision Vars] + [Slack/Surplus Vars] + [RHS]
            double[,] T = new double[m + 1, totalCols];
            int[] basis = new int[m];

            var colNames = new List<string>();
            for (int j = 0; j < n; j++) colNames.Add($"x{j + 1}");
            for (int i = 0; i < m; i++) colNames.Add($"s{i + 1}");
            colNames.Add("RHS");

            // Row 0 (Z Row)
            for (int j = 0; j < n; j++)
            {
                T[0, j] = isMax ? -Model.ObjCoefficients[j] : Model.ObjCoefficients[j];
            }

            // Populate constraint rows
            for (int i = 0; i < m; i++)
            {
                var c = allConstraints[i];
                double signMultiplier = c.Rel == Relation.GreaterEqual ? -1.0 : 1.0;

                for (int j = 0; j < n; j++)
                {
                    T[i + 1, j] = c.Coefficients[j] * signMultiplier;
                }

                T[i + 1, n + i] = 1.0;
                T[i + 1, totalCols - 1] = c.RHS * signMultiplier;
                basis[i] = n + i;
            }

            string initHeader = $"\n--- [Node {node.NodeId}] Initial Simplex Tableau ({node.BranchingVariable}) ---";
            string initTableau = FormatTableau(T, basis, colNames);

            Console.WriteLine(initHeader);
            Console.WriteLine(initTableau);
            TableauLogs.Add(initHeader);
            TableauLogs.Add(initTableau);

            // Dual Simplex feasibility restoration if any RHS < 0
            int dualIter = 0;
            while (true)
            {
                int leaveRow = -1;
                double minRhs = -TOL;
                for (int i = 0; i < m; i++)
                {
                    if (T[i + 1, totalCols - 1] < minRhs)
                    {
                        minRhs = T[i + 1, totalCols - 1];
                        leaveRow = i;
                    }
                }

                if (leaveRow == -1) break; // Feasible RHS achieved

                int enterCol = -1;
                double minRatio = double.PositiveInfinity;
                for (int j = 0; j < totalCols - 1; j++)
                {
                    if (T[leaveRow + 1, j] < -TOL)
                    {
                        double ratio = Math.Abs(T[0, j] / T[leaveRow + 1, j]);
                        if (ratio < minRatio)
                        {
                            minRatio = ratio;
                            enterCol = j;
                        }
                    }
                }

                if (enterCol == -1) return (true, false, 0, Array.Empty<double>()); // Infeasible

                dualIter++;
                Pivot(T, leaveRow + 1, enterCol);
                basis[leaveRow] = enterCol;

                string dualHeader = $"--- [Node {node.NodeId}] Dual Simplex Pivot {dualIter} (Leaving: {colNames[basis[leaveRow]]}, Entering: {colNames[enterCol]}) ---";
                string dualTableau = FormatTableau(T, basis, colNames);

                Console.WriteLine(dualHeader);
                Console.WriteLine(dualTableau);
                TableauLogs.Add(dualHeader);
                TableauLogs.Add(dualTableau);
            }

            // Primal Simplex Optimality Iterations
            int iterationCount = 0;
            while (iterationCount++ < 200)
            {
                int enterCol = -1;
                double minCoeff = -TOL;
                for (int j = 0; j < totalCols - 1; j++)
                {
                    if (T[0, j] < minCoeff)
                    {
                        minCoeff = T[0, j];
                        enterCol = j;
                    }
                }

                if (enterCol == -1)
                {
                    // Optimal solution reached for this sub-problem
                    double optimalZ = isMax ? T[0, totalCols - 1] : -T[0, totalCols - 1];
                    double[] solutionVector = new double[n];
                    for (int i = 0; i < m; i++)
                    {
                        if (basis[i] < n)
                        {
                            solutionVector[basis[i]] = T[i + 1, totalCols - 1];
                        }
                    }

                    return (false, false, optimalZ, solutionVector);
                }

                int leaveRow = -1;
                double minRatio = double.PositiveInfinity;
                for (int i = 0; i < m; i++)
                {
                    double elem = T[i + 1, enterCol];
                    if (elem > TOL)
                    {
                        double ratio = T[i + 1, totalCols - 1] / elem;
                        if (ratio >= 0 && ratio < minRatio)
                        {
                            minRatio = ratio;
                            leaveRow = i;
                        }
                    }
                }

                if (leaveRow == -1) return (false, true, 0, Array.Empty<double>()); // Unbounded

                string iterHeader = $"--- [Node {node.NodeId}] Primal Simplex Iteration {iterationCount} (Entering: {colNames[enterCol]}, Leaving: {colNames[basis[leaveRow]]}) ---";
                Pivot(T, leaveRow + 1, enterCol);
                basis[leaveRow] = enterCol;
                string iterTableau = FormatTableau(T, basis, colNames);

                Console.WriteLine(iterHeader);
                Console.WriteLine(iterTableau);
                TableauLogs.Add(iterHeader);
                TableauLogs.Add(iterTableau);
            }

            return (true, false, 0, Array.Empty<double>());
        }

        private void Pivot(double[,] T, int pRow, int pCol)
        {
            int rows = T.GetLength(0);
            int cols = T.GetLength(1);
            double pivotVal = T[pRow, pCol];

            for (int j = 0; j < cols; j++) T[pRow, j] /= pivotVal;

            for (int i = 0; i < rows; i++)
            {
                if (i != pRow)
                {
                    double factor = T[i, pCol];
                    for (int j = 0; j < cols; j++)
                    {
                        T[i, j] -= factor * T[pRow, j];
                    }
                }
            }
        }

        private string FormatTableau(double[,] T, int[] basis, List<string> colNames)
        {
            var sb = new StringBuilder();
            int rows = T.GetLength(0);
            int cols = T.GetLength(1);

            sb.AppendFormat("{0,-8} | ", "Basic");
            for (int j = 0; j < cols - 1; j++) sb.AppendFormat("{0,10} ", colNames[j]);
            sb.AppendFormat("| {0,10}\n", colNames[cols - 1]);
            sb.AppendLine(new string('-', 12 + cols * 11));

            for (int i = 0; i < rows; i++)
            {
                string rowLabel = i == 0 ? "Z" : colNames[basis[i - 1]];
                sb.AppendFormat("{0,-8} | ", rowLabel);
                for (int j = 0; j < cols - 1; j++)
                {
                    sb.AppendFormat("{0,10:F3} ", T[i, j]);
                }
                sb.AppendFormat("| {0,10:F3}\n", T[i, cols - 1]);
            }
            return sb.ToString();
        }

        private int GetFractionalVariableIndex(double[] variableValues)
        {
            for (int i = 0; i < variableValues.Length; i++)
            {
                // Only enforce integrality on Integer or Binary variables
                if (Model.SignRestrictions[i] == VariableType.Integer || Model.SignRestrictions[i] == VariableType.Binary)
                {
                    if (Math.Abs(variableValues[i] - Math.Round(variableValues[i])) > TOL)
                    {
                        return i;
                    }
                }
            }
            return -1;
        }
    }

    // Bonus: Non-Linear Optimizer
    public class NonLinearSolver
    {
        public static double ObjectiveFunction(double x) => Math.Pow(x, 2);
        public static double Derivative1(double x) => 2 * x;
        public static double Derivative2(double x) => 2.0;

        public static void SolveNewtonRaphson(double initialGuess = 8.0, double tolerance = 1e-6, int maxIterations = 50)
        {
            Console.WriteLine("\n=======================================================");
            Console.WriteLine("    NON-LINEAR OPTIMIZATION: NEWTON-RAPHSON SOLVER     ");
            Console.WriteLine("    Minimizing: f(x) = x^2                             ");
            Console.WriteLine("=======================================================");

            double x = initialGuess;
            for (int iter = 1; iter <= maxIterations; iter++)
            {
                double f = ObjectiveFunction(x);
                double fPrime = Derivative1(x);
                double fDoublePrime = Derivative2(x);

                Console.WriteLine($"Iteration {iter,2}: x = {x,10:F5} | f(x) = {f,10:F5} | f'(x) = {fPrime,10:F5}");

                if (Math.Abs(fPrime) < tolerance)
                {
                    Console.WriteLine($"\n✓ Convergence reached at Iteration {iter}!");
                    Console.WriteLine($"  Optimal x* = {x:F3}");
                    Console.WriteLine($"  Minimum f(x*) = {f:F3}");
                    return;
                }

                x -= fPrime / fDoublePrime;
            }
        }
    }
}