namespace BuisnessLogic.BooleanLogic;

public sealed record FormulaPreset(string Name, string Formula, string Description);
public static class BooleanPresets
{
    public static IReadOnlyList<FormulaPreset> Formulas { get; } = new[]
    {
        new FormulaPreset("ТЗ: импликация", "(p | q) -> r", "Если p или q, то r."),
        new FormulaPreset("Ночник: автовключение", "p & q", "p — движение; q — освещённость ниже 30 (ЛР-1)."),
        new FormulaPreset("Ночник: проверка контракта", "(p & q) = r", "p — движение; q — темно; r — ночник включён. Проверяем соответствие состояния правилу ЛР-1."),
        new FormulaPreset("Ночник: продолжение анализа датчика", "p & q", "p — j < n; q — текущий инвариант выполнен (условие проверки шага ЛР-3, не замена тела цикла)."),
        new FormulaPreset("Ночник: выключение", "!p | !q", "Отрицание условия автовключения: движение отсутствует или достаточно света.")
    };
    public const string EquivalentFirst = "(p & q) | (p & !q)";
    public const string EquivalentSecond = "p";
    public const string NightlightFirst = "p & q";
    public const string NightlightSecond = "!(!p | !q)";
}
