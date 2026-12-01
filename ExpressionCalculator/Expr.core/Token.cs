namespace Expr.Core;

public enum TokenKind
{
    Number,
    Plus,
    Minus,
    Star,
    Slash,
    LParen,
    RParen,
    End
}

public record Token(TokenKind Kind, string Text, int Position)
{
    public string KindRo => Kind switch
    {
        TokenKind.Number => "NUMĂR",
        TokenKind.Plus => "PLUS",
        TokenKind.Minus => "MINUS",
        TokenKind.Star => "ORI",
        TokenKind.Slash => "ÎMPĂRȚIT",
        TokenKind.LParen => "PAR_DESCHISĂ",
        TokenKind.RParen => "PAR_ÎNCHISĂ",
        TokenKind.End => "SFÂRȘIT",
        _ => Kind.ToString()
    };

    public override string ToString() => $"{KindRo} («{Text}», poz. {Position})";
}