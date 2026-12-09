using BuisnessLogic.BooleanLogic;
using Xunit;

namespace Nightlight.Tests;

public class BooleanTests
{
    private static bool Eval(string formula, Dictionary<string, bool>? values = null)
    {
        var tokens = BooleanLexer.Tokenize(formula);
        var rpn = BooleanParser.Parse(tokens);
        var basis = BooleanRewriter.Rewrite(rpn);
        return BooleanEvaluator.Evaluate(basis, values ?? new Dictionary<string, bool>());
    }

    // ==================== BooleanToken / BooleanSyntaxException ====================

    [Fact]
    public void SyntaxException_FormatsOneBasedPosition()
    {
        var ex = new BooleanSyntaxException("Ошибка", 4);

        Assert.Equal(4, ex.Position);
        Assert.Equal("Ошибка (позиция 5)", ex.Message);
        Assert.IsAssignableFrom<FormatException>(ex);
    }

    // ==================== BooleanLexer ====================

    [Fact]
    public void Lexer_TokenizesOperatorsKeywordsAndPositions()
    {
        var tokens = BooleanLexer.Tokenize("NOT _x1 AND true -> false");

        Assert.Equal(
            new[]
            {
                new BooleanToken(TokenKind.Not, "NOT", 0),
                new BooleanToken(TokenKind.Variable, "_x1", 4),
                new BooleanToken(TokenKind.And, "AND", 8),
                new BooleanToken(TokenKind.One, "true", 12),
                new BooleanToken(TokenKind.Implies, "->", 17),
                new BooleanToken(TokenKind.Zero, "false", 20),
                new BooleanToken(TokenKind.End, "", 25)
            },
            tokens);
    }

    [Theory]
    [InlineData("!", TokenKind.Not)]
    [InlineData("¬", TokenKind.Not)]
    [InlineData("not", TokenKind.Not)]
    [InlineData("&", TokenKind.And)]
    [InlineData("∧", TokenKind.And)]
    [InlineData("and", TokenKind.And)]
    [InlineData("|", TokenKind.Or)]
    [InlineData("∨", TokenKind.Or)]
    [InlineData("or", TokenKind.Or)]
    [InlineData("^", TokenKind.Xor)]
    [InlineData("⊕", TokenKind.Xor)]
    [InlineData("->", TokenKind.Implies)]
    [InlineData("→", TokenKind.Implies)]
    [InlineData("=", TokenKind.Equivalent)]
    [InlineData("↔", TokenKind.Equivalent)]
    [InlineData("≡", TokenKind.Equivalent)]
    [InlineData("0", TokenKind.Zero)]
    [InlineData("1", TokenKind.One)]
    [InlineData("False", TokenKind.Zero)]
    [InlineData("True", TokenKind.One)]
    public void Lexer_RecognizesAliases(string lexeme, TokenKind expectedKind)
    {
        var tokens = BooleanLexer.Tokenize(lexeme);

        Assert.Equal(2, tokens.Count);
        Assert.Equal(expectedKind, tokens[0].Kind);
        Assert.Equal(TokenKind.End, tokens[1].Kind);
    }

    [Fact]
    public void Lexer_ThrowsOnNullFormula() =>
        Assert.Throws<ArgumentNullException>(() => BooleanLexer.Tokenize(null!));

    [Fact]
    public void Lexer_ThrowsWhenFormulaExceedsMaxLength()
    {
        var tooLong = new string('p', 4097);

        Assert.Throws<FormatException>(() => BooleanLexer.Tokenize(tooLong));
    }

    [Fact]
    public void Lexer_ThrowsWhenTokenCountExceeds512()
    {
        var formula = string.Join(" | ", Enumerable.Repeat("p", 260)); // 519 лексем

        Assert.Throws<FormatException>(() => BooleanLexer.Tokenize(formula));
    }

    [Theory]
    [InlineData("p $ q", 2)]
    [InlineData("p - q", 2)]
    [InlineData("-", 0)]
    public void Lexer_ThrowsSyntaxExceptionOnInvalidSymbol(string formula, int expectedPosition)
    {
        var ex = Assert.Throws<BooleanSyntaxException>(() => BooleanLexer.Tokenize(formula));

        Assert.Equal(expectedPosition, ex.Position);
    }

    // ==================== BooleanParser ====================

    [Fact]
    public void Parser_RespectsOperatorPrecedence()
    {
        var rpn = BooleanParser.Parse(BooleanLexer.Tokenize("!p & q ^ r | s -> t = u"));
        var kinds = rpn.Select(t => t.Kind).ToArray();

        Assert.Equal(
            new[]
            {
                TokenKind.Variable, TokenKind.Not,
                TokenKind.Variable, TokenKind.And,
                TokenKind.Variable, TokenKind.Xor,
                TokenKind.Variable, TokenKind.Or,
                TokenKind.Variable, TokenKind.Implies,
                TokenKind.Variable, TokenKind.Equivalent
            },
            kinds);
    }

    [Fact]
    public void Parser_ImplicationIsRightAssociative()
    {
        var implicitOrder = BooleanParser.Parse(BooleanLexer.Tokenize("p -> q -> r"));
        var explicitRight = BooleanParser.Parse(BooleanLexer.Tokenize("p -> (q -> r)"));
        var explicitLeft = BooleanParser.Parse(BooleanLexer.Tokenize("(p -> q) -> r"));

        Assert.Equal(
            explicitRight.Select(t => t.Kind),
            implicitOrder.Select(t => t.Kind));
        Assert.NotEqual(
            explicitLeft.Select(t => t.Kind),
            implicitOrder.Select(t => t.Kind));
    }

    [Fact]
    public void Parser_SupportsDoubleNegation()
    {
        var rpn = BooleanParser.Parse(BooleanLexer.Tokenize("not not p"));

        Assert.Equal(
            new[] { TokenKind.Variable, TokenKind.Not, TokenKind.Not },
            rpn.Select(t => t.Kind));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("p &", 3)]
    [InlineData("p q", 2)]
    [InlineData("p (q)", 2)]
    [InlineData("p !q", 2)]
    [InlineData("()", 1)]
    [InlineData("p)", 1)]
    [InlineData("(p", 0)]
    [InlineData("& p", 0)]
    public void Parser_ThrowsSyntaxExceptionWithPosition(string formula, int expectedPosition)
    {
        var tokens = BooleanLexer.Tokenize(formula);

        var ex = Assert.Throws<BooleanSyntaxException>(() => BooleanParser.Parse(tokens));

        Assert.Equal(expectedPosition, ex.Position);
    }

    [Fact]
    public void Parser_ThrowsFormatExceptionOnIncompleteTokensWithoutEnd()
    {
        var tokens = new[] { new BooleanToken(TokenKind.Not, "!", 0) };

        Assert.Throws<FormatException>(() => BooleanParser.Parse(tokens));
    }

    // ==================== BooleanRewriter ====================

    [Theory]
    [InlineData("p -> q", "(!p | q)")]
    [InlineData("p ^ q", "((p & !q) | (!p & q))")]
    [InlineData("p = q", "((p & q) | (!p & !q))")]
    [InlineData("not p", "!p")]
    [InlineData("true & false", "(1 & 0)")]
    public void Rewriter_ConvertsExtendedOperatorsToBasisAndInfix(string formula, string expectedInfix)
    {
        var rpn = BooleanParser.Parse(BooleanLexer.Tokenize(formula));
        var basis = BooleanRewriter.Rewrite(rpn);

        Assert.DoesNotContain(basis, t => t.Kind is TokenKind.Xor or TokenKind.Implies or TokenKind.Equivalent);
        Assert.Equal(expectedInfix, BooleanRewriter.ToInfix(basis));
    }

    [Fact]
    public void Rewriter_ThrowsOnInvalidRpn()
    {
        var empty = Array.Empty<BooleanToken>();
        var extraOperands = new[]
        {
            new BooleanToken(TokenKind.Variable, "p", 0),
            new BooleanToken(TokenKind.Variable, "q", 2)
        };

        Assert.Throws<FormatException>(() => BooleanRewriter.Rewrite(empty));
        Assert.Throws<FormatException>(() => BooleanRewriter.Rewrite(extraOperands));
    }

    [Fact]
    public void Rewriter_ThrowsOnUnknownOperatorToken()
    {
        var badRpn = new[]
        {
            new BooleanToken(TokenKind.Variable, "p", 0),
            new BooleanToken(TokenKind.Variable, "q", 2),
            new BooleanToken(TokenKind.Left, "(", 4)
        };

        Assert.Throws<FormatException>(() => BooleanRewriter.Rewrite(badRpn));
    }

    [Fact]
    public void Rewriter_ThrowsWhenExpandedFormulaExceeds8192Tokens()
    {
        var formula = string.Join(" ^ ", Enumerable.Range(0, 13).Select(i => $"p{i}"));
        var rpn = BooleanParser.Parse(BooleanLexer.Tokenize(formula));

        Assert.Throws<FormatException>(() => BooleanRewriter.Rewrite(rpn));
    }

    // ==================== BooleanEvaluator и сквозной конвейер ====================

    [Theory]
    [InlineData("0", false)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("true", true)]
    [InlineData("!0", true)]
    [InlineData("not true", false)]
    public void Evaluator_HandlesConstants(string formula, bool expected) =>
        Assert.Equal(expected, Eval(formula));

    [Theory]
    [InlineData("p & q", false, false, false)]
    [InlineData("p & q", false, true, false)]
    [InlineData("p & q", true, false, false)]
    [InlineData("p & q", true, true, true)]
    [InlineData("p | q", false, false, false)]
    [InlineData("p | q", false, true, true)]
    [InlineData("p | q", true, false, true)]
    [InlineData("p | q", true, true, true)]
    [InlineData("p ^ q", false, false, false)]
    [InlineData("p ^ q", false, true, true)]
    [InlineData("p ^ q", true, false, true)]
    [InlineData("p ^ q", true, true, false)]
    [InlineData("p -> q", false, false, true)]
    [InlineData("p -> q", false, true, true)]
    [InlineData("p -> q", true, false, false)]
    [InlineData("p -> q", true, true, true)]
    [InlineData("p = q", false, false, true)]
    [InlineData("p = q", false, true, false)]
    [InlineData("p = q", true, false, false)]
    [InlineData("p = q", true, true, true)]
    public void Pipeline_EvaluatesTruthTablesForBinaryOperators(string formula, bool p, bool q, bool expected)
    {
        var values = new Dictionary<string, bool> { ["p"] = p, ["q"] = q };

        Assert.Equal(expected, Eval(formula, values));
    }

    [Fact]
    public void Pipeline_DeMorganLawsHoldForAllAssignments()
    {
        foreach (bool p in new[] { false, true })
            foreach (bool q in new[] { false, true })
            {
                var values = new Dictionary<string, bool> { ["p"] = p, ["q"] = q };

                Assert.Equal(Eval("!(p & q)", values), Eval("!p | !q", values));
                Assert.Equal(Eval("!(p | q)", values), Eval("!p & !q", values));
            }
    }

    [Fact]
    public void Pipeline_RewrittenInfixPreservesTruthTable()
    {
        const string original = "(p ^ q) = (p -> r)";
        var basis = BooleanRewriter.Rewrite(BooleanParser.Parse(BooleanLexer.Tokenize(original)));
        var rewritten = BooleanRewriter.ToInfix(basis);

        foreach (bool p in new[] { false, true })
            foreach (bool q in new[] { false, true })
                foreach (bool r in new[] { false, true })
                {
                    var values = new Dictionary<string, bool> { ["p"] = p, ["q"] = q, ["r"] = r };

                    Assert.Equal(Eval(original, values), Eval(rewritten, values));
                }
    }

    [Fact]
    public void Pipeline_UnicodeAndKeywordsMatchAscii()
    {
        foreach (bool p in new[] { false, true })
            foreach (bool q in new[] { false, true })
                foreach (bool r in new[] { false, true })
                {
                    var values = new Dictionary<string, bool> { ["p"] = p, ["q"] = q, ["r"] = r };
                    bool ascii = Eval("!p & q | r", values);

                    Assert.Equal(ascii, Eval("¬p ∧ q ∨ r", values));
                    Assert.Equal(ascii, Eval("not p and q or r", values));
                }
    }

    [Fact]
    public void Evaluator_ThrowsOnNonBasisOperator()
    {
        var rpn = BooleanParser.Parse(BooleanLexer.Tokenize("p -> q"));
        var values = new Dictionary<string, bool> { ["p"] = true, ["q"] = false };

        Assert.Throws<FormatException>(() => BooleanEvaluator.Evaluate(rpn, values));
    }

    [Fact]
    public void Evaluator_ThrowsOnInvalidRpn()
    {
        var values = new Dictionary<string, bool> { ["p"] = true, ["q"] = false };
        var extraOperands = new[]
        {
            new BooleanToken(TokenKind.Variable, "p", 0),
            new BooleanToken(TokenKind.Variable, "q", 2)
        };

        Assert.Throws<FormatException>(() => BooleanEvaluator.Evaluate(Array.Empty<BooleanToken>(), values));
        Assert.Throws<FormatException>(() => BooleanEvaluator.Evaluate(extraOperands, values));
    }

    [Fact]
    public void Evaluator_ThrowsWhenVariableValueIsMissing()
    {
        var basis = BooleanRewriter.Rewrite(BooleanParser.Parse(BooleanLexer.Tokenize("p & q")));
        var values = new Dictionary<string, bool> { ["p"] = true };

        Assert.Throws<KeyNotFoundException>(() => BooleanEvaluator.Evaluate(basis, values));
    }
}