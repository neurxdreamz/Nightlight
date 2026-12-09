using System;
using System.Linq;
using Xunit;
using BuisnessLogic;

namespace Nightlight.Tests
{
    /// <summary>
    /// Тесты для ЛР-3: инварианты, вариант-функции, тотальная корректность.
    /// Покрывают LoopEvaluator, LoopExecutor и LoopVerifier.
    /// </summary>
    public class LoopTests
    {
        #region 1. ТЕСТЫ ВЫЧИСЛИТЕЛЯ (LoopEvaluator)

        [Theory]
        [InlineData(new[] { 1, 2, 3 }, 0, 0)]
        [InlineData(new[] { 1, 2, 3 }, 1, 1)]
        [InlineData(new[] { 1, 2, 3 }, 2, 3)]
        [InlineData(new[] { 1, 2, 3 }, 3, 6)]
        [InlineData(new int[0], 0, 0)]
        public void PrefixSum_ReturnsCorrectSum(int[] a, int j, long expected)
        {
            Assert.Equal(expected, LoopEvaluator.PrefixSum(a, j));
        }

        [Theory]
        [InlineData(new[] { 1, 5, 3, 7 }, 4, 3, 2)] // 5 и 7 > 3
        [InlineData(new[] { 1, 5, 3, 7 }, 2, 3, 1)]
        [InlineData(new[] { 1, 5, 3, 7 }, 0, 3, 0)]
        [InlineData(new[] { 5, 5, 5 }, 3, 4, 3)]
        public void CountGreater_ReturnsCorrectCount(int[] a, int j, int t, int expected)
        {
            Assert.Equal(expected, LoopEvaluator.CountGreater(a, j, t));
        }

        [Fact]
        public void PrefixMax_EmptyPrefix_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LoopEvaluator.PrefixMax(new[] { 1, 2 }, 0));
        }

        [Theory]
        [InlineData(new[] { 1, 5, 3 }, 1, 1)]
        [InlineData(new[] { 1, 5, 3 }, 2, 5)]
        [InlineData(new[] { 1, 5, 3 }, 3, 5)]
        [InlineData(new[] { 7 }, 1, 7)]
        public void PrefixMax_ReturnsCorrectMax(int[] a, int j, int expected)
        {
            Assert.Equal(expected, LoopEvaluator.PrefixMax(a, j));
        }

        [Fact]
        public void InvHolds_PrefixSum_TrueOnValidState()
        {
            Assert.True(LoopEvaluator.InvHolds(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 2, 3, 0));
        }

        [Fact]
        public void InvHolds_PrefixSum_FalseOnBadRes()
        {
            Assert.False(LoopEvaluator.InvHolds(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 2, 99, 0));
        }

        [Fact]
        public void InvHolds_PrefixSum_FalseWhenJOutOfRange()
        {
            Assert.False(LoopEvaluator.InvHolds(LoopMode.PrefixSum, new[] { 1, 2 }, 5, 0, 0));
            Assert.False(LoopEvaluator.InvHolds(LoopMode.PrefixSum, new[] { 1, 2 }, -1, 0, 0));
        }

        [Fact]
        public void InvHolds_CountGreater_TrueOnValidState()
        {
            Assert.True(LoopEvaluator.InvHolds(LoopMode.CountGreaterThanT, new[] { 1, 5, 3, 7 }, 4, 2, 3));
        }

        [Fact]
        public void InvHolds_PrefixMax_TrueOnValidState()
        {
            Assert.True(LoopEvaluator.InvHolds(LoopMode.PrefixMax, new[] { 4, 1, 9 }, 2, 4, 0));
        }

        [Fact]
        public void InvHolds_PrefixMax_FalseWhenJZero()
        {
            // У пустого префикса максимума нет
            Assert.False(LoopEvaluator.InvHolds(LoopMode.PrefixMax, new[] { 4, 1, 9 }, 0, 0, 0));
        }

        [Fact]
        public void PostHolds_OnlyWhenJEqualsLength()
        {
            Assert.False(LoopEvaluator.PostHolds(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 2, 3, 0));
            Assert.True(LoopEvaluator.PostHolds(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 3, 6, 0));
        }

        [Fact]
        public void GuardHolds_TrueWhileJLessThanLength()
        {
            Assert.True(LoopEvaluator.GuardHolds(LoopMode.PrefixSum, new[] { 1, 2 }, 0));
            Assert.True(LoopEvaluator.GuardHolds(LoopMode.PrefixSum, new[] { 1, 2 }, 1));
            Assert.False(LoopEvaluator.GuardHolds(LoopMode.PrefixSum, new[] { 1, 2 }, 2));
        }

        [Fact]
        public void VariantValue_DecreasesByOne()
        {
            Assert.Equal(3, LoopEvaluator.VariantValue(3, 0));
            Assert.Equal(0, LoopEvaluator.VariantValue(3, 3));
        }

        [Theory]
        [InlineData(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0)]
        [InlineData(LoopMode.PrefixSum, new int[0], 0)]
        [InlineData(LoopMode.CountGreaterThanT, new[] { 1, 5, 3, 7 }, 3)]
        [InlineData(LoopMode.PrefixMax, new[] { 4, 1, 9, 2 }, 0)]
        [InlineData(LoopMode.PrefixMax, new[] { 7 }, 0)]
        public void RunToCompletion_PostHolds(LoopMode mode, int[] a, int threshold)
        {
            var run = LoopEvaluator.RunToCompletion(mode, a, threshold);
            Assert.True(run.ok, "Post должен выполняться после завершения цикла");
        }

        [Fact]
        public void RunToCompletion_PrefixSum_CorrectResult()
        {
            var run = LoopEvaluator.RunToCompletion(LoopMode.PrefixSum, new[] { 1, 2, 3, 4 }, 0);
            Assert.Equal(4, run.j);
            Assert.Equal(10, run.res);
            Assert.True(run.ok);
        }

        [Fact]
        public void RunToCompletion_VariantLog_StrictlyDecreases()
        {
            var run = LoopEvaluator.RunToCompletion(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);

            foreach (var line in run.log)
            {
                if (line.StartsWith("j="))
                {
                    Assert.Contains("t<t_prev=True", line);
                    Assert.Contains("t>=0=True", line);
                }
            }
        }

        [Fact]
        public void RunToCompletion_InvAfterEachStep_AllTrue()
        {
            var run = LoopEvaluator.RunToCompletion(LoopMode.CountGreaterThanT, new[] { 1, 5, 3, 7 }, 3);
            Assert.All(run.invAfterEachStep, x => Assert.True(x));
        }

        [Fact]
        public void RunToCompletion_PrefixMax_EmptyArray_ReturnsFalse()
        {
            var run = LoopEvaluator.RunToCompletion(LoopMode.PrefixMax, new int[0], 0);
            Assert.False(run.ok);
        }

        #endregion

        #region 2. ТЕСТЫ ИСПОЛНИТЕЛЯ (LoopExecutor)

        [Fact]
        public void PrefixSum_Init_JEqualsZero_ResEqualsZero()
        {
            var ex = new LoopExecutor(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);
            Assert.Equal(0, ex.J);
            Assert.Equal(0, ex.Res);
            Assert.False(ex.IsFinished);
        }

        [Fact]
        public void PrefixSum_Step_IncrementsJAndRes()
        {
            var ex = new LoopExecutor(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);
            var st = ex.Step();

            Assert.Equal(1, ex.J);
            Assert.Equal(1, ex.Res);
            Assert.True(st.InvAfterHolds);
            Assert.Equal(2, st.VariantT); // n-j = 3-1
            Assert.Equal(0, st.ChangedIndex);
        }

        [Fact]
        public void PrefixSum_RunToEnd_PostHolds()
        {
            var ex = new LoopExecutor(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);
            while (!ex.IsFinished) ex.Step();

            Assert.Equal(6, ex.Res);
            Assert.Equal(3, ex.J);
        }

        [Fact]
        public void PrefixSum_InvBefore_TrueAtStart()
        {
            var ex = new LoopExecutor(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);
            Assert.True(ex.InvBefore());
        }

        [Fact]
        public void CountGreater_Step_CountsCorrectly()
        {
            var ex = new LoopExecutor(LoopMode.CountGreaterThanT, new[] { 1, 5, 3, 7 }, 3);

            ex.Step(); // a[0]=1 не > 3
            Assert.Equal(0, ex.Res);

            ex.Step(); // a[1]=5 > 3
            Assert.Equal(1, ex.Res);

            ex.Step(); // a[2]=3 не > 3
            Assert.Equal(1, ex.Res);

            ex.Step(); // a[3]=7 > 3
            Assert.Equal(2, ex.Res);
        }

        [Fact]
        public void PrefixMax_InitJEqualsOne_ResEqualsA0()
        {
            var ex = new LoopExecutor(LoopMode.PrefixMax, new[] { 5, 1, 9 }, 0);
            Assert.Equal(1, ex.J);
            Assert.Equal(5, ex.Res);
        }

        [Fact]
        public void PrefixMax_Step_UpdatesMax()
        {
            var ex = new LoopExecutor(LoopMode.PrefixMax, new[] { 5, 1, 9 }, 0);
            ex.Step(); // a[1]=1 < 5, res остаётся 5
            Assert.Equal(5, ex.Res);
            ex.Step(); // a[2]=9 > 5, res=9
            Assert.Equal(9, ex.Res);
        }

        [Fact]
        public void EmptyArray_PrefixSum_IsFinishedImmediately()
        {
            var ex = new LoopExecutor(LoopMode.PrefixSum, Array.Empty<int>(), 0);
            var st = ex.Step();
            Assert.True(st.IsFinished);
            Assert.True(st.PostHolds);
        }

        [Fact]
        public void EmptyArray_PrefixMax_IsFinishedImmediately()
        {
            var ex = new LoopExecutor(LoopMode.PrefixMax, Array.Empty<int>(), 0);
            Assert.True(ex.IsFinished);
        }

        [Fact]
        public void Step_AfterFinish_DoesNotChangeState()
        {
            var ex = new LoopExecutor(LoopMode.PrefixSum, new[] { 1 }, 0);
            ex.Step(); // завершает цикл
            Assert.True(ex.IsFinished);

            int jBefore = ex.J, resBefore = ex.Res;
            var st = ex.Step(); // повторный вызов
            Assert.Equal(jBefore, ex.J);
            Assert.Equal(resBefore, ex.Res);
            Assert.True(st.IsFinished);
        }

        #endregion

        #region 3. ТЕСТЫ ПРОВЕРЩИКА (LoopVerifier)

        private readonly LoopVerifier _v = new();

        [Theory]
        [InlineData(LoopMode.PrefixSum)]
        [InlineData(LoopMode.CountGreaterThanT)]
        [InlineData(LoopMode.PrefixMax)]
        public void Verify_ReturnsFourConditions(LoopMode mode)
        {
            var r = _v.Verify(mode, new[] { 1, 2, 3 }, 2);
            Assert.True(r.IsSuccess);
            Assert.Equal(4, r.Conditions.Count);
            Assert.Contains(r.Conditions, c => c.Name == "Инициализация");
            Assert.Contains(r.Conditions, c => c.Name == "Сохранение");
            Assert.Contains(r.Conditions, c => c.Name == "Выход");
            Assert.Contains(r.Conditions, c => c.Name == "Завершение");
        }

        [Fact]
        public void Verify_PrefixSum_WpBodyNotEmpty()
        {
            var r = _v.Verify(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);
            Assert.False(string.IsNullOrWhiteSpace(r.WpBodyInv));
            Assert.NotEmpty(r.WpTrace);
        }

        [Fact]
        public void Verify_PrefixSum_PostHoldsAfterRun()
        {
            var r = _v.Verify(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);
            var post = r.Conditions.First(c => c.Name == "Выход");
            Assert.True(post.IsSatisfied);
        }

        [Theory]
        [InlineData(LoopMode.PrefixSum, new[] { 1, 2, 3 })]
        [InlineData(LoopMode.CountGreaterThanT, new[] { 1, 5, 3, 7 })]
        [InlineData(LoopMode.PrefixMax, new[] { 4, 1, 9, 2 })]
        public void Verify_VariantLog_DecreasesStrictly(LoopMode mode, int[] a)
        {
            var r = _v.Verify(mode, a, 3);

            foreach (var line in r.VariantLog.Where(l => l.StartsWith("j=")))
            {
                Assert.Contains("t<t_prev=True", line);
                Assert.Contains("t>=0=True", line);
            }
        }

        [Fact]
        public void Verify_EmptyArray_NoCrash()
        {
            var r = _v.Verify(LoopMode.PrefixSum, Array.Empty<int>(), 0);
            Assert.True(r.IsSuccess);
        }

        [Fact]
        public void Verify_EmptyArray_PrefixMax_LogReportsProblem()
        {
            var r = _v.Verify(LoopMode.PrefixMax, Array.Empty<int>(), 0);
            Assert.True(r.IsSuccess);
            Assert.Contains(r.VariantLog, l => l.Contains("PrefixMax не определён"));
        }

        [Fact]
        public void Verify_AllConditions_HaveFormulasAndHumanText()
        {
            var r = _v.Verify(LoopMode.PrefixSum, new[] { 1, 2, 3 }, 0);
            foreach (var c in r.Conditions)
            {
                Assert.False(string.IsNullOrWhiteSpace(c.Formula), $"{c.Name}: формула пустая");
                Assert.False(string.IsNullOrWhiteSpace(c.Human), $"{c.Name}: текст пустой");
            }
        }

        [Fact]
        public void Verify_Describe_ReturnsAllFields()
        {
            var d = _v.Describe(LoopMode.PrefixSum);
            Assert.False(string.IsNullOrWhiteSpace(d.pre));
            Assert.False(string.IsNullOrWhiteSpace(d.inv));
            Assert.False(string.IsNullOrWhiteSpace(d.post));
            Assert.False(string.IsNullOrWhiteSpace(d.guard));
            Assert.False(string.IsNullOrWhiteSpace(d.variant));
            Assert.False(string.IsNullOrWhiteSpace(d.body));
        }

        #endregion
    }
}