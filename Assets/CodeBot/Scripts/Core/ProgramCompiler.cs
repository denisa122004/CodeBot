using System.Collections.Generic;

namespace CodeBot.Core
{
    /// <summary>Un pas concret de execuție, obținut după desfacerea grupurilor „Repetă”.</summary>
    public readonly struct ExecStep
    {
        public readonly CommandType Command;
        /// <summary>Indexul blocului din program (pentru evidențierea în UI).</summary>
        public readonly int BlockIndex;
        /// <summary>Indexul blocului „Repetă” care conține pasul, sau -1.</summary>
        public readonly int RepeatBlockIndex;
        /// <summary>Repetarea curentă (1..Total), 0 dacă pasul nu e într-un grup.</summary>
        public readonly int Iteration;
        public readonly int IterationTotal;

        public ExecStep(CommandType cmd, int block, int repeatBlock, int iteration, int total)
        {
            Command = cmd; BlockIndex = block; RepeatBlockIndex = repeatBlock;
            Iteration = iteration; IterationTotal = total;
        }
    }

    /// <summary>
    /// Transformă programul vizual într-o listă liniară de pași.
    /// Exemplu: [Înainte, Repetă×3, Stânga, Înainte, Sfârșit, Salt]
    ///       -> Înainte, (Stânga, Înainte) de 3 ori, Salt  = 8 pași.
    /// Presupune un program deja validat (vezi ProgramModel.Validate).
    /// </summary>
    public static class ProgramCompiler
    {
        public static List<ExecStep> Compile(ProgramModel program)
        {
            var steps = new List<ExecStep>();
            var blocks = program.Blocks;
            int i = 0;
            while (i < blocks.Count)
            {
                var b = blocks[i];
                if (b.Type == CommandType.RepeatStart)
                {
                    int end = FindEnd(program, i);
                    if (end < 0) break; // program invalid: nu ar trebui să ajungem aici
                    for (int iter = 1; iter <= b.RepeatCount; iter++)
                    {
                        for (int k = i + 1; k < end; k++)
                        {
                            steps.Add(new ExecStep(blocks[k].Type, k, i, iter, b.RepeatCount));
                            if (steps.Count > ProgramModel.MaxExecutedSteps) return steps;
                        }
                    }
                    i = end + 1;
                }
                else
                {
                    if (CommandInfo.IsPrimitive(b.Type))
                        steps.Add(new ExecStep(b.Type, i, -1, 0, 0));
                    if (steps.Count > ProgramModel.MaxExecutedSteps) return steps;
                    i++;
                }
            }
            return steps;
        }

        /// <summary>Numără pașii fără a construi lista (folosit la validare).</summary>
        public static int CountExecutedSteps(ProgramModel program)
        {
            int total = 0;
            int multiplier = 1;
            foreach (var b in program.Blocks)
            {
                if (b.Type == CommandType.RepeatStart) multiplier = b.RepeatCount;
                else if (b.Type == CommandType.RepeatEnd) multiplier = 1;
                else total += multiplier;
            }
            return total;
        }

        private static int FindEnd(ProgramModel program, int start)
        {
            for (int k = start + 1; k < program.Count; k++)
            {
                if (program[k].Type == CommandType.RepeatEnd) return k;
                if (program[k].Type == CommandType.RepeatStart) return -1;
            }
            return -1;
        }

        /// <summary>
        /// Construiește un program din notația text a soluțiilor (ex. „(F R F L)x5 F”).
        /// Folosit de teste și de uneltele de verificare; jucătorul nu vede această notație.
        /// </summary>
        public static List<ProgramBlock> ParseNotation(string notation)
        {
            var result = new List<ProgramBlock>();
            string s = notation.Replace("(", " ( ").Replace(")", " ) ");
            var tokens = s.Split(new[] { ' ', '\t', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            int startIndex = -1;
            for (int i = 0; i < tokens.Length; i++)
            {
                string t = tokens[i];
                if (t == "(")
                {
                    startIndex = result.Count;
                    result.Add(new ProgramBlock(CommandType.RepeatStart, ProgramModel.DefaultRepeat));
                }
                else if (t == ")")
                {
                    int count = ProgramModel.DefaultRepeat;
                    if (i + 1 < tokens.Length && tokens[i + 1].StartsWith("x") && int.TryParse(tokens[i + 1].Substring(1), out int n))
                    {
                        count = n; i++;
                    }
                    if (startIndex >= 0)
                    {
                        // Construim direct structura (fără clamp) ca să putem testa și valori invalide.
                        var b = result[startIndex];
                        b.RepeatCount = count;
                        result[startIndex] = b;
                    }
                    result.Add(new ProgramBlock(CommandType.RepeatEnd));
                    startIndex = -1;
                }
                else if (CommandInfo.TryParseLetter(t, out var cmd))
                {
                    result.Add(new ProgramBlock(cmd));
                }
                else
                {
                    throw new System.FormatException("Token necunoscut în notația programului: " + t);
                }
            }
            return result;
        }
    }
}
