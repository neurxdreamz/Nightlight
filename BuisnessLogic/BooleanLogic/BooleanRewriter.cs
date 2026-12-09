namespace BuisnessLogic.BooleanLogic;

// Переписываем расширенные операторы в базис !, &, | на уровне дерева.
// Дерево разделяет подвыражения; размер развёрнутой ОПЗ ограничен.
public static class BooleanRewriter
{
    private sealed record Node(BooleanToken Token, Node? Left = null, Node? Right = null);
    private static Node Op(TokenKind kind, string text, Node a, Node? b = null) => new(new(kind, text, 0), a, b);
    private static Node Not(Node a) => Op(TokenKind.Not, "!", a);
    private static Node And(Node a, Node b) => Op(TokenKind.And, "&", a, b);
    private static Node Or(Node a, Node b) => Op(TokenKind.Or, "|", a, b);
    public static IReadOnlyList<BooleanToken> Rewrite(IReadOnlyList<BooleanToken> rpn)
    {
        var stack = new Stack<Node>();
        foreach (var token in rpn)
        {
            if (token.Kind is TokenKind.Variable or TokenKind.Zero or TokenKind.One) stack.Push(new(token));
            else if (token.Kind == TokenKind.Not) stack.Push(Not(stack.Pop()));
            else
            {
                var b = stack.Pop(); var a = stack.Pop();
                stack.Push(token.Kind switch
                {
                    TokenKind.And => And(a,b), TokenKind.Or => Or(a,b), TokenKind.Implies => Or(Not(a),b),
                    TokenKind.Xor => Or(And(a,Not(b)),And(Not(a),b)),
                    TokenKind.Equivalent => Or(And(a,b),And(Not(a),Not(b))),
                    _ => throw new FormatException("Неизвестный оператор.")
                });
            }
        }
        if (stack.Count != 1) throw new FormatException("Некорректная ОПЗ.");
        var result = new List<BooleanToken>();
        void Emit(Node n)
        {
            if (n.Left != null) Emit(n.Left);
            if (n.Right != null) Emit(n.Right);
            if (result.Count >= 8192) throw new FormatException("Развёртывание формулы слишком велико. Упростите выражение.");
            result.Add(n.Token);
        }
        Emit(stack.Pop()); return result;
    }
    public static string ToInfix(IReadOnlyList<BooleanToken> rpn)
    {
        var stack = new Stack<string>();
        foreach (var t in rpn)
        {
            if (t.Kind is TokenKind.Variable or TokenKind.Zero or TokenKind.One) stack.Push(t.Kind == TokenKind.Zero ? "0" : t.Kind == TokenKind.One ? "1" : t.Text);
            else if (t.Kind == TokenKind.Not) stack.Push("!" + stack.Pop());
            else { string b = stack.Pop(), a = stack.Pop(); stack.Push($"({a} {t.Text} {b})"); }
        }
        return stack.Pop();
    }
}
