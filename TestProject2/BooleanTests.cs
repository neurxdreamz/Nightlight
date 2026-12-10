using System.Numerics;
using BuisnessLogic.BooleanLogic;
using Xunit;

namespace Nightlight.Tests;

public class BooleanLogicTests
{
    private readonly BooleanLogicEngine engine = new();

    // ==================== Лексер, парсер и синтаксические ошибки ====================

    [Fact]
    public void LexerAndParser_HandleAliasesPrecedenceAndSyntaxPosition()
    {
        var ex = new BooleanSyntaxException("Ошибка", 4);
        Assert.Equal(4, ex.Position);
        Assert.Equal("Ошибка (позиция 5)", ex.Message);

        Assert.True(engine.Compare("!p & q | r", "¬p ∧ q ∨ r").Equivalent);
        Assert.True(engine.Compare("!p & q | r", "not p and q or r").Equivalent);

        Assert.Throws<ArgumentNullException>(() => BooleanLexer.Tokenize(null!));
        Assert.Throws<FormatException>(() => BooleanLexer.Tokenize(new string('p', 4097)));
        Assert.Throws<FormatException>(() => BooleanLexer.Tokenize(string.Join(" | ", Enumerable.Repeat("p", 260))));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("p &", 3)]
    [InlineData("(p", 0)]
    [InlineData("p)", 1)]
    [InlineData("()", 1)]
    [InlineData("p q", 2)]
    [InlineData("p !q", 2)]
    [InlineData("p $ q", 2)]
    [InlineData("p - q", 2)]
    public void InvalidFormulas_ThrowSyntaxExceptionWithPosition(string formula, int expectedPosition)
    {
        var ex = Assert.Throws<BooleanSyntaxException>(() => engine.AnalyzeFormula(formula));

        Assert.Equal(expectedPosition, ex.Position);
    }

    // ==================== Переписывание и вычисление ====================

    [Fact]
    public void Rewriter_ConvertsToBasisAndGuardsAgainstExplosion()
    {
        const string formula = "(p ^ q) = (p -> r)";
        var basis = BooleanRewriter.Rewrite(BooleanParser.Parse(BooleanLexer.Tokenize(formula)));

        Assert.DoesNotContain(basis, t => t.Kind is TokenKind.Xor or TokenKind.Implies or TokenKind.Equivalent);
        Assert.True(engine.Compare(formula, BooleanRewriter.ToInfix(basis)).Equivalent);

        var hugeXor = string.Join(" ^ ", Enumerable.Range(0, 12).Select(i => $"p{i}"));
        var hugeRpn = BooleanParser.Parse(BooleanLexer.Tokenize(hugeXor));
        Assert.Throws<FormatException>(() => BooleanRewriter.Rewrite(hugeRpn));
    }

    [Fact]
    public void Evaluator_RejectsNonBasisInvalidRpnAndMissingVariable()
    {
        var nonBasis = BooleanParser.Parse(BooleanLexer.Tokenize("p -> q"));
        var basis = BooleanRewriter.Rewrite(BooleanParser.Parse(BooleanLexer.Tokenize("p & q")));
        var values = new Dictionary<string, bool> { ["p"] = true };

        Assert.Throws<FormatException>(() => BooleanEvaluator.Evaluate(nonBasis, new Dictionary<string, bool> { ["p"] = true, ["q"] = false }));
        Assert.Throws<FormatException>(() => BooleanEvaluator.Evaluate(Array.Empty<BooleanToken>(), values));
        Assert.Throws<KeyNotFoundException>(() => BooleanEvaluator.Evaluate(basis, values));
    }

    // ==================== Таблицы истинности и нормальные формы ====================

    [Fact]
    public void TruthTableBuilder_ValidatesVariablesAndNumberBounds()
    {
        Assert.Equal(new[] { "p", "q", "r", "x4" }, TruthTableBuilder.DefaultVariables(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => TruthTableBuilder.DefaultVariables(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => TruthTableBuilder.DefaultVariables(11));

        Assert.Throws<FormatException>(() => TruthTableBuilder.ValidateVariables(new[] { "p", "p" }));
        Assert.Throws<FormatException>(() => TruthTableBuilder.ValidateVariables(new[] { "and" }));
        Assert.Throws<FormatException>(() => TruthTableBuilder.FromNumber(2, -1));
        Assert.Throws<FormatException>(() => TruthTableBuilder.FromNumber(2, 16));
        Assert.Throws<FormatException>(() => TruthTableBuilder.FromNumber(2, 5, new[] { "p" }));
    }

    [Fact]
    public void NormalForms_HandleConstantsAndZeroVariables()
    {
        var zero = NormalFormBuilder.Build(TruthTableBuilder.FromNumber(0, 0));
        var one = NormalFormBuilder.Build(TruthTableBuilder.FromNumber(0, 1));

        Assert.Equal("0", zero.Dnf);
        Assert.Equal("0", zero.Cnf);
        Assert.Equal("1", one.Dnf);
        Assert.Equal("1", one.Cnf);

        Assert.Equal("0", engine.AnalyzeFormula("0").Forms.Dnf);
        Assert.Equal("1", engine.AnalyzeFormula("1").Forms.Cnf);
        Assert.Equal("0", NormalFormBuilder.Build(TruthTableBuilder.FromNumber(2, 0)).Dnf);
        Assert.Equal("1", NormalFormBuilder.Build(TruthTableBuilder.FromNumber(2, 15)).Cnf);
    }

    // ==================== Движок, сравнение и пресеты ====================

    [Theory]
    [InlineData("p & q", 8)]
    [InlineData("p | q", 14)]
    [InlineData("p ^ q", 6)]
    [InlineData("p -> q", 11)]
    [InlineData("p = q", 9)]
    [InlineData("(p | q) -> r", 171)]
    [InlineData("not not p", 2)]
    [InlineData("p or q and r", 248)]
    public void Engine_AnalyzeFormula_ComputesExpectedNumber(string formula, int number) =>
        Assert.Equal(new BigInteger(number), engine.AnalyzeFormula(formula).Table.Number);

    [Fact]
    public void Engine_AnalyzeFormula_ProducesFullArtifacts()
    {
        var result = engine.AnalyzeFormula("p -> q");

        Assert.Equal("1011", result.BinaryNumber);
        Assert.Equal("p -> q", result.Tokens);
        Assert.Equal("p q ->", result.Rpn);
        Assert.Equal("p ! q |", result.BasisRpn);
        Assert.Equal("(!p | q)", result.BasisFormula);
    }

    [Fact]
    public void Engine_AnalyzeNumber_ComputesTableFormsAndBigNumbers()
    {
        var r = engine.AnalyzeNumber(3, 11);

        Assert.Equal("00001011", r.BinaryNumber);
        Assert.Equal(new[] { 0, 1, 3 }, r.Table.Rows.Where(x => x.Result).Select(x => x.Index));
        Assert.Equal(9, r.Forms.DnfLiterals);
        Assert.Equal(15, r.Forms.CnfLiterals);

        var big = BigInteger.One << 255;
        Assert.Equal(big, engine.AnalyzeNumber(8, big).Table.Number);
    }

    [Fact]
    public void Engine_Compare_HandlesAssociativityMissingVarsAndMixedInputs()
    {
        Assert.True(engine.Compare("p -> q -> r", "p -> (q -> r)").Equivalent);
        Assert.True(engine.Compare("(p & q) | (p & !q)", "p").Equivalent);
        Assert.True(engine.Compare(FunctionInput.ByNumber(2, 8), FunctionInput.ByFormula("p & q")).Equivalent);

        var reordered = FunctionInput.ByNumber(2, 10, new[] { "q", "p" });
        Assert.True(engine.Compare(reordered, FunctionInput.ByFormula("p")).Equivalent);
    }

    [Fact]
    public void Engine_Compare_ReturnsFirstCounterexample()
    {
        var r = engine.Compare("p | q", "p & q");

        Assert.False(r.Equivalent);
        Assert.Equal(1, r.Counterexample!.Index);
        Assert.True(r.Counterexample.First);
        Assert.False(r.Counterexample.Second);
    }

    [Fact]
    public void Engine_RejectsMoreThanTenVariables()
    {
        var elevenInFormula = string.Join(" & ", Enumerable.Range(1, 11).Select(i => $"x{i}"));
        var six = Enumerable.Range(0, 6).Select(i => $"a{i}").ToArray();
        var five = Enumerable.Range(0, 5).Select(i => $"b{i}").ToArray();

        Assert.Throws<FormatException>(() => engine.AnalyzeFormula(elevenInFormula));
        Assert.Throws<FormatException>(() => BooleanFunctionComparer.Compare(six, _ => true, five, _ => true));
    }

    [Fact]
    public void Presets_AllFormulasValidAndPairsEquivalent()
    {
        foreach (var preset in BooleanPresets.Formulas)
            Assert.NotEmpty(engine.AnalyzeFormula(preset.Formula).Table.Rows);

        Assert.True(engine.Compare(BooleanPresets.EquivalentFirst, BooleanPresets.EquivalentSecond).Equivalent);
        Assert.True(engine.Compare(BooleanPresets.NightlightFirst, BooleanPresets.NightlightSecond).Equivalent);
    }

    [Fact]
    public void Engine_AllThreeVariableFunctionsMatchDnfAndCnf()
    {
        for (int i = 0; i < 256; i++)
        {
            var r = engine.AnalyzeNumber(3, i);

            Assert.True(engine.Compare(r.Table, engine.AnalyzeFormula(r.Forms.Dnf).Table).Equivalent);
            Assert.True(engine.Compare(r.Table, engine.AnalyzeFormula(r.Forms.Cnf).Table).Equivalent);
        }
    }
}