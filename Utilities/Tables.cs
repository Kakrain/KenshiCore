using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KenshiCore.Utilities
{
    public static class Tables
    {
        public static void Print(string[][] table, bool header = true)
        {
            if (table.Length == 0) return;
            var rows = header ? table : table.Skip(1).ToArray();

            
            if (Console.IsOutputRedirected)
            {
                foreach (var row in rows) Console.WriteLine(string.Join('\t', row));
                return;
            }

            int cols = table[0].Length;
            var widths = Enumerable.Range(0, cols).Select(c => table.Max(r => r[c].Length)).ToArray();

            for (int r = 0; r < rows.Length; r++)
            {
                Console.WriteLine(string.Join("  ", rows[r].Select((cell, c) => cell.PadRight(widths[c]))).TrimEnd());
                if (header && r == 0)
                    Console.WriteLine(string.Join("  ", widths.Select(w => new string('-', w))));
            }
        }
        public static string[][] Select(string[][] table, params string[] columns)
        {
            var idx = columns.Select(c => Array.IndexOf(table[0], c)).ToArray();
            if (idx.Contains(-1))
                throw new ArgumentException($"Unknown column in: {string.Join(", ", columns)}");
            return table.Select(row => idx.Select(i => row[i]).ToArray()).ToArray();
        }
    }
}
