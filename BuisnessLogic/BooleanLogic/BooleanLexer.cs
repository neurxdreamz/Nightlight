namespace BuisnessLogic.BooleanLogic;

// Лексический анализ: позиции сохраняются для диагностики ошибок.
public static class BooleanLexer
{
    public static IReadOnlyList<BooleanToken> Tokenize(string formula)
    {
        ArgumentNullException.ThrowIfNull(formula);
        if (formula.Length > 4096) throw new FormatException("Формула слишком длинная (максимум 4096 символов).");
        var result = new List<BooleanToken>();
        for (int i = 0; i < formula.Length;)
        {
            int start = i; char c = formula[i++];
            if (char.IsWhiteSpace(c)) continue;
            TokenKind kind;
            if (char.IsLetter(c) || c == '_')
            {
                while (i < formula.Length && (char.IsLetterOrDigit(formula[i]) || formula[i] == '_')) i++;
                string word = formula[start..i];
                kind = word.ToLowerInvariant() switch { "not" => TokenKind.Not, "and" => TokenKind.And, "or" => TokenKind.Or, "true" => TokenKind.One, "false" => TokenKind.Zero, _ => TokenKind.Variable };
            }
            else if (c == '-' && i < formula.Length && formula[i] == '>') { i++; kind = TokenKind.Implies; }
            else kind = c switch
            {
                '0' => TokenKind.Zero, '1' => TokenKind.One, '!' or '¬' => TokenKind.Not,
                '&' or '∧' => TokenKind.And, '|' or '∨' => TokenKind.Or, '^' or '⊕' => TokenKind.Xor,
                '→' => TokenKind.Implies, '=' or '↔' or '≡' => TokenKind.Equivalent,
                '(' => TokenKind.Left, ')' => TokenKind.Right,
                _ => throw new BooleanSyntaxException($"Недопустимый символ '{c}'", start)
            };
            result.Add(new(kind, formula[start..i], start));
            if (result.Count > 512) throw new FormatException("Слишком много лексем (максимум 512).");
        }
        result.Add(new(TokenKind.End, "", formula.Length));
        return result;
    }
}
