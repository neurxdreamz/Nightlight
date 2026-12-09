namespace BuisnessLogic.BooleanLogic;

public enum TokenKind { Variable, Zero, One, Not, And, Or, Xor, Implies, Equivalent, Left, Right, End }
public sealed record BooleanToken(TokenKind Kind, string Text, int Position);
public sealed class BooleanSyntaxException(string message, int position)
    : FormatException($"{message} (позиция {position + 1})")
{
    public int Position { get; } = position;
}
