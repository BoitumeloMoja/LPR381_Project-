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
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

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

                try
                {
                    var model = LPParser.ParseFile(inputPath);
                    var logBuffer = new StringBuilder();

                    Console.WriteLine("\n[✓] Model successfully loaded!");
                    model.PrintModelSummary();

                    var result = RunSolverMenu(model, logBuffer);

                    if (result != null)
                    {
                        result.PrintSolution();

                        if (result.IsOptimal)
                        {
                            Console.WriteLine("\n" + new string('=', 60));
                            Console.WriteLine("         SENSITIVITY ANALYSIS");
                            Console.WriteLine(new string('=', 60));
                            Console.WriteLine("Would you like to perform sensitivity analysis?");
                            Console.Write("(y/n): ");

                            if (Console.ReadLine()?.ToLower() == "y")
                            {
                                var sensitivity = new SensitivityAnalyzer(model, result, logBuffer);
                                sensitivity.RunMenu();
                            }
                            else
                            {
                                Console.WriteLine("Skipping sensitivity analysis.");
                            }
                        }
                        else
                        {
                            Console.WriteLine("\n⚠ Sensitivity analysis is only available for optimal solutions.");
                        }

                        ExportLogs(logBuffer);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n[X] Error: {ex.Message}");
                    Console.WriteLine("Press any key to continue...");
                    Console.ReadKey();
                }
            }
        }

        static UnifiedSolutionResult? RunSolverMenu(LPModel model, StringBuilder log)
        {
            while (true)
            {
                Console.WriteLine("\n-------------------------------------------------------------");
                Console.WriteLine("                      ALGORITHM SELECTION                    ");
                Console.WriteLine("-------------------------------------------------------------");
                Console.WriteLine("1. Primal Simplex Algorithm");
                Console.WriteLine("2. Revised Primal Simplex Algorithm");
                Console.WriteLine("3. Branch & Bound Simplex Algorithm");
                Console.WriteLine("4. Cutting Plane Algorithm (Gomory Cuts)");
                Console.WriteLine("5. Branch & Bound Knapsack Algorithm");
                Console.WriteLine("6. Duality Analysis");
                Console.WriteLine("7. Return / Load Another Model");
                Console.Write("Select an option (1-7): ");

                string? choice = Console.ReadLine()?.Trim();
                if (choice == "7") break;

                ISolver solver = choice switch
                {
                    "1" => new SimplexSolver(),
                    "2" => new RevisedSimplexSolver(),
                    "3" => new BranchAndBoundSimplexSolver(), 
                    "4" => new CuttingPlaneSolver(),
                    "5" => new KnapsackBBSolver(),
                    "6" => new DualitySolver(),
                    _ => throw new Exception("Invalid selection")
                };

                Console.WriteLine($"\n[→] Running {solver.GetAlgorithmName()}...");
                var result = solver.Solve(model, log);
                result.AlgorithmUsed = choice switch
                {
                    "1" => AlgorithmType.PrimalSimplex,
                    "2" => AlgorithmType.RevisedSimplex,
                    "3" => AlgorithmType.BranchAndBoundSimplex,
                    "4" => AlgorithmType.CuttingPlane,
                    "5" => AlgorithmType.BranchAndBoundKnapsack,
                    "6" => AlgorithmType.None,
                    _ => AlgorithmType.None
                };

                return result;
            }

            return null;
        }

        static void ExportLogs(StringBuilder logBuffer)
        {
            Console.Write("\nExport logs to file? (y/n): ");
            if (Console.ReadLine()?.ToLower() == "y")
            {
                Console.Write("Enter output file path: ");
                string? outPath = Console.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(outPath))
                {
                    File.WriteAllText(outPath, logBuffer.ToString());
                    Console.WriteLine($"✓ Exported to {outPath}");
                }
            }
        }
    }
}
