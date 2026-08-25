using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LinearProgrammingSolver
{
    public static class Logger
    {
        public static void Log(StringBuilder sb, string message)
        {
            Console.WriteLine(message);
            sb.AppendLine(message);
        }

        public static void LogSuccess(StringBuilder sb, string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"✓ {message}");
            Console.ResetColor();
            sb.AppendLine($"✓ {message}");
        }

        public static void LogError(StringBuilder sb, string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"✗ {message}");
            Console.ResetColor();
            sb.AppendLine($"✗ {message}");
        }

        public static void LogWarning(StringBuilder sb, string message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"⚠ {message}");
            Console.ResetColor();
            sb.AppendLine($"⚠ {message}");
        }
    }
}
