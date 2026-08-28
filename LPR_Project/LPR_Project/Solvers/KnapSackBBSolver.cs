using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LinearProgrammingSolver
{
    public class KnapsackItem
    {
        public int OriginalIndex { get; set; }
        public double Value { get; set; }
        public double Weight { get; set; }
        public double Ratio => Weight > 0 ? Value / Weight : 0;
    }

    public class KnapsackNode : IComparable<KnapsackNode>
    {
        public int NodeId { get; set; }
        public int Level { get; set; }
        public double Profit { get; set; }
        public double Weight { get; set; }
        public double Bound { get; set; }
        public bool[] IncludedItems { get; set; } = Array.Empty<bool>();

        public int CompareTo(KnapsackNode? other)
        {
            if (other == null) return 1;
            return other.Bound.CompareTo(this.Bound);
        }
    }

    public class KnapsackBBSolver : ISolver
    {
        public bool CanHandleIntegerProblems => true;
        public bool CanHandleContinuousProblems => false;

        public string GetAlgorithmName()
        {
            return "Branch & Bound Knapsack Algorithm";
        }

        public UnifiedSolutionResult Solve(LPModel model, StringBuilder log)
        {
            var result = new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.BranchAndBoundKnapsack,
                VariableValues = new double[model.NumVariables],
                IntegerVariableValues = new int[model.NumVariables],
                SolutionTime = DateTime.Now
            };

            int n = model.NumVariables;

            if (model.Constraints == null || model.Constraints.Count == 0)
            {
                result.IsInfeasible = true;
                result.SolverMessage = "No capacity constraint found for knapsack model.";
                return result;
            }

            if (model.Constraints.Count > 1)
            {
                string warnMsg = "\n[!] Notice: Knapsack Branch & Bound only evaluates a single capacity constraint (Constraint 1).";
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(warnMsg);
                Console.ResetColor();
                log?.AppendLine(warnMsg);
                result.IterationLogs.Add(warnMsg);
            }

            double capacity = model.Constraints[0].RHS;

            var items = new List<KnapsackItem>();
            for (int i = 0; i < n; i++)
            {
                items.Add(new KnapsackItem
                {
                    OriginalIndex = i,
                    Value = model.ObjCoefficients[i],
                    Weight = model.Constraints[0].Coefficients[i]
                });
            }

            items = items.OrderByDescending(x => x.Ratio).ToList();

            string header = "\n================ STARTING 0/1 KNAPSACK BRANCH & BOUND ================";
            Console.WriteLine(header);
            log?.AppendLine(header);
            result.IterationLogs.Add(header);

            string itemSortHeader = $"\nCapacity (W) = {capacity:F2}\nItems sorted by Value/Weight ratio:";
            Console.WriteLine(itemSortHeader);
            log?.AppendLine(itemSortHeader);
            result.IterationLogs.Add(itemSortHeader);

            for (int i = 0; i < n; i++)
            {
                string info = $"  x{items[i].OriginalIndex + 1}: Value = {items[i].Value,6:F2} | Weight = {items[i].Weight,6:F2} | Ratio = {items[i].Ratio,6:F3}";
                Console.WriteLine(info);
                log?.AppendLine(info);
                result.IterationLogs.Add(info);
            }

            Console.WriteLine(new string('-', 65));

            var priorityQueue = new List<KnapsackNode>();
            int nodeIdCounter = 0;

            var root = new KnapsackNode
            {
                NodeId = nodeIdCounter++,
                Level = -1,
                Profit = 0,
                Weight = 0,
                IncludedItems = new bool[n]
            };
            root.Bound = CalculateBound(root, n, capacity, items);
            priorityQueue.Add(root);

            double maxProfit = 0.0;
            bool[] bestAssignment = new bool[n];
            int nodesExplored = 0;

            while (priorityQueue.Count > 0)
            {
               
                priorityQueue.Sort();
                var current = priorityQueue[0];
                priorityQueue.RemoveAt(0);
                nodesExplored++;

                
                if (current.Bound <= maxProfit)
                {
                    string fathomMsg = $"[Node {current.NodeId}] Fathomed by Bound: Upper Bound ({current.Bound:F2}) <= Best Profit ({maxProfit:F2})";
                    Console.WriteLine(fathomMsg);
                    log?.AppendLine(fathomMsg);
                    result.IterationLogs.Add(fathomMsg);
                    continue;
                }

                int nextLevel = current.Level + 1;
                if (nextLevel >= n)
                    continue;

                var currentItem = items[nextLevel];

                // --- BRANCH 1: INCLUDE ITEM (x_i = 1) ---
                var withItem = new KnapsackNode
                {
                    NodeId = nodeIdCounter++,
                    Level = nextLevel,
                    Weight = current.Weight + currentItem.Weight,
                    Profit = current.Profit + currentItem.Value,
                    IncludedItems = (bool[])current.IncludedItems.Clone()
                };
                withItem.IncludedItems[nextLevel] = true;

                if (withItem.Weight <= capacity)
                {
                    if (withItem.Profit > maxProfit)
                    {
                        maxProfit = withItem.Profit;
                        bestAssignment = (bool[])withItem.IncludedItems.Clone();

                        string candidateMsg = $"[Node {withItem.NodeId}] *** NEW BEST INTEGER SOLUTION: Profit = {maxProfit:F2} (Weight: {withItem.Weight:F2}/{capacity:F2}) ***";
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine(candidateMsg);
                        Console.ResetColor();
                        log?.AppendLine(candidateMsg);
                        result.IterationLogs.Add(candidateMsg);
                    }

                    withItem.Bound = CalculateBound(withItem, n, capacity, items);
                    if (withItem.Bound > maxProfit)
                    {
                        priorityQueue.Add(withItem);
                        string branchIn = $"  ├── [Branch x{currentItem.OriginalIndex + 1} = 1] -> Node {withItem.NodeId}: Profit = {withItem.Profit:F2}, Weight = {withItem.Weight:F2}, Upper Bound = {withItem.Bound:F2}";
                        Console.WriteLine(branchIn);
                        log?.AppendLine(branchIn);
                        result.IterationLogs.Add(branchIn);
                    }
                    else
                    {
                        string pruneIn = $"  ├── [Branch x{currentItem.OriginalIndex + 1} = 1] -> Node {withItem.NodeId}: Pruned by Bound ({withItem.Bound:F2} <= {maxProfit:F2})";
                        Console.WriteLine(pruneIn);
                        log?.AppendLine(pruneIn);
                        result.IterationLogs.Add(pruneIn);
                    }
                }
                else
                {
                    string infeasMsg = $"  ├── [Branch x{currentItem.OriginalIndex + 1} = 1] -> Infeasible (Weight {withItem.Weight:F2} > Capacity {capacity:F2})";
                    Console.WriteLine(infeasMsg);
                    log?.AppendLine(infeasMsg);
                    result.IterationLogs.Add(infeasMsg);
                }

                // --- BRANCH 2: EXCLUDE ITEM (x_i = 0) ---
                var withoutItem = new KnapsackNode
                {
                    NodeId = nodeIdCounter++,
                    Level = nextLevel,
                    Weight = current.Weight,
                    Profit = current.Profit,
                    IncludedItems = (bool[])current.IncludedItems.Clone()
                };
                withoutItem.IncludedItems[nextLevel] = false;
                withoutItem.Bound = CalculateBound(withoutItem, n, capacity, items);

                if (withoutItem.Bound > maxProfit)
                {
                    priorityQueue.Add(withoutItem);
                    string branchOut = $"  └── [Branch x{currentItem.OriginalIndex + 1} = 0] -> Node {withoutItem.NodeId}: Profit = {withoutItem.Profit:F2}, Weight = {withoutItem.Weight:F2}, Upper Bound = {withoutItem.Bound:F2}";
                    Console.WriteLine(branchOut);
                    log?.AppendLine(branchOut);
                    result.IterationLogs.Add(branchOut);
                }
                else
                {
                    string pruneOut = $"  └── [Branch x{currentItem.OriginalIndex + 1} = 0] -> Node {withoutItem.NodeId}: Pruned by Bound ({withoutItem.Bound:F2} <= {maxProfit:F2})";
                    Console.WriteLine(pruneOut);
                    log?.AppendLine(pruneOut);
                    result.IterationLogs.Add(pruneOut);
                }
            }

         
            for (int i = 0; i < n; i++)
            {
                int origIdx = items[i].OriginalIndex;
                int val = bestAssignment[i] ? 1 : 0;
                result.VariableValues[origIdx] = val;
                result.IntegerVariableValues[origIdx] = val;
            }

            result.OptimalValue = maxProfit;
            result.BestBound = maxProfit;
            result.IsOptimal = true;
            result.IsIntegerSolution = true;
            result.NodesExplored = nodesExplored;
            result.SolverMessage = "Optimal 0/1 Knapsack solution identified.";

            return result;
        }

        private double CalculateBound(KnapsackNode node, int n, double capacity, List<KnapsackItem> items)
        {
            if (node.Weight >= capacity)
                return 0;

            double profitBound = node.Profit;
            int j = node.Level + 1;
            double totalWeight = node.Weight;

           
            while (j < n && totalWeight + items[j].Weight <= capacity)
            {
                totalWeight += items[j].Weight;
                profitBound += items[j].Value;
                j++;
            }

           
            if (j < n)
            {
                profitBound += (capacity - totalWeight) * items[j].Ratio;
            }

            return profitBound;
        }
    }
}