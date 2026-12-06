using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FordProg_Beadando
{
    public class StepRow
    {
        public int StepNumber { get; set; }
        public string UsedCell { get; set; } = "";
        public string RowSymbol { get; set; } = "";
        public string ColumnSymbol { get; set; } = "";
        public string RemainingInput { get; set; } = "";
        public string StackContent { get; set; } = "";
        public string AppliedRules { get; set; } = "";
        public bool IsAccepted { get; set; }
        public bool IsError { get; set; }

        public string Configuration
        {
            get { return $"({RemainingInput}, {StackContent}, {AppliedRules})"; }
        }
    }

    public class TableRow
    {
        public string Symbol { get; set; }
        public string[] Cells { get; set; }

        public TableRow(string symbol, string[] cells)
        {
            Symbol = symbol;
            Cells = cells;
        }
    }

    public class RuleRow
    {
        public string Number { get; set; }
        public string Production { get; set; }

        public RuleRow(string number, string production)
        {
            Number = number;
            Production = production;
        }
    }

    internal class Analyzer
    {
        public Stack<string> stack = new Stack<string>();
        public List<int> rules = new List<int>();
        public List<StepRow> steps = new List<StepRow>();
        public string message = "";
        public string input = "";
        public bool isLogical = false;
        private int index = 0;

        public Dictionary<string, string> table = new Dictionary<string, string>();

        public void LoadDefaultTable()
        {
            if (isLogical)
            {
                table = new Dictionary<string, string>
                {
                    { "E !", "(TE', 1)" },
                    { "E (", "(TE', 1)" },
                    { "E v", "(TE', 1)" },
                    { "E' |", "(|TE', 2)" },
                    { "E' )", "(ε, 3)" },
                    { "E' #", "(ε, 3)" },
                    { "T !", "(FT', 4)" },
                    { "T (", "(FT', 4)" },
                    { "T v", "(FT', 4)" },
                    { "T' |", "(ε, 6)" },
                    { "T' &", "(&FT', 5)" },
                    { "T' )", "(ε, 6)" },
                    { "T' #", "(ε, 6)" },
                    { "F !", "(!F, 7)" },
                    { "F (", "((E), 8)" },
                    { "F v", "(v, 9)" },
                    { "| |", "pop" },
                    { "& &", "pop" },
                    { "! !", "pop" },
                    { "( (", "pop" },
                    { ") )", "pop" },
                    { "v v", "pop" },
                    { "# #", "elfogad" }
                };
            }
            else
            {
                table = new Dictionary<string, string>
                {
                    { "E (", "(TE', 1)" },
                    { "E i", "(TE', 1)" },
                    { "E' +", "(+TE', 2)" },
                    { "E' )", "(ε, 3)" },
                    { "E' #", "(ε, 3)" },
                    { "T (", "(FT', 4)" },
                    { "T i", "(FT', 4)" },
                    { "T' +", "(ε, 6)" },
                    { "T' *", "(*FT', 5)" },
                    { "T' )", "(ε, 6)" },
                    { "T' #", "(ε, 6)" },
                    { "F (", "((E), 7)" },
                    { "F i", "(i, 8)" },
                    { "+ +", "pop" },
                    { "* *", "pop" },
                    { "( (", "pop" },
                    { ") )", "pop" },
                    { "i i", "pop" },
                    { "# #", "elfogad" }
                };
            }
        }

        private StepRow CreateStep(string usedCell, string rowSymbol, string colSymbol)
        {
            string remaining = input.Substring(index);
            string stackText = "";
            foreach (string item in stack)
            {
                stackText += item;
            }

            string rulesText = "";
            foreach (int item in rules)
            {
                rulesText += item;
            }

            if (rulesText == "")
            {
                rulesText = "ε";
            }

            return new StepRow
            {
                StepNumber = steps.Count,
                UsedCell = usedCell,
                RowSymbol = rowSymbol,
                ColumnSymbol = colSymbol,
                RemainingInput = remaining,
                StackContent = stackText,
                AppliedRules = rulesText
            };
        }

        public string[]? SplitCell(string cell)
        {
            if (cell.Length < 2 || cell[0] != '(' || cell[cell.Length - 1] != ')')
            {
                return null;
            }

            string inner = cell.Substring(1, cell.Length - 2);
            string[] parts = inner.Split(',');
            if (parts.Length != 2)
            {
                return null;
            }

            parts[0] = parts[0].Trim();
            parts[1] = parts[1].Trim();
            return parts;
        }

        public List<string> SplitSymbols(string alpha)
        {
            List<string> list = new List<string>();
            int i = 0;
            while (i < alpha.Length)
            {
                if (char.IsWhiteSpace(alpha[i]))
                {
                    i++;
                }
                else if (i + 1 < alpha.Length && alpha[i + 1] == '\'')
                {
                    list.Add(alpha.Substring(i, 2));
                    i += 2;
                }
                else
                {
                    list.Add(alpha[i].ToString());
                    i++;
                }
            }
            return list;
        }

        public string GetCell(string rowSymbol, string colSymbol)
        {
            string key = rowSymbol + " " + colSymbol;
            if (table.ContainsKey(key))
            {
                return table[key];
            }
            return "";
        }

        public void Prepare()
        {
            if (isLogical)
            {
                input = Regex.Replace(input, "[A-Za-z_][A-Za-z0-9_]*", "v");
            }
            else
            {
                input = Regex.Replace(input, "[0-9]+", "i");
            }

            input = Regex.Replace(input, @"\s+", "");
            if (!input.EndsWith("#"))
            {
                input += "#";
            }
        }

        public bool Analyze()
        {
            index = 0;
            stack.Clear();
            stack.Push("#");
            stack.Push("E");
            rules.Clear();
            steps.Clear();
            steps.Add(CreateStep("kezdet", "", ""));

            while (true)
            {
                if (steps.Count > 1000)
                {
                    message = "Túl sok lépés – az elemzőtábla valószínűleg ciklikus.";
                    return false;
                }

                if (stack.Count == 0 || index >= input.Length)
                {
                    message = "A verem vagy a bemenet elfogyott az elemzés befejezése előtt.";
                    return false;
                }

                string a = input[index].ToString();
                string X = stack.Peek();
                string cell = GetCell(X, a);

                if (cell == "")
                {
                    StepRow errorStep = CreateStep("(üres)", X, a);
                    errorStep.IsError = true;
                    steps.Add(errorStep);
                    message = "Szintaktikai hiba: a [" + X + ", " + a + "] cella üres (" + (index + 1) + ". pozíció).";
                    return false;
                }
                else if (cell == "elfogad")
                {
                    StepRow acceptStep = CreateStep(cell, X, a);
                    acceptStep.AppliedRules = "OK";
                    acceptStep.IsAccepted = true;
                    steps.Add(acceptStep);
                    message = "helyes";
                    return true;
                }
                else if (cell == "pop")
                {
                    stack.Pop();
                    index++;
                    steps.Add(CreateStep(cell, X, a));
                }
                else
                {
                    string[]? parts = SplitCell(cell);
                    if (parts == null || !int.TryParse(parts[1], out int ruleNumber))
                    {
                        message = "Hibás cellaformátum a [" + X + ", " + a + "] cellában: " + cell;
                        return false;
                    }

                    stack.Pop();
                    if (parts[0] != "e" && parts[0] != "ε" && parts[0] != "")
                    {
                        List<string> symbols = SplitSymbols(parts[0]);
                        for (int i = symbols.Count - 1; i >= 0; i--)
                        {
                            stack.Push(symbols[i]);
                        }
                    }

                    rules.Add(ruleNumber);
                    steps.Add(CreateStep(cell, X, a));
                }
            }
        }
    }
}
