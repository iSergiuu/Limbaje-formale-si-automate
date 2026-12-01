namespace Expr.Core;

public static class Lexer
{
    public static List<Token> Tokenize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ParseError("Introduceți o expresie", 1);

        var tokens = new List<Token>();
        int i = 0;

        while (i < input.Length)
        {
            char c = input[i];
            int pos = i + 1;

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (char.IsDigit(c))
            {
                int start = i;
                while (i < input.Length && char.IsDigit(input[i]))
                    i++;

                string numText = input[start..i];
                if (!decimal.TryParse(numText, out _))
                    throw new ParseError($"Numărul «{numText}» de la poziția {pos} este prea mare (depășire).", pos);

                tokens.Add(new Token(TokenKind.Number, numText, pos));
                continue;
            }

            switch (c)
            {
                case '+': tokens.Add(new Token(TokenKind.Plus, "+", pos)); break;
                case '-': tokens.Add(new Token(TokenKind.Minus, "-", pos)); break;
                case '*': tokens.Add(new Token(TokenKind.Star, "*", pos)); break;
                case '/': tokens.Add(new Token(TokenKind.Slash, "/", pos)); break;
                case '(': tokens.Add(new Token(TokenKind.LParen, "(", pos)); break;
                case ')': tokens.Add(new Token(TokenKind.RParen, ")", pos)); break;
                default:
                    throw new ParseError($"Caracter necunoscut «{c}» la poziția {pos}", pos);
            }

            i++;
        }

        tokens.Add(new Token(TokenKind.End, "EOF", input.Length + 1));
        return tokens;
    }
}