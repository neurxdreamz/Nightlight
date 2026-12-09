namespace BuisnessLogic.BooleanLogic;

// Алгоритм сортировочной станции: инфиксная запись -> ОПЗ.
public static class BooleanParser
{
    private static int Priority(TokenKind kind) => kind switch
    {
        TokenKind.Not => 6, TokenKind.And => 5, TokenKind.Xor => 4,
        TokenKind.Or => 3, TokenKind.Implies => 2, TokenKind.Equivalent => 1, _ => 0
    };
    public static IReadOnlyList<BooleanToken> Parse(IReadOnlyList<BooleanToken> tokens)
    {
        var output = new List<BooleanToken>(); var operators = new Stack<BooleanToken>();
        bool needOperand = true;
        foreach (var token in tokens)
        {
            if (token.Kind == TokenKind.End)
            {
                if (needOperand) throw new BooleanSyntaxException("Ожидается операнд", token.Position);
                break;
            }
            if (token.Kind is TokenKind.Variable or TokenKind.Zero or TokenKind.One)
            {
                if (!needOperand) throw new BooleanSyntaxException("Между операндами нужен оператор", token.Position);
                output.Add(token); needOperand = false;
            }
            else if (token.Kind == TokenKind.Left)
            {
                if (!needOperand) throw new BooleanSyntaxException("Перед скобкой нужен оператор", token.Position);
                operators.Push(token);
            }
            else if (token.Kind == TokenKind.Right)
            {
                if (needOperand) throw new BooleanSyntaxException("Перед ')' ожидается операнд", token.Position);
                while (operators.Count > 0 && operators.Peek().Kind != TokenKind.Left) output.Add(operators.Pop());
                if (operators.Count == 0) throw new BooleanSyntaxException("Лишняя закрывающая скобка", token.Position);
                operators.Pop();
            }
            else if (token.Kind == TokenKind.Not)
            {
                if (!needOperand) throw new BooleanSyntaxException("Перед отрицанием нужен бинарный оператор", token.Position);
                operators.Push(token);
            }
            else
            {
                if (needOperand) throw new BooleanSyntaxException("Перед оператором ожидается операнд", token.Position);
                bool right = token.Kind == TokenKind.Implies;
                while (operators.Count > 0 && operators.Peek().Kind != TokenKind.Left &&
                    (Priority(operators.Peek().Kind) > Priority(token.Kind) || (!right && Priority(operators.Peek().Kind) == Priority(token.Kind))))
                    output.Add(operators.Pop());
                operators.Push(token); needOperand = true;
            }
        }
        if (needOperand) throw new FormatException("Незавершённая формула.");
        while (operators.Count > 0)
        {
            var token = operators.Pop();
            if (token.Kind == TokenKind.Left) throw new BooleanSyntaxException("Не закрыта скобка", token.Position);
            output.Add(token);
        }
        return output;
    }
}
