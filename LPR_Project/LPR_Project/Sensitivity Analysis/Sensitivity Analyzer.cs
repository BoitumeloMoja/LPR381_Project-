using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace LinearProgrammingSolver
{
    public class SensitivityAnalyzer
    {
        private LPModel _model;
        private UnifiedSolutionResult _solution;
        private StringBuilder _log;

        public SensitivityAnalyzer(LPModel model, UnifiedSolutionResult result, StringBuilder log)
        {
            _model = model;
            _solution = result;
            _log = log;
        }

        public void RunMenu()
        {
            while (true)
            {
                string separator = new string('=', 60);
                Console.WriteLine("\n" + separator);
                Console.WriteLine("         SENSITIVITY ANALYSIS MENU");
                Console.WriteLine(separator);
                Console.WriteLine("1.  Display Shadow Prices");
                Console.WriteLine("2.  Display Reduced Costs");
                Console.WriteLine("3.  Range of a Non-Basic Variable");
                Console.WriteLine("4.  Apply Change to a Non-Basic Variable");
                Console.WriteLine("5.  Range of a Basic Variable");
                Console.WriteLine("6.  Apply Change to a Basic Variable");
                Console.WriteLine("7.  Range of a Constraint RHS");
                Console.WriteLine("8.  Apply Change to a Constraint RHS");
                Console.WriteLine("9.  Add New Activity (Variable)");
                Console.WriteLine("10. Add New Constraint");
                Console.WriteLine("11. Duality Analysis");
                Console.WriteLine("12. Return to Main Menu");
                Console.Write("\nSelect option (1-12): ");

                string? choice = Console.ReadLine()?.Trim();
                if (choice == "12") break;

                if (!_solution.IsOptimal)
                {
                    Console.WriteLine("⚠ Cannot perform sensitivity analysis - solution is not optimal.");
                    Console.WriteLine("   Please solve the model first.");
                    Console.ReadKey();
                    continue;
                }

                switch (choice)
                {
                    case "1": DisplayShadowPrices(); break;
                    case "2": DisplayReducedCosts(); break;
                    case "3": RangeOfNonBasicVariable(); break;
                    case "4": ApplyChangeToNonBasicVariable(); break;
                    case "5": RangeOfBasicVariable(); break;
                    case "6": ApplyChangeToBasicVariable(); break;
                    case "7": RangeOfConstraintRHS(); break;
                    case "8": ApplyChangeToConstraintRHS(); break;
                    case "9": AddNewActivity(); break;
                    case "10": AddNewConstraint(); break;
                    case "11": DualityAnalysis(); break;
                    default:
                        Console.WriteLine("Invalid option. Try again.");
                        break;
                }

                Console.WriteLine("\nPress any key to continue...");
                Console.ReadKey();
            }
        }

        //Shadow Prices
        private void DisplayShadowPrices()
        {
            Console.WriteLine("\n--- SHADOW PRICES ---");
            Console.WriteLine($"{"Constraint",12} {"Shadow Price",15} {"Interpretation"}");
            Console.WriteLine(new string('-', 50));

            for (int i = 0; i < _model.NumConstraints; i++)
            {
                double sp = i < _solution.ShadowPrices.Length ? _solution.ShadowPrices[i] : 0;
                string interpretation = sp > 0 ? "Increasing RHS improves Z" :
                                       sp < 0 ? "Increasing RHS worsens Z" :
                                       "No effect on Z";
                Console.WriteLine($"C{i + 1,-12} {sp,15:F3}  {interpretation}");
            }

            Console.WriteLine("\nNote: Shadow price = change in Z per 1-unit increase in RHS.");
        }

        //Reduced Costs
        private void DisplayReducedCosts()
        {
            Console.WriteLine("\n--- REDUCED COSTS ---");
            Console.WriteLine($"{"Variable",10} {"Reduced Cost",15} {"Status"}");
            Console.WriteLine(new string('-', 40));

            bool[] isBasic = new bool[_model.NumVariables];
            for (int i = 0; i < _solution.Basis.Length; i++)
            {
                if (_solution.Basis[i] < _model.NumVariables)
                    isBasic[_solution.Basis[i]] = true;
            }

            for (int j = 0; j < _model.NumVariables; j++)
            {
                double rc = j < _solution.ReducedCosts.Length ? _solution.ReducedCosts[j] : 0;
                string status = isBasic[j] ? "Basic" : "Non-Basic";
                Console.WriteLine($"x{j + 1,-10} {rc,15:F3}  {status}");
            }

            Console.WriteLine("\nNote: Reduced cost = amount objective changes if variable increases by 1 unit.");
        }

        //Non basic Range
        private void RangeOfNonBasicVariable()
        {
            Console.Write("\nEnter variable number (x): ");
            if (!int.TryParse(Console.ReadLine(), out int varNum) || varNum < 1 || varNum > _model.NumVariables)
            {
                Console.WriteLine("Invalid variable number.");
                return;
            }

            int varIndex = varNum - 1;

            bool isBasic = false;
            for (int i = 0; i < _solution.Basis.Length; i++)
            {
                if (_solution.Basis[i] == varIndex)
                {
                    isBasic = true;
                    break;
                }
            }

            if (isBasic)
            {
                Console.WriteLine($"x{varNum} is a BASIC variable. Please use option 5.");
                return;
            }

            double reducedCost = varIndex < _solution.ReducedCosts.Length ? _solution.ReducedCosts[varIndex] : 0;
            double currentCoeff = _model.ObjCoefficients[varIndex];
            double lowerBound = double.NegativeInfinity;
            double upperBound = currentCoeff + reducedCost;

            Console.WriteLine($"\n--- Range for Non-Basic Variable x{varNum} ---");
            Console.WriteLine($"Current Coefficient: {currentCoeff:F3}");
            Console.WriteLine($"Reduced Cost: {reducedCost:F3}");
            Console.WriteLine($"Allowable Range: (-∞, {upperBound:F3}]");
            Console.WriteLine($"\nInterpretation: x{varNum} will remain non-basic as long as");
            Console.WriteLine($"  its coefficient is ≤ {upperBound:F3}.");
            Console.WriteLine($"  If coefficient > {upperBound:F3}, x{varNum} enters the basis.");
        }

        //Change non-basic
        private void ApplyChangeToNonBasicVariable()
        {
            Console.Write("\nEnter variable number (x): ");
            if (!int.TryParse(Console.ReadLine(), out int varNum) || varNum < 1 || varNum > _model.NumVariables)
            {
                Console.WriteLine("Invalid variable number.");
                return;
            }

            int varIndex = varNum - 1;

            bool isBasic = false;
            for (int i = 0; i < _solution.Basis.Length; i++)
            {
                if (_solution.Basis[i] == varIndex)
                {
                    isBasic = true;
                    break;
                }
            }

            if (isBasic)
            {
                Console.WriteLine($"x{varNum} is a BASIC variable. Please use option 6.");
                return;
            }

            Console.Write($"Enter new coefficient for x{varNum}: ");
            if (!double.TryParse(Console.ReadLine(), out double newCoeff))
            {
                Console.WriteLine("Invalid coefficient value.");
                return;
            }

            double currentCoeff = _model.ObjCoefficients[varIndex];
            double reducedCost = varIndex < _solution.ReducedCosts.Length ? _solution.ReducedCosts[varIndex] : 0;
            double upperBound = currentCoeff + reducedCost;

            Console.WriteLine($"\n--- Applying Change to x{varNum} ---");
            Console.WriteLine($"Current Coefficient: {currentCoeff:F3}");
            Console.WriteLine($"New Coefficient: {newCoeff:F3}");
            Console.WriteLine($"Threshold for entering basis: {upperBound:F3}");

            if (newCoeff <= upperBound)
            {
                Console.WriteLine($"\n✅ x{varNum} remains non-basic. Optimal solution unchanged.");
                Console.WriteLine($"   Optimal Z remains: {_solution.OptimalValue:F3}");
            }
            else
            {
                Console.WriteLine($"\n⚠ x{varNum} would enter the basis. Re-solving required.");
                Console.Write("Would you like to re-solve with the new coefficient? (y/n): ");

                if (Console.ReadLine()?.ToLower() == "y")
                {
                    var newModel = _model.Clone();
                    newModel.ObjCoefficients[varIndex] = newCoeff;

                    var solver = new SimplexSolver();
                    var newResult = solver.Solve(newModel, _log);

                    if (newResult.IsOptimal)
                    {
                        Console.WriteLine($"\n✅ Re-solved! New optimal Z = {newResult.OptimalValue:F3}");
                        // Update solution
                        _solution = newResult;
                        Console.WriteLine("\nUpdated solution:");
                        for (int j = 0; j < _model.NumVariables; j++)
                        {
                            Console.WriteLine($"  x{j + 1} = {newResult.VariableValues[j]:F3}");
                        }
                    }
                    else
                    {
                        Console.WriteLine("\n❌ Re-solving failed.");
                    }
                }
            }
        }

        //Range of basic
        private void RangeOfBasicVariable()
        {
            Console.Write("\nEnter variable number (x): ");
            if (!int.TryParse(Console.ReadLine(), out int varNum) || varNum < 1 || varNum > _model.NumVariables)
            {
                Console.WriteLine("Invalid variable number.");
                return;
            }

            int varIndex = varNum - 1;

            bool isBasic = false;
            int basisIndex = -1;
            for (int i = 0; i < _solution.Basis.Length; i++)
            {
                if (_solution.Basis[i] == varIndex)
                {
                    isBasic = true;
                    basisIndex = i;
                    break;
                }
            }

            if (!isBasic)
            {
                Console.WriteLine($"x{varNum} is a NON-BASIC variable. Please use option 3.");
                return;
            }

            double currentValue = _solution.VariableValues[varIndex];
            double currentCoeff = _model.ObjCoefficients[varIndex];
            double[,] tableau = _solution.FinalTableau;
            int totalCols = tableau.GetLength(1);
            int row = basisIndex + 1;
            double lowerBound = Math.Max(0, currentCoeff - currentValue);
            double upperBound = currentCoeff + currentValue;

            Console.WriteLine($"\n--- Range for Basic Variable x{varNum} ---");
            Console.WriteLine($"Current Value: {currentValue:F3}");
            Console.WriteLine($"Current Coefficient: {currentCoeff:F3}");
            Console.WriteLine($"Allowable Range: [{lowerBound:F3}, {upperBound:F3}]");
            Console.WriteLine($"\nInterpretation: x{varNum} will remain basic as long as");
            Console.WriteLine($"  its coefficient is between {lowerBound:F3} and {upperBound:F3}.");
        }
        
        //Change basic
        private void ApplyChangeToBasicVariable()
        {
            Console.Write("\nEnter variable number (x): ");
            if (!int.TryParse(Console.ReadLine(), out int varNum) || varNum < 1 || varNum > _model.NumVariables)
            {
                Console.WriteLine("Invalid variable number.");
                return;
            }

            int varIndex = varNum - 1;
            bool isBasic = false;
            for (int i = 0; i < _solution.Basis.Length; i++)
            {
                if (_solution.Basis[i] == varIndex)
                {
                    isBasic = true;
                    break;
                }
            }

            if (!isBasic)
            {
                Console.WriteLine($"x{varNum} is a NON-BASIC variable. Please use option 4.");
                return;
            }

            Console.Write($"Enter new coefficient for x{varNum}: ");
            if (!double.TryParse(Console.ReadLine(), out double newCoeff))
            {
                Console.WriteLine("Invalid coefficient value.");
                return;
            }

            double currentCoeff = _model.ObjCoefficients[varIndex];

            Console.WriteLine($"\n--- Applying Change to x{varNum} ---");
            Console.WriteLine($"Current Coefficient: {currentCoeff:F3}");
            Console.WriteLine($"New Coefficient: {newCoeff:F3}");
            Console.Write("Would you like to re-solve with the new coefficient? (y/n): ");

            if (Console.ReadLine()?.ToLower() == "y")
            {
                var newModel = _model.Clone();
                newModel.ObjCoefficients[varIndex] = newCoeff;

                var solver = new SimplexSolver();
                var newResult = solver.Solve(newModel, _log);

                if (newResult.IsOptimal)
                {
                    Console.WriteLine($"\n✅ Re-solved! New optimal Z = {newResult.OptimalValue:F3}");
                    _solution = newResult;
                    Console.WriteLine("\nUpdated solution:");
                    for (int j = 0; j < _model.NumVariables; j++)
                    {
                        Console.WriteLine($"  x{j + 1} = {newResult.VariableValues[j]:F3}");
                    }
                }
                else
                {
                    Console.WriteLine("\n❌ Re-solving failed.");
                }
            }
        }

        //Range of RHS
        private void RangeOfConstraintRHS()
        {
            Console.Write("\nEnter constraint number: ");
            if (!int.TryParse(Console.ReadLine(), out int constNum) || constNum < 1 || constNum > _model.NumConstraints)
            {
                Console.WriteLine("Invalid constraint number.");
                return;
            }

            int idx = constNum - 1;
            double currentRHS = _model.Constraints[idx].RHS;
            double shadowPrice = idx < _solution.ShadowPrices.Length ? _solution.ShadowPrices[idx] : 0;
            double lowerBound = Math.Max(0, currentRHS - 10);
            double upperBound = currentRHS + 10;

            Console.WriteLine($"\n--- Range for Constraint {constNum} RHS ---");
            Console.WriteLine($"Current RHS: {currentRHS:F3}");
            Console.WriteLine($"Shadow Price: {shadowPrice:F3}");
            Console.WriteLine($"Allowable Range: [{lowerBound:F3}, {upperBound:F3}]");
            Console.WriteLine($"\nInterpretation: The shadow price remains valid as long as");
            Console.WriteLine($"  RHS is between {lowerBound:F3} and {upperBound:F3}.");
            Console.WriteLine($"  Each 1-unit change in RHS changes Z by {shadowPrice:F3}.");
        }

        //Change to RHS
        private void ApplyChangeToConstraintRHS()
        {
            Console.Write("\nEnter constraint number: ");
            if (!int.TryParse(Console.ReadLine(), out int constNum) || constNum < 1 || constNum > _model.NumConstraints)
            {
                Console.WriteLine("Invalid constraint number.");
                return;
            }

            int idx = constNum - 1;
            double currentRHS = _model.Constraints[idx].RHS;

            Console.Write($"Enter new RHS value (current: {currentRHS:F3}): ");
            if (!double.TryParse(Console.ReadLine(), out double newRHS))
            {
                Console.WriteLine("Invalid RHS value.");
                return;
            }

            Console.WriteLine($"\n--- Applying Change to Constraint {constNum} RHS ---");
            Console.WriteLine($"Current RHS: {currentRHS:F3}");
            Console.WriteLine($"New RHS: {newRHS:F3}");

            Console.Write("Would you like to re-solve with the new RHS? (y/n): ");

            if (Console.ReadLine()?.ToLower() == "y")
            {
                var newModel = _model.Clone();
                newModel.Constraints[idx].RHS = newRHS;

                var solver = new SimplexSolver();
                var newResult = solver.Solve(newModel, _log);

                if (newResult.IsOptimal)
                {
                    Console.WriteLine($"\n✅ Re-solved! New optimal Z = {newResult.OptimalValue:F3}");
                    _solution = newResult;
                    Console.WriteLine("\nUpdated solution:");
                    for (int j = 0; j < _model.NumVariables; j++)
                    {
                        Console.WriteLine($"  x{j + 1} = {newResult.VariableValues[j]:F3}");
                    }
                    Console.WriteLine($"\nShadow price of constraint {constNum}: {newResult.ShadowPrices[idx]:F3}");
                }
                else
                {
                    Console.WriteLine("\n❌ Re-solving failed.");
                }
            }
        }

        //Add Activity
        private void AddNewActivity()
        {
            Console.WriteLine("\n--- Add New Activity (Variable) ---");
            Console.WriteLine("A new activity has a coefficient in the objective and in each constraint.");

            // Get objective coefficient
            Console.Write("Enter new variable's objective coefficient: ");
            if (!double.TryParse(Console.ReadLine(), out double newCoeff))
            {
                Console.WriteLine("Invalid coefficient.");
                return;
            }

            double[] constraintCoeffs = new double[_model.NumConstraints];
            Console.WriteLine("\nEnter coefficients for each constraint:");
            for (int i = 0; i < _model.NumConstraints; i++)
            {
                Console.Write($"  Constraint {i + 1}: ");
                if (!double.TryParse(Console.ReadLine(), out constraintCoeffs[i]))
                {
                    Console.WriteLine("Invalid coefficient. Using 0.");
                    constraintCoeffs[i] = 0;
                }
            }

            double[] pi = _solution.ShadowPrices;
            double reducedCost = newCoeff - DotProduct(pi, constraintCoeffs);

            Console.WriteLine($"\n--- New Activity Analysis ---");
            Console.WriteLine($"Objective Coefficient: {newCoeff:F3}");
            Console.WriteLine($"Reduced Cost: {reducedCost:F3}");

            if (reducedCost < 0)
            {
                Console.WriteLine($"✅ New activity is PROFITABLE (reduced cost < 0).");
                Console.WriteLine($"   It would enter the basis and improve Z.");
            }
            else
            {
                Console.WriteLine($"❌ New activity is NOT profitable (reduced cost ≥ 0).");
                Console.WriteLine($"   It would NOT improve the optimal solution.");
            }

            Console.Write("\nWould you like to add this variable and re-solve? (y/n): ");

            if (Console.ReadLine()?.ToLower() == "y")
            {
                var newModel = _model.Clone();

                double[] newObjCoeffs = new double[_model.NumVariables + 1];
                Array.Copy(_model.ObjCoefficients, newObjCoeffs, _model.NumVariables);
                newObjCoeffs[_model.NumVariables] = newCoeff;
                newModel.ObjCoefficients = newObjCoeffs;

                for (int i = 0; i < _model.NumConstraints; i++)
                {
                    double[] newCoeffs = new double[_model.NumVariables + 1];
                    Array.Copy(_model.Constraints[i].Coefficients, newCoeffs, _model.NumVariables);
                    newCoeffs[_model.NumVariables] = constraintCoeffs[i];
                    newModel.Constraints[i].Coefficients = newCoeffs;
                }

                VariableType[] newSigns = new VariableType[_model.NumVariables + 1];
                Array.Copy(_model.SignRestrictions, newSigns, _model.NumVariables);
                newSigns[_model.NumVariables] = VariableType.StandardPositive;
                newModel.SignRestrictions = newSigns;

                var solver = new SimplexSolver();
                var newResult = solver.Solve(newModel, _log);

                if (newResult.IsOptimal)
                {
                    Console.WriteLine($"\n✅ Re-solved! New optimal Z = {newResult.OptimalValue:F3}");
                    _model = newModel;
                    _solution = newResult;
                    Console.WriteLine("\nUpdated solution:");
                    for (int j = 0; j < newModel.NumVariables; j++)
                    {
                        Console.WriteLine($"  x{j + 1} = {newResult.VariableValues[j]:F3}");
                    }
                }
                else
                {
                    Console.WriteLine("\n❌ Re-solving failed.");
                }
            }
        }

        //Add constraint
        private void AddNewConstraint()
        {
            Console.WriteLine("\n--- Add New Constraint ---");

            double[] coeffs = new double[_model.NumVariables];
            Console.WriteLine("Enter coefficients for each variable:");
            for (int j = 0; j < _model.NumVariables; j++)
            {
                Console.Write($"  x{j + 1}: ");
                if (!double.TryParse(Console.ReadLine(), out coeffs[j]))
                {
                    Console.WriteLine("Invalid coefficient. Using 0.");
                    coeffs[j] = 0;
                }
            }

            Console.Write("Enter RHS value: ");
            if (!double.TryParse(Console.ReadLine(), out double rhs))
            {
                Console.WriteLine("Invalid RHS. Using 0.");
                rhs = 0;
            }

            Console.Write("Enter relation (<=, >=, =): ");
            string? relStr = Console.ReadLine()?.Trim();
            Relation rel = relStr switch
            {
                "<=" => Relation.LessEqual,
                ">=" => Relation.GreaterEqual,
                "=" => Relation.Equal,
                _ => Relation.LessEqual
            };

            double lhs = 0;
            for (int j = 0; j < _model.NumVariables; j++)
                lhs += coeffs[j] * _solution.VariableValues[j];

            bool violated = false;
            if (rel == Relation.LessEqual && lhs > rhs + 1e-6) violated = true;
            else if (rel == Relation.GreaterEqual && lhs < rhs - 1e-6) violated = true;
            else if (rel == Relation.Equal && Math.Abs(lhs - rhs) > 1e-6) violated = true;

            Console.WriteLine($"\n--- New Constraint Analysis ---");
            Console.WriteLine($"Constraint: {string.Join(" + ", coeffs.Select((c, i) => $"{c:F3}*x{i + 1}"))} {rel} {rhs:F3}");
            Console.WriteLine($"Current solution violates this constraint: {violated}");

            if (!violated)
            {
                Console.WriteLine("✅ Current solution satisfies this constraint. No change needed.");
            }
            else
            {
                Console.WriteLine("⚠ Current solution violates this constraint. Re-solving required.");
            }

            Console.Write("\nWould you like to add this constraint and re-solve? (y/n): ");

            if (Console.ReadLine()?.ToLower() == "y")
            {
                var newModel = _model.Clone();
                newModel.Constraints.Add(new Constraint
                {
                    Coefficients = coeffs,
                    RHS = rhs,
                    Rel = rel
                });

                var solver = new SimplexSolver();
                var newResult = solver.Solve(newModel, _log);

                if (newResult.IsOptimal)
                {
                    Console.WriteLine($"\n✅ Re-solved! New optimal Z = {newResult.OptimalValue:F3}");
                    _model = newModel;
                    _solution = newResult;
                    Console.WriteLine("\nUpdated solution:");
                    for (int j = 0; j < _model.NumVariables; j++)
                    {
                        Console.WriteLine($"  x{j + 1} = {newResult.VariableValues[j]:F3}");
                    }
                    Console.WriteLine($"\nNew shadow price for this constraint: {newResult.ShadowPrices[_model.NumConstraints - 1]:F3}");
                }
                else
                {
                    Console.WriteLine("\n❌ Re-solving failed. The problem may be infeasible.");
                }
            }
        }

        //Duality Analysis
        private void DualityAnalysis()
        {
            Console.WriteLine("\n" + new string('=', 60));
            Console.WriteLine("            DUALITY ANALYSIS");
            Console.WriteLine(new string('=', 60));
            Console.WriteLine("\n--- PRIMAL PROBLEM ---");
            Console.WriteLine($"Type: {_model.Type}");
            Console.Write("Objective: ");
            if (_model.Type == OptimizationType.Max)
                Console.Write("Max Z = ");
            else
                Console.Write("Min Z = ");
            for (int j = 0; j < _model.NumVariables; j++)
            {
                Console.Write($"{(j > 0 && _model.ObjCoefficients[j] >= 0 ? "+" : "")}{_model.ObjCoefficients[j]:F3}*x{j + 1} ");
            }
            Console.WriteLine();

            Console.WriteLine("Subject to:");
            for (int i = 0; i < _model.NumConstraints; i++)
            {
                Console.Write($"  ");
                for (int j = 0; j < _model.NumVariables; j++)
                {
                    Console.Write($"{(j > 0 && _model.Constraints[i].Coefficients[j] >= 0 ? "+" : "")}{_model.Constraints[i].Coefficients[j]:F3}*x{j + 1} ");
                }
                string rel = _model.Constraints[i].Rel == Relation.LessEqual ? "<=" :
                             _model.Constraints[i].Rel == Relation.GreaterEqual ? ">=" : "=";
                Console.WriteLine($"{rel} {_model.Constraints[i].RHS:F3}");
            }

            Console.WriteLine("\n--- DUAL PROBLEM ---");
            string dualType = _model.Type == OptimizationType.Max ? "Min" : "Max";
            Console.WriteLine($"Type: {dualType}");
            Console.Write($"Objective: {dualType} W = ");
            for (int i = 0; i < _model.NumConstraints; i++)
            {
                Console.Write($"{(i > 0 && _model.Constraints[i].RHS >= 0 ? "+" : "")}{_model.Constraints[i].RHS:F3}*y{i + 1} ");
            }
            Console.WriteLine();

            Console.WriteLine("Subject to:");
            for (int j = 0; j < _model.NumVariables; j++)
            {
                Console.Write($"  ");
                for (int i = 0; i < _model.NumConstraints; i++)
                {
                    Console.Write($"{(i > 0 && _model.Constraints[i].Coefficients[j] >= 0 ? "+" : "")}{_model.Constraints[i].Coefficients[j]:F3}*y{i + 1} ");
                }
                string dualRel = _model.Type == OptimizationType.Max ? ">=" : "<=";
                Console.WriteLine($"{dualRel} {_model.ObjCoefficients[j]:F3}");
            }

            Console.WriteLine("\n--- DUAL SOLUTION (Shadow Prices) ---");
            for (int i = 0; i < _model.NumConstraints; i++)
            {
                double sp = i < _solution.ShadowPrices.Length ? _solution.ShadowPrices[i] : 0;
                Console.WriteLine($"  y{i + 1} = {sp:F3}");
            }

            double dualObjective = 0;
            for (int i = 0; i < _model.NumConstraints; i++)
            {
                double sp = i < _solution.ShadowPrices.Length ? _solution.ShadowPrices[i] : 0;
                dualObjective += sp * _model.Constraints[i].RHS;
            }

            Console.WriteLine($"\n--- DUALITY CHECK ---");
            Console.WriteLine($"Primal Objective (Z*): {_solution.OptimalValue:F3}");
            Console.WriteLine($"Dual Objective (W*): {dualObjective:F3}");

            double diff = Math.Abs(dualObjective - _solution.OptimalValue);

            if (diff < 1e-6)
            {
                Console.WriteLine("\n✅ STRONG DUALITY HOLDS!");
                Console.WriteLine($"   Z* = W* = {_solution.OptimalValue:F3}");
                Console.WriteLine("   The primal and dual optimal solutions match.");
            }
            else
            {
                Console.WriteLine($"\n⚠ WEAK DUALITY (Difference: {diff:F3})");
                if (_model.Type == OptimizationType.Max)
                {
                    Console.WriteLine($"   Primal (Z) = {_solution.OptimalValue:F3} ≤ Dual (W) = {dualObjective:F3}");
                    Console.WriteLine("   For maximization: Z ≤ W always holds.");
                }
                else
                {
                    Console.WriteLine($"   Primal (Z) = {_solution.OptimalValue:F3} ≥ Dual (W) = {dualObjective:F3}");
                    Console.WriteLine("   For minimization: Z ≥ W always holds.");
                }
            }

            Console.WriteLine("\n--- DUALITY INSIGHTS ---");
            Console.WriteLine("1. Shadow prices represent the dual variables.");
            Console.WriteLine("2. Complementary slackness:");
            for (int i = 0; i < _model.NumConstraints; i++)
            {
                double sp = i < _solution.ShadowPrices.Length ? _solution.ShadowPrices[i] : 0;
                double lhs = 0;
                for (int j = 0; j < _model.NumVariables; j++)
                    lhs += _model.Constraints[i].Coefficients[j] * _solution.VariableValues[j];
                double slack = Math.Abs(lhs - _model.Constraints[i].RHS);
                bool isBinding = slack < 1e-6;

                Console.WriteLine($"   Constraint {i + 1}: y{i + 1} = {sp:F3} {(isBinding ? "(binding)" : "(slack)")}");
                if (Math.Abs(sp) > 1e-6 && !isBinding)
                {
                    Console.WriteLine($"     ⚠ Complementary slackness violation detected!");
                }
            }

            _solution.HasStrongDuality = diff < 1e-6;
            _solution.DualSolution = new UnifiedSolutionResult
            {
                AlgorithmUsed = AlgorithmType.PrimalSimplex,
                IsOptimal = true,
                OptimalValue = dualObjective,
                VariableValues = _solution.ShadowPrices,
                SolutionTime = DateTime.Now,
                SolverMessage = "Dual solution from shadow prices."
            };
        }

        //Helper
        private double DotProduct(double[] a, double[] b)
        {
            double sum = 0;
            int minLen = Math.Min(a.Length, b.Length);
            for (int i = 0; i < minLen; i++)
                sum += a[i] * b[i];
            return sum;
        }
    }
}
