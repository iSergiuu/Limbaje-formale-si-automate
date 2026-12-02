using Expr.Core;
using Xunit;

namespace Expr.Tests;

public class ExpressionTests
{
    [Theory]
    [InlineData("2 + 3 * 4", 14)]
    [InlineData("(2 + 3) * 4", 20)]
    [InlineData("8 - 3 - 2", 3)]
    [InlineData("100 / 10 / 5", 2)]
    [InlineData("2 * (3 + 4) * 5", 70)]
    [InlineData("((7))", 7)]
    [InlineData("42", 42)]
    public void ValidExpressions_ShouldEvaluateCorrectly(string expr, decimal expected)
    {
        var tree = Parser.Parse(expr);
        decimal actual = Evaluator.Evaluate(tree);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("2 +", "aștept un număr sau «(»")]
    [InlineData("(2 + 3", "Lipsește «)»")]
    [InlineData("2 3", "aștept un operator")]
    [InlineData("2 $ 3", "Caracter necunoscut «$» la poziția 3")]
    [InlineData(") 2", "aștept un număr sau «(»")]
    [InlineData("", "Introduceți o expresie")]
    public void InvalidExpressions_ShouldThrowExpectedParseError(string expr, string expectedSubstring)
    {
        var ex = Assert.Throws<ParseError>(() => Parser.Parse(expr));
        Assert.Contains(expectedSubstring, ex.Message);
    }

    [Fact]
    public void DivisionByZero_ShouldThrowClearMessage()
    {
        var tree = Parser.Parse("5 / 0");
        var ex = Assert.Throws<ParseError>(() => Evaluator.Evaluate(tree));
        Assert.Contains("Împărțire la zero", ex.Message);
    }

    [Fact]
    public void LeftmostDerivation_For_2_Plus_3_Mul_4_ShouldHave9Steps()
    {
        var tree = Parser.Parse("2 + 3 * 4");
        var steps = DerivationBuilder.BuildLeftmostDerivation(tree);

        Assert.Equal(9, steps.Count);
        Assert.Equal("E → E + T", steps[0].RuleApplied);
        Assert.Equal("2 + 3 * 4", steps[^1].SententialForm);
    }

    [Theory]
    [InlineData("2 + 3 * 4", 2)]
    [InlineData("1 - 2 - 3", 2)]
    [InlineData("1 + 2 + 3 + 4", 5)]
    [InlineData("1 * 2 + 3 * 4", 5)]
    public void AmbiguousGrammar_ShouldGenerateExpectedTreeCount(string expr, int expectedTreeCount)
    {
        var trees = Evaluator.GenerateAmbiguousTrees(expr);
        Assert.Equal(expectedTreeCount, trees.Count);
    }
}