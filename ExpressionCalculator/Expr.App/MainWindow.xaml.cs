using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Expr.Core;

namespace Expr.App;

public partial class MainWindow : Window
{
    private ParseNode? _currentRoot;
    private List<DerivationStep> _derivationSteps = new();
    private int _visibleStepCount = int.MaxValue;

    public MainWindow()
    {
        InitializeComponent();

        CmbPresetExpr.ItemsSource = new[]
        {
            "2 + 3 * 4",
            "(2 + 3) * 4",
            "8 - 3 - 2",
            "100 / 10 / 5",
            "2 * (3 + 4) * 5",
            "((7))",
            "42",
            "2 + (eroare sintactică)",
            "(2 + 3 (paranteză lipsă)",
            "2 $ 3 (caracter necunoscut)",
            "5 / 0 (împărțire la zero)"
        };
        CmbPresetExpr.SelectedIndex = 0;

        AnalyzeCurrentExpression();
        GenerateAmbiguousView();
    }

    // =========================================================================
    // 1. ANALIZA EXPRESIEI ȘI AFIȘAREA REZULTATULUI / ERORILOR
    // =========================================================================
    private void BtnAnalyze_Click(object sender, RoutedEventArgs e) => AnalyzeCurrentExpression();

    private void TxtExpression_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AnalyzeCurrentExpression();
    }

    private void CmbPresetExpr_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CmbPresetExpr.SelectedItem is not string selected) return;
        string clean = selected.Split(" (")[0];
        if (selected.StartsWith("(2 + 3 (")) clean = "(2 + 3";
        TxtExpression.Text = clean;
        AnalyzeCurrentExpression();
    }

    private void AnalyzeCurrentExpression()
    {
        string expr = TxtExpression.Text;
        LstTokens.Items.Clear();
        GridDerivation.ItemsSource = null;
        TreeCanvas.Children.Clear();
        _currentRoot = null;

        try
        {
            var tokens = Lexer.Tokenize(expr);
            foreach (var t in tokens)
                LstTokens.Items.Add(t.ToString());

            var parser = new Parser(tokens);
            _currentRoot = parser.ParseRoot();

            _derivationSteps = DerivationBuilder.BuildLeftmostDerivation(_currentRoot);
            GridDerivation.ItemsSource = _derivationSteps;
            _visibleStepCount = _derivationSteps.Count;

            decimal result = Evaluator.Evaluate(_currentRoot);

            BannerStatus.Background = new SolidColorBrush(Color.FromRgb(227, 244, 234));
            BannerStatus.BorderBrush = new SolidColorBrush(Color.FromRgb(31, 122, 76));
            TxtResultHeadline.Foreground = new SolidColorBrush(Color.FromRgb(31, 122, 76));
            TxtResultHeadline.Text = $"✓ Rezultat final: {result}";
            TxtErrorPointer.Visibility = Visibility.Collapsed;

            UpdateStepStatusText();
            RedrawMainTree();
        }
        catch (ParseError err)
        {
            ShowErrorWithCaret(expr, err.Message, err.Position);
        }
    }

    private void ShowErrorWithCaret(string expr, string message, int pos)
    {
        BannerStatus.Background = new SolidColorBrush(Color.FromRgb(253, 236, 234));
        BannerStatus.BorderBrush = new SolidColorBrush(Color.FromRgb(179, 38, 30));
        TxtResultHeadline.Foreground = new SolidColorBrush(Color.FromRgb(179, 38, 30));
        TxtResultHeadline.Text = $"✗ Eroare: {message}";

        int caretSpaces = Math.Max(0, pos - 1);
        string pointerLine = $"{expr}\n{new string(' ', caretSpaces)}^ (poziția {pos})";
        TxtErrorPointer.Text = pointerLine;
        TxtErrorPointer.Visibility = Visibility.Visible;
    }

    // =========================================================================
    // 2. DESENAREA ARBORELUI DE DERIVARE ȘI AST PE CANVAS
    // =========================================================================
    private void ChkShowAst_Click(object sender, RoutedEventArgs e) => RedrawMainTree();

    private void RedrawMainTree()
    {
        TreeCanvas.Children.Clear();
        if (_currentRoot == null) return;

        bool showAst = ChkShowAst.IsChecked == true;
        bool showValues = ChkShowValues.IsChecked == true;

        ParseNode treeToDraw = showAst ? _currentRoot.ToAst() : _currentRoot;

        // Colectăm nodurile care au fost deja expandate în modul Pas cu Pas
        HashSet<ParseNode>? expandedNodes = null;
        if (!showAst && _visibleStepCount < _derivationSteps.Count)
        {
            expandedNodes = _derivationSteps
                .Take(_visibleStepCount)
                .Where(s => s.ExpandedNode != null)
                .Select(s => s.ExpandedNode!)
                .ToHashSet();
        }

        DrawTreeOnCanvas(TreeCanvas, treeToDraw, showValues, expandedNodes);
    }

    private void DrawTreeOnCanvas(Canvas canvas, ParseNode root, bool showValues, HashSet<ParseNode>? expandedSet)
    {
        var positions = new Dictionary<ParseNode, Point>();
        int leafCounter = 0;
        const double xSpacing = 74.0;
        const double ySpacing = 68.0;

        bool IsChildrenVisible(ParseNode node) => expandedSet == null || expandedSet.Contains(node);

        void ComputeLayout(ParseNode node, int depth)
        {
            double y = 35 + depth * ySpacing;
            if (node.IsTerminal || !IsChildrenVisible(node))
            {
                double x = 50 + leafCounter * xSpacing;
                leafCounter++;
                positions[node] = new Point(x, y);
                return;
            }

            foreach (var child in node.Children)
                ComputeLayout(child, depth + 1);

            double firstX = positions[node.Children.First()].X;
            double lastX = positions[node.Children.Last()].X;
            positions[node] = new Point((firstX + lastX) / 2.0, y);
        }

        ComputeLayout(root, 0);

        double maxX = positions.Values.Select(p => p.X).DefaultIfEmpty(400).Max();
        double maxY = positions.Values.Select(p => p.Y).DefaultIfEmpty(300).Max();
        canvas.Width = Math.Max(600, maxX + 90);
        canvas.Height = Math.Max(380, maxY + 70);

        // 1. Desenăm muchiile (liniile dintre părinte și copii)
        foreach (var (node, pt) in positions)
        {
            if (node.IsTerminal || !IsChildrenVisible(node)) continue;
            foreach (var child in node.Children)
            {
                if (!positions.TryGetValue(child, out var childPt)) continue;
                var line = new Line
                {
                    X1 = pt.X,
                    Y1 = pt.Y + 14,
                    X2 = childPt.X,
                    Y2 = childPt.Y - 14,
                    Stroke = new SolidColorBrush(Color.FromRgb(140, 146, 158)),
                    StrokeThickness = 1.5
                };
                canvas.Children.Add(line);
            }
        }

        // 2. Desenăm nodurile
        foreach (var (node, pt) in positions)
        {
            bool isNonTerminal = node.Symbol is "E" or "T" or "F";
            var box = new Border
            {
                MinWidth = 46,
                Height = 28,
                Padding = new Thickness(8, 2, 8, 2),
                CornerRadius = new CornerRadius(6),
                Background = isNonTerminal ? new SolidColorBrush(Color.FromRgb(232, 238, 252)) : new SolidColorBrush(Color.FromRgb(227, 244, 234)),
                BorderBrush = isNonTerminal ? new SolidColorBrush(Color.FromRgb(47, 91, 211)) : new SolidColorBrush(Color.FromRgb(31, 122, 76)),
                BorderThickness = new Thickness(1.5),
                Child = new TextBlock
                {
                    Text = node.Symbol,
                    FontWeight = FontWeights.Bold,
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = new SolidColorBrush(Color.FromRgb(29, 31, 35))
                }
            };

            box.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(box, pt.X - box.DesiredSize.Width / 2);
            Canvas.SetTop(box, pt.Y - 14);
            canvas.Children.Add(box);

            // Afișăm valoarea intermediară calculată lângă nod
            if (showValues && node.EvaluatedValue.HasValue && (isNonTerminal || node.Children.Count == 2))
            {
                var valBadge = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(253, 241, 220)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(154, 91, 0)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(4, 0, 4, 0),
                    Child = new TextBlock
                    {
                        Text = $"={node.EvaluatedValue.Value}",
                        FontSize = 10.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(154, 91, 0))
                    }
                };
                valBadge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(valBadge, pt.X + box.DesiredSize.Width / 2 + 3);
                Canvas.SetTop(valBadge, pt.Y - 10);
                canvas.Children.Add(valBadge);
            }
        }
    }

    // =========================================================================
    // 3. CONTROALE PAS CU PAS PENTRU DERIVARE ȘI ARBORE
    // =========================================================================
    private void BtnFirstStep_Click(object sender, RoutedEventArgs e)
    {
        if (_derivationSteps.Count == 0) return;
        _visibleStepCount = 0;
        SyncStepUI();
    }

    private void BtnPrevStep_Click(object sender, RoutedEventArgs e)
    {
        if (_derivationSteps.Count == 0) return;
        _visibleStepCount = Math.Max(0, _visibleStepCount - 1);
        SyncStepUI();
    }

    private void BtnNextStep_Click(object sender, RoutedEventArgs e)
    {
        if (_derivationSteps.Count == 0) return;
        _visibleStepCount = Math.Min(_derivationSteps.Count, _visibleStepCount + 1);
        SyncStepUI();
    }

    private void BtnAllSteps_Click(object sender, RoutedEventArgs e)
    {
        if (_derivationSteps.Count == 0) return;
        _visibleStepCount = _derivationSteps.Count;
        SyncStepUI();
    }

    private void GridDerivation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridDerivation.SelectedIndex >= 0)
        {
            _visibleStepCount = GridDerivation.SelectedIndex + 1;
            UpdateStepStatusText();
            RedrawMainTree();
        }
    }

    private void SyncStepUI()
    {
        int rowIdx = Math.Clamp(_visibleStepCount - 1, 0, _derivationSteps.Count - 1);
        GridDerivation.SelectedIndex = rowIdx;
        GridDerivation.ScrollIntoView(GridDerivation.SelectedItem);
        UpdateStepStatusText();
        RedrawMainTree();
    }

    private void UpdateStepStatusText()
    {
        if (_derivationSteps.Count == 0) return;
        if (_visibleStepCount >= _derivationSteps.Count)
            TxtStepStatus.Text = $"Arbore complet ({_derivationSteps.Count} pași de derivare).";
        else
            TxtStepStatus.Text = $"Pasul {_visibleStepCount} din {_derivationSteps.Count}";
    }

    // =========================================================================
    // 4. TAB 2: MODUL GRAMATICĂ AMBIGUĂ
    // =========================================================================
    private void BtnGenerateAmbiguous_Click(object sender, RoutedEventArgs e) => GenerateAmbiguousView();

    private void BtnPresetAmbig_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string expr)
        {
            TxtAmbiguousExpr.Text = expr;
            GenerateAmbiguousView();
        }
    }

    private void GenerateAmbiguousView()
    {
        AmbiguousTreesPanel.Children.Clear();
        try
        {
            var trees = Evaluator.GenerateAmbiguousTrees(TxtAmbiguousExpr.Text);
            var distinctResults = trees.Select(t => t.Value).Distinct().ToList();
            TxtAmbiguousSummary.Text = $"{trees.Count} arbori de derivare distincți · Valori obținute: {string.Join(", ", distinctResults)}";

            int idx = 1;
            foreach (var (tree, val, form) in trees)
            {
                var miniCanvas = new Canvas { Background = Brushes.White };
                DrawTreeOnCanvas(miniCanvas, tree, true, null);

                var card = new Border
                {
                    BorderBrush = new SolidColorBrush(Color.FromRgb(220, 223, 228)),
                    BorderThickness = new Thickness(1.5),
                    CornerRadius = new CornerRadius(8),
                    Background = Brushes.White,
                    Margin = new Thickness(0, 0, 14, 14),
                    Padding = new Thickness(10),
                    Child = new StackPanel
                    {
                        Children =
                        {
                            new TextBlock
                            {
                                Text = $"Arbore #{idx++}: {form} = {val}",
                                FontWeight = FontWeights.Bold,
                                FontSize = 14,
                                Foreground = new SolidColorBrush(Color.FromRgb(47, 91, 211)),
                                Margin = new Thickness(0, 0, 0, 8)
                            },
                            miniCanvas
                        }
                    }
                };
                AmbiguousTreesPanel.Children.Add(card);
            }
        }
        catch (Exception ex)
        {
            TxtAmbiguousSummary.Text = $"Eroare: {ex.Message}";
        }
    }

    // =========================================================================
    // 5. TAB 3: CALCULATORUL DE BUZUNAR CU ISTORIC
    // =========================================================================
    private void BtnCalcKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Content is string txt)
        {
            TxtCalcDisplay.Text += txt;
        }
    }

    private void BtnCalcBackspace_Click(object sender, RoutedEventArgs e)
    {
        if (TxtCalcDisplay.Text.Length > 0)
            TxtCalcDisplay.Text = TxtCalcDisplay.Text[..^1];
    }

    private void BtnCalcClear_Click(object sender, RoutedEventArgs e)
    {
        TxtCalcDisplay.Text = "";
        TxtCalcResult.Text = "= 0";
    }

    private void BtnCalcEquals_Click(object sender, RoutedEventArgs e)
    {
        string expr = TxtCalcDisplay.Text;
        try
        {
            var tree = Parser.Parse(expr);
            decimal res = Evaluator.Evaluate(tree);
            TxtCalcResult.Foreground = new SolidColorBrush(Color.FromRgb(95, 208, 154));
            TxtCalcResult.Text = $"= {res}";
            LstCalcHistory.Items.Insert(0, $"{expr} = {res}");
        }
        catch (ParseError err)
        {
            TxtCalcResult.Foreground = new SolidColorBrush(Color.FromRgb(255, 138, 128));
            TxtCalcResult.Text = $"Eroare (poz. {err.Position}): {err.Message}";
        }
    }

    private void LstCalcHistory_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstCalcHistory.SelectedItem is string item)
        {
            string exprPart = item.Split(" = ")[0];
            TxtCalcDisplay.Text = exprPart;
            BtnCalcEquals_Click(sender, e);
        }
    }

    private void BtnShowHowCalculated_Click(object sender, RoutedEventArgs e)
    {
        TxtExpression.Text = TxtCalcDisplay.Text;
        ChkShowValues.IsChecked = true;
        AnalyzeCurrentExpression();
        MainTabs.SelectedIndex = 0; // Comută pe primul Tab cu arborele
    }
}