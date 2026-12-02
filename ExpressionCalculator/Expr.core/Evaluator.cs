namespace Expr.Core;

public record EvalStep(ParseNode Node, decimal Value, string Description);

public static class Evaluator
{
    public static decimal Evaluate(ParseNode root, List<EvalStep>? stepsOut = null)
    {
        if (root.IsTerminal)
        {
            if (root.Token?.Kind == TokenKind.Number)
            {
                decimal val = decimal.Parse(root.Symbol);
                root.EvaluatedValue = val;
                return val;
            }
            return 0m;
        }

        if (root.Children.Count == 1)
        {
            decimal val = Evaluate(root.Children[0], stepsOut);
            root.EvaluatedValue = val;
            if (root.Symbol == "F" && root.Children[0].Token?.Kind == TokenKind.Number)
                stepsOut?.Add(new EvalStep(root, val, $"F = {val}"));
            return val;
        }

        if (root.Children.Count == 3 && root.Children[0].Symbol == "(" && root.Children[2].Symbol == ")")
        {
            decimal val = Evaluate(root.Children[1], stepsOut);
            root.EvaluatedValue = val;
            stepsOut?.Add(new EvalStep(root, val, $"({val}) = {val}"));
            return val;
        }

        if (root.Children.Count == 3)
        {
            decimal left = Evaluate(root.Children[0], stepsOut);
            string op = root.Children[1].Symbol;
            decimal right = Evaluate(root.Children[2], stepsOut);

            decimal result = ComputeBinary(left, op, right, root.Children[1].Token?.Position ?? 1);
            root.EvaluatedValue = result;
            stepsOut?.Add(new EvalStep(root, result, $"{left} {op} {right} = {result}"));
            return result;
        }

        if (root.Children.Count == 2)
        {
            decimal left = Evaluate(root.Children[0], stepsOut);
            decimal right = Evaluate(root.Children[1], stepsOut);
            decimal result = ComputeBinary(left, root.Symbol, right, root.Token?.Position ?? 1);
            root.EvaluatedValue = result;
            stepsOut?.Add(new EvalStep(root, result, $"{left} {root.Symbol} {right} = {result}"));
            return result;
        }

        throw new InvalidOperationException("Structură de nod necunoscută la evaluare.");
    }

    private static decimal ComputeBinary(decimal left, string op, decimal right, int pos)
    {
        try
        {
            return op switch
            {
                "+" => checked(left + right),
                "-" => checked(left - right),
                "*" => checked(left * right),
                "/" => right == 0 ? throw new ParseError("Împărțire la zero", pos) : checked(left / right),
                _ => throw new ParseError($"Operator necunoscut «{op}»", pos)
            };
        }
        catch (OverflowException)
        {
            throw new ParseError("Depășire numerică (rezultatul este prea mare).", pos);
        }
    }

    public static List<(ParseNode Tree, decimal Value, string BracketedForm)> GenerateAmbiguousTrees(string expression)
    {
        var tokens = Lexer.Tokenize(expression)
            .Where(t => t.Kind != TokenKind.End)
            .ToList();

        if (tokens.Any(t => t.Kind is TokenKind.LParen or TokenKind.RParen))
            throw new ParseError("Modul ambiguu folosește gramatica fără paranteze (E → E op E | n).", 1);

        var opCount = tokens.Count(t => t.Kind is TokenKind.Plus or TokenKind.Minus or TokenKind.Star or TokenKind.Slash);
        if (opCount > 4)
            throw new ParseError("Pentru modul ambiguu sunt permiși cel mult 4 operatori.", 1);

        var rawTrees = BuildAmbiguousRecursive(tokens, 0, tokens.Count - 1);
        var results = new List<(ParseNode, decimal, string)>();

        foreach (var (tree, form) in rawTrees)
        {
            decimal val = Evaluate(tree);
            results.Add((tree, val, form));
        }

        return results;
    }

    private static List<(ParseNode Node, string Form)> BuildAmbiguousRecursive(List<Token> tokens, int start, int end)
    {
        var list = new List<(ParseNode, string)>();

        if (start == end)
        {
            var tok = tokens[start];
            if (tok.Kind != TokenKind.Number)
                throw new ParseError($"Poziția {tok.Position}: aștept un număr.", tok.Position);

            var leaf = new ParseNode(tok.Text, tok);
            var eNode = new ParseNode("E", leaf);
            list.Add((eNode, tok.Text));
            return list;
        }

        for (int i = start + 1; i <= end - 1; i += 2)
        {
            var opTok = tokens[i];
            var leftResults = BuildAmbiguousRecursive(tokens, start, i - 1);
            var rightResults = BuildAmbiguousRecursive(tokens, i + 1, end);

            foreach (var l in leftResults)
            {
                foreach (var r in rightResults)
                {
                    var opLeaf = new ParseNode(opTok.Text, opTok);
                    var parent = new ParseNode("E", CloneTree(l.Node), opLeaf, CloneTree(r.Node));
                    string form = $"({l.Form} {opTok.Text} {r.Form})";
                    list.Add((parent, form));
                }
            }
        }

        return list;
    }

    private static ParseNode CloneTree(ParseNode n)
    {
        var copy = new ParseNode(n.Symbol, n.Token);
        foreach (var c in n.Children)
            copy.Children.Add(CloneTree(c));
        return copy;
    }
}