using System.Text;

namespace LinearProgrammingSolver
{
    public class DualitySolver : ISolver
    {
        public string GetAlgorithmName() => "Duality Analysis";
        public bool CanHandleIntegerProblems => true;
        public bool CanHandleContinuousProblems => true;

        public UnifiedSolutionResult Solve(LPModel model, StringBuilder log)
        {
            CuttingPlaneSolver helper = new CuttingPlaneSolver();
            return helper.SolveDualityAnalysis(model, log);
        }
    }
}
