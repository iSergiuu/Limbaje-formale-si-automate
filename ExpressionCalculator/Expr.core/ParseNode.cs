namespace Expr.Core;

public class ParseNode
{
    public string Symbol { get; set; }
    public Token? Token { get; set; }
    public List<ParseNode> Children { get; set; } = new();
    public decimal? EvaluatedValue { get; set; }

    public bool IsTerminal => Children.Count == 0;

    public ParseNode(string symbol, Token? token = null)
    {
        Symbol = symbol;
        Token = token;
    }

    public ParseNode(string symbol, params ParseNode[] children)
    {
        Symbol = symbol;
        Children.AddRange(children);
    }

    // Regula aplicată în acest nod (ex: "E → E + T" sau "F → n (2)")
    public string GetRuleDescription()
    {
        if (IsTerminal) return string.Empty;
        if (Symbol == "F" && Children.Count == 1 && Children[0].Token?.Kind == TokenKind.Number)
            return $"F → n ({Children[0].Token!.Text})";

        string rhs = string.Join(" ", Children.Select(c => c.Token?.Kind == TokenKind.Number ? "n" : c.Symbol));
        return $"{Symbol} → {rhs}";
    }

    // Transformă arborele de derivare complet în Arbore Sintactic Abstract (AST) compact (SN-06)
    public ParseNode ToAst()
    {
        if (IsTerminal)
            return new ParseNode(Symbol, Token) { EvaluatedValue = EvaluatedValue };

        // Nod cu un singur copil (ex: E -> T sau T -> F): sărim peste el
        if (Children.Count == 1)
            return Children[0].ToAst();

        // Paranteze: F -> ( E ) -> păstrăm direct interiorul E
        if (Children.Count == 3 && Children[0].Symbol == "(" && Children[2].Symbol == ")")
            return Children[1].ToAst();

        // Operație binară: E -> E + T sau T -> T * F -> operatorul devine rădăcină!
        if (Children.Count == 3)
        {
            var leftAst = Children[0].ToAst();
            var opNode = Children[1];
            var rightAst = Children[2].ToAst();
            return new ParseNode(opNode.Symbol, leftAst, rightAst)
            {
                Token = opNode.Token,
                EvaluatedValue = EvaluatedValue
            };
        }

        return this;
    }
}