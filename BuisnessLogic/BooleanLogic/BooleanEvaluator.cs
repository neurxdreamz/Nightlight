namespace BuisnessLogic.BooleanLogic;

public static class BooleanEvaluator
{
    // Вычисляем только базисную ОПЗ. В стек помещаются значения операндов.
    public static bool Evaluate(IReadOnlyList<BooleanToken> rpn, IReadOnlyDictionary<string,bool> values)
    {
        var stack = new Stack<bool>();
        foreach (var token in rpn)
        {
            switch (token.Kind)
            {
                case TokenKind.Variable: stack.Push(values[token.Text]); break;
                case TokenKind.Zero: stack.Push(false); break;
                case TokenKind.One: stack.Push(true); break;
                case TokenKind.Not: stack.Push(!stack.Pop()); break;
                case TokenKind.And: { bool b = stack.Pop(), a = stack.Pop(); stack.Push(a && b); break; }
                case TokenKind.Or: { bool b = stack.Pop(), a = stack.Pop(); stack.Push(a || b); break; }
                default: throw new FormatException("ОПЗ должна содержать только базисные операции.");
            }
        }
        if (stack.Count != 1) throw new FormatException("Некорректная ОПЗ.");
        return stack.Pop();
    }
}
