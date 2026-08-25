using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LinearProgrammingSolver
{
    public interface ISolver
    {
        UnifiedSolutionResult Solve(LPModel model, StringBuilder log);
        string GetAlgorithmName();
        bool CanHandleIntegerProblems { get; }
        bool CanHandleContinuousProblems { get; }
    }
}
