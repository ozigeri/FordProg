using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace FordProg_Beadando
{
    public partial class MainWindow : Window
    {
        private Analyzer analyzer = new Analyzer();
        private string[] currentRows = Array.Empty<string>();
        private string[] currentCols = Array.Empty<string>();
        private List<TableRow> tableRows = new List<TableRow>();

        public MainWindow()
        {
            InitializeComponent();
            GrammarComboBox.Items.Add("Aritmetikai kifejezések");
            GrammarComboBox.Items.Add("Logikai kifejezések");
            GrammarComboBox.SelectedIndex = 0;
        }

        private void GrammarComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            analyzer.isLogical = GrammarComboBox.SelectedIndex == 1;
            analyzer.LoadDefaultTable();

            if (analyzer.isLogical)
            {
                currentRows = new string[] { "E", "E'", "T", "T'", "F", "|", "&", "!", "(", ")", "v", "#" };
                currentCols = new string[] { "|", "&", "!", "(", ")", "v", "#" };
                RulesList.ItemsSource = new List<RuleRow>
                {
                    new RuleRow("–", "S -> E#"),
                    new RuleRow("1", "E -> TE'"),
                    new RuleRow("2", "E' -> |TE'"),
                    new RuleRow("3", "E' -> ε"),
                    new RuleRow("4", "T -> FT'"),
                    new RuleRow("5", "T' -> &FT'"),
                    new RuleRow("6", "T' -> ε"),
                    new RuleRow("7", "F -> !F"),
                    new RuleRow("8", "F -> (E)"),
                    new RuleRow("9", "F -> v")
                };
                FillExamplesMenu(ValidExamplesMenu, new string[] { "!(a | b) & c", "(v & v) | !v" });
                FillExamplesMenu(InvalidExamplesMenu, new string[] { "v & | v", "!(a | b" });
                ExpressionTextBox.Text = "!(a | b) & c";
            }
            else
            {
                currentRows = new string[] { "E", "E'", "T", "T'", "F", "+", "*", "(", ")", "i", "#" };
                currentCols = new string[] { "+", "*", "(", ")", "i", "#" };
                RulesList.ItemsSource = new List<RuleRow>
                {
                    new RuleRow("–", "S -> E#"),
                    new RuleRow("1", "E -> TE'"),
                    new RuleRow("2", "E' -> +TE'"),
                    new RuleRow("3", "E' -> ε"),
                    new RuleRow("4", "T -> FT'"),
                    new RuleRow("5", "T' -> *FT'"),
                    new RuleRow("6", "T' -> ε"),
                    new RuleRow("7", "F -> (E)"),
                    new RuleRow("8", "F -> i")
                };
                FillExamplesMenu(ValidExamplesMenu, new string[] { "i + i * i", "i + (i * i)", "(3 * 4) + 2", "(i + i) * i" });
                FillExamplesMenu(InvalidExamplesMenu, new string[] { "i + * i", "(i + i", "i i" });
                ExpressionTextBox.Text = "i + i * i";
            }

            LoadTable();
            RunAnalysis();
        }

        private void AnalyzeButton_Click(object sender, RoutedEventArgs e)
        {
            ParsingTableGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            ParsingTableGrid.CommitEdit(DataGridEditingUnit.Row, true);
            ReadTable();
            RunAnalysis();
        }

        private void ResetTableButton_Click(object sender, RoutedEventArgs e)
        {
            analyzer.LoadDefaultTable();
            LoadTable();
            RunAnalysis();
        }

        private void FillExamplesMenu(MenuItem menu, string[] examples)
        {
            menu.Items.Clear();
            FontFamily font = (FontFamily)FindResource("CodeFont");

            foreach (string example in examples)
            {
                MenuItem item = new MenuItem
                {
                    Header = example,
                    FontFamily = font
                };
                item.Click += (s, e) =>
                {
                    ExpressionTextBox.Text = example;
                    ReadTable();
                    RunAnalysis();
                };
                menu.Items.Add(item);
            }
        }

        private void LoadTable()
        {
            ParsingTableGrid.Columns.Clear();
            Style headerStyle = (Style)FindResource("CenteredColumnHeaderStyle");
            Style textStyle = (Style)FindResource("TableCellTextStyle");
            Style editStyle = (Style)FindResource("TableCellEditStyle");

            for (int c = 0; c < currentCols.Length; c++)
            {
                ParsingTableGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = currentCols[c],
                    MinWidth = 64,
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                    HeaderStyle = headerStyle,
                    ElementStyle = textStyle,
                    EditingElementStyle = editStyle,
                    Binding = new Binding($"Cells[{c}]")
                });
            }

            tableRows = new List<TableRow>();
            for (int r = 0; r < currentRows.Length; r++)
            {
                string[] cells = new string[currentCols.Length];
                for (int c = 0; c < currentCols.Length; c++)
                {
                    cells[c] = analyzer.GetCell(currentRows[r], currentCols[c]);
                }
                tableRows.Add(new TableRow(currentRows[r], cells));
            }

            ParsingTableGrid.ItemsSource = tableRows;
        }

        private void ReadTable()
        {
            analyzer.table.Clear();
            for (int r = 0; r < tableRows.Count; r++)
            {
                for (int c = 0; c < currentCols.Length; c++)
                {
                    string value = (tableRows[r].Cells[c] ?? "").Trim();
                    if (value != "")
                    {
                        analyzer.table[currentRows[r] + " " + currentCols[c]] = value;
                    }
                }
            }
        }

        private void RunAnalysis()
        {
            analyzer.input = ExpressionTextBox.Text ?? "";
            analyzer.Prepare();
            bool isAccepted = analyzer.Analyze();

            PreparedInputText.Text = analyzer.input;
            StepsGrid.ItemsSource = null;
            StepsGrid.ItemsSource = analyzer.steps;
            StepsGrid.SelectedItem = null;
            SelectedCellInfoText.Text = "";
            StepCountText.Text = $"{Math.Max(0, analyzer.steps.Count - 1)} lépés";

            Brush brush = (Brush)FindResource(isAccepted ? "SuccessBrush" : "ErrorBrush");
            StatusText.Foreground = brush;
            StatusText.Text = isAccepted ? "Elfogadva – a kifejezés helyes" : "Elutasítva – szintaktikai hiba";

            ErrorBanner.Visibility = isAccepted ? Visibility.Collapsed : Visibility.Visible;
            ErrorBannerText.Text = analyzer.message;
        }

        private void StepsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ParsingTableGrid.SelectedCells.Clear();

            if (StepsGrid.SelectedItem is not StepRow step)
            {
                SelectedCellInfoText.Text = "";
                return;
            }

            if (step.StepNumber == 0)
            {
                SelectedCellInfoText.Text = "Kezdőkonfiguráció";
                return;
            }

            SelectedCellInfoText.Text = $"Cella: [{step.RowSymbol}, {step.ColumnSymbol}]";
            int r = Array.IndexOf(currentRows, step.RowSymbol);
            int c = Array.IndexOf(currentCols, step.ColumnSymbol);

            if (r >= 0 && c >= 0 && r < tableRows.Count && c < ParsingTableGrid.Columns.Count)
            {
                ParsingTableGrid.SelectedCells.Add(new DataGridCellInfo(tableRows[r], ParsingTableGrid.Columns[c]));
            }
        }
    }
}
