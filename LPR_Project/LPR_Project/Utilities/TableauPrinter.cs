using System;
using System.Collections.Generic;
using System.Text;

namespace LinearProgrammingSolver
{
    public static class TableauPrinter
    {
        public static void PrintTableau(double[,] tableau, int[] basis, List<string> colNames, StringBuilder log)
        {
            int rows = tableau.GetLength(0);
            int cols = tableau.GetLength(1);

            StringBuilder sb = new StringBuilder();
            sb.Append(string.Format("{0,-8}", "Basic"));
            for (int j = 0; j < cols; j++) sb.Append(string.Format("{0,10}", colNames[j]));
            sb.AppendLine();
            sb.AppendLine(new string('-', 8 + cols * 10));

            for (int i = 0; i < rows; i++)
            {
                string bName = (i == 0) ? "Z" : colNames[basis[i - 1]];
                sb.Append(string.Format("{0,-8}", bName));
                for (int j = 0; j < cols; j++)
                {
                    sb.Append(string.Format("{0,10}", NumberFormatter.Format(tableau[i, j])));
                }
                sb.AppendLine();
            }
            Logger.Log(log, sb.ToString());
        }

        public static void PrintCanonicalForm(double[,] tableau, List<string> colNames, StringBuilder log)
        {
            Logger.Log(log, "\nCanonical Form:");
            PrintTableau(tableau, new int[tableau.GetLength(0) - 1], colNames, log);
        }
    }
}
