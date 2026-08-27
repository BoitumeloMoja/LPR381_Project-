using System;
using System.Collections.Generic;

namespace LinearProgrammingSolver
{

    public class UnifiedSolutionResult
    {
        //Core Solution
        public AlgorithmType AlgorithmUsed { get; set; }
        public bool IsOptimal { get; set; }
        public bool IsUnbounded { get; set; }
        public bool IsInfeasible { get; set; }
        public bool IsIntegerSolution { get; set; }
        public double OptimalValue { get; set; }
        public double[] VariableValues { get; set; } = Array.Empty<double>();
        public DateTime SolutionTime { get; set; }
        public string SolverMessage { get; set; } = string.Empty;
        public List<string> IterationLogs { get; set; } = new List<string>();

        //Simplex
        public double[,] FinalTableau { get; set; } = new double[0, 0];
        public List<string> ColumnNames { get; set; } = new List<string>();
        public int[] Basis { get; set; } = Array.Empty<int>();
        public double[] ShadowPrices { get; set; } = Array.Empty<double>();
        public double[] ReducedCosts { get; set; } = Array.Empty<double>();

        //Branch And Bound
        public int[] IntegerVariableValues { get; set; } = Array.Empty<int>();
        public List<BranchNode> BranchNodes { get; set; } = new List<BranchNode>();
        public double BestBound { get; set; }
        public int NodesExplored { get; set; }

        //Cutting Plane
        public List<Cut> GeneratedCuts { get; set; } = new List<Cut>();
        public int TotalIterations { get; set; }
        public double LPRelaxationObjective { get; set; }

        //Knapsack
        public List<int> SelectedItems { get; set; } = new List<int>();
        public double TotalWeight { get; set; }

        //Duality
        public UnifiedSolutionResult? DualSolution { get; set; }
        public bool HasStrongDuality { get; set; }

        //Display
        public void PrintSolution()
        {
            Console.WriteLine($"\n{new string('=', 70)}");
            Console.WriteLine($"  SOLUTION SUMMARY - {AlgorithmUsed}");
            Console.WriteLine($"  Time: {SolutionTime:HH:mm:ss}");
            Console.WriteLine($"{new string('=', 70)}");

            if (IsOptimal)
            {
                Console.WriteLine($"✓ Status: OPTIMAL");
                Console.WriteLine($"  Objective Value (Z*) = {NumberFormatter.Format(OptimalValue)}");

                Console.WriteLine($"\n  Decision Variables:");
                for (int i = 0; i < VariableValues.Length; i++)
                {
                    string displayValue = IsIntegerSolution && IntegerVariableValues.Length > i
                        ? IntegerVariableValues[i].ToString()
                        : NumberFormatter.Format(VariableValues[i]);
                    Console.WriteLine($"    x{i + 1} = {displayValue}");
                }

                if (AlgorithmUsed == AlgorithmType.CuttingPlane)
                {
                    Console.WriteLine($"\n  LP Relaxation Objective: {NumberFormatter.Format(LPRelaxationObjective)}");
                    Console.WriteLine($"  Integer Objective: {NumberFormatter.Format(OptimalValue)}");
                }

                if (ShadowPrices.Length > 0)
                {
                    Console.WriteLine($"\n  Shadow Prices:");
                    for (int i = 0; i < ShadowPrices.Length; i++)
                    {
                        Console.WriteLine($"    y{i + 1} = {NumberFormatter.Format(ShadowPrices[i])}");
                    }
                }

                if (IsIntegerSolution)
                {
                    Console.WriteLine($"\n  ✓ Solution is INTEGER (optimal for IP)");
                }

                if (AlgorithmUsed == AlgorithmType.CuttingPlane)
                {
                    Console.WriteLine($"\n  Cutting Plane Information:");
                    Console.WriteLine($"    Total Gomory Cuts Generated: {GeneratedCuts.Count}");
                }
                else if (GeneratedCuts.Count > 0)
                {
                    Console.WriteLine($"\n  Cutting Plane Information:");
                    Console.WriteLine($"    Total Cuts Generated: {GeneratedCuts.Count}");
                }

                if (BranchNodes.Count > 0)
                {
                    Console.WriteLine($"\n  Branch & Bound Information:");
                    Console.WriteLine($"    Nodes Explored: {NodesExplored}");
                    Console.WriteLine($"    Best Bound: {NumberFormatter.Format(BestBound)}");
                }

                if (SelectedItems.Count > 0)
                {
                    Console.WriteLine($"\n  Knapsack Solution:");
                    Console.WriteLine($"    Selected Items: {string.Join(", ", SelectedItems)}");
                    Console.WriteLine($"    Total Weight: {NumberFormatter.Format(TotalWeight)}");
                }
            }
            else if (IsUnbounded)
            {
                Console.WriteLine($"⚠ Status: UNBOUNDED");
                Console.WriteLine($"  The objective can increase indefinitely.");
            }
            else if (IsInfeasible)
            {
                Console.WriteLine($"✗ Status: INFEASIBLE");
                Console.WriteLine($"  No feasible solution exists.");
            }

            if (!string.IsNullOrEmpty(SolverMessage))
            {
                Console.WriteLine($"\n  Message: {SolverMessage}");
            }
        }

        public void PrintDetailedTableau()
        {
            if (FinalTableau.GetLength(0) == 0) return;

            Console.WriteLine($"\n  Final Tableau:");
            int rows = FinalTableau.GetLength(0);
            int cols = FinalTableau.GetLength(1);

            Console.Write("      ");
            for (int j = 0; j < Math.Min(cols, ColumnNames.Count); j++)
            {
                Console.Write($"{ColumnNames[j],10}");
            }
            Console.WriteLine();

            for (int i = 0; i < rows; i++)
            {
                string label = i == 0 ? "Z" : (i - 1 < Basis.Length ? ColumnNames[Basis[i - 1]] : $"r{i}");
                Console.Write($"{label,6}");
                for (int j = 0; j < cols; j++)
                {
                    Console.Write($"{NumberFormatter.Format(FinalTableau[i, j]),10}");
                }
                Console.WriteLine();
            }
        }

        public void PrintBranchAndBoundTree()
        {
            if (BranchNodes.Count == 0) return;

            Console.WriteLine($"\n  Branch & Bound Tree:");
            Console.WriteLine($"  {"Node",6} {"Parent",6} {"Z Value",10} {"Integer?",8} {"Fathomed?",10} {"Branch Var",12}");
            Console.WriteLine($"  {new string('-', 60)}");

            foreach (var node in BranchNodes)
            {
                Console.WriteLine($"  {node.NodeId,6} {node.ParentId,6} {NumberFormatter.Format(node.ObjectiveValue),10} " +
                    $"{(node.IsIntegerSolution ? "Yes" : "No"),8} " +
                    $"{(node.IsFathomed ? "Yes" : "No"),10} " +
                    $"{node.BranchingVariable,12}");
            }
        }
    }

    public class BranchNode
    {
        public int NodeId { get; set; }
        public int ParentId { get; set; }
        public double ObjectiveValue { get; set; }
        public double[] VariableValues { get; set; } = Array.Empty<double>();
        public string BranchingVariable { get; set; } = string.Empty;
        public double BranchingValue { get; set; }
        public bool IsFathomed { get; set; }
        public string FathomReason { get; set; } = string.Empty;
        public bool IsIntegerSolution { get; set; }
        public List<Constraint> AddedConstraints { get; set; } = new List<Constraint>();

        public BranchNode Clone()
        {
            return new BranchNode
            {
                NodeId = this.NodeId,
                ParentId = this.ParentId,
                ObjectiveValue = this.ObjectiveValue,
                VariableValues = (double[])this.VariableValues.Clone(),
                BranchingVariable = this.BranchingVariable,
                BranchingValue = this.BranchingValue,
                IsFathomed = this.IsFathomed,
                FathomReason = this.FathomReason,
                IsIntegerSolution = this.IsIntegerSolution,
                AddedConstraints = this.AddedConstraints.Select(c => c.Clone()).ToList()
            };
        }
    }

    public class Cut
    {
        public int Iteration { get; set; }
        public double[] Coefficients { get; set; } = Array.Empty<double>();
        public double RHS { get; set; }
        public string CutType { get; set; } = string.Empty;
        public bool IsValid { get; set; }

        public override string ToString()
        {
            string coeffStr = string.Join(" + ", Coefficients.Select((c, i) => $"{NumberFormatter.Format(c)}x{i + 1}"));
            return $"{coeffStr} <= {NumberFormatter.Format(RHS)}";
        }
    }
}
