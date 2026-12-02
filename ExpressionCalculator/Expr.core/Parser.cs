namespace Expr.Core;

public class Parser
{
    private readonly List<Token> _tokens;
    private int _index = 0;

    private Token Current => _tokens[_index];

    public Parser(List<Token> tokens)
    {
        _tokens = tokens;
    }

    public static ParseNode Parse(string expression)
    {
        var tokens = Lexer.Tokenize(expression);
        var parser = new Parser(tokens);
        return parser.ParseRoot();
    }

    public ParseNode ParseRoot()
    {
        var root = ParseE();
        if (Current.Kind != TokenKind.End)
        {
            if (Current.Kind == TokenKind.RParen)
                throw new ParseError($"Poziția {Current.Position}: paranteză închisă «)» fără pereche deschisă", Current.Position);

            throw new ParseError($"Poziția {Current.Position}: aștept un operator, am găsit «{Current.Text}»", Current.Position);
        }
        return root;
    }

    public ParseNode ParseE()
    {
        var tNode = ParseT();
        var eNode = new ParseNode("E", tNode);

        while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
        {
            var opToken = Consume();
            var opNode = new ParseNode(opToken.Text, opToken);
            var rightT = ParseT();
            eNode = new ParseNode("E", eNode, opNode, rightT);
        }

        return eNode;
    }

    public ParseNode ParseT()
    {
        var fNode = ParseF();
        var tNode = new ParseNode("T", fNode);

        while (Current.Kind is TokenKind.Star or TokenKind.Slash)
        {
            var opToken = Consume();
            var opNode = new ParseNode(opToken.Text, opToken);
            var rightF = ParseF();
            tNode = new ParseNode("T", tNode, opNode, rightF);
        }

        return tNode;
    }

    public ParseNode ParseF()
    {
        if (Current.Kind == TokenKind.Number)
        {
            var numToken = Consume();
            var leaf = new ParseNode(numToken.Text, numToken);
            return new ParseNode("F", leaf);
        }

        if (Current.Kind == TokenKind.LParen)
        {
            var openToken = Consume();
            var openLeaf = new ParseNode("(", openToken);
            var innerE = ParseE();

            if (Current.Kind != TokenKind.RParen)
            {
                throw new ParseError($"Lipsește «)» pentru paranteza deschisă la poziția {openToken.Position}", openToken.Position);
            }

            var closeToken = Consume();
            var closeLeaf = new ParseNode(")", closeToken);
            return new ParseNode("F", openLeaf, innerE, closeLeaf);
        }

        if (Current.Kind == TokenKind.End)
        {
            throw new ParseError("La sfârșitul expresiei: aștept un număr sau «(»", Current.Position);
        }

        throw new ParseError($"Poziția {Current.Position}: aștept un număr sau «(», am găsit «{Current.Text}»", Current.Position);
    }

    private Token Consume() => _tokens[_index++];
}