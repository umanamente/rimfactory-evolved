using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests
{
    public class FuzzySearchTests
    {
        [Theory]
        [InlineData("steel", "steel", 0.0)]
        [InlineData("steel", "steeel", 0.0)]
        [InlineData("steeel", "steel", 0.0)]
        [InlineData("steel", "Steel", 0.2)]
        [InlineData("steel", "stxeal", 0.2)]
        [InlineData("steel", "cloth", 1.0)]
        public void NormalizedStrengthReturnsCurrentEditScore(string source, string target, double expected)
        {
            Assert.Equal(expected, source.NormalizedFuzzyStrength(target), precision: 10);
        }

        [Fact]
        public void OneSubstitutionInFourLettersIsAtTheStrongCutoff()
        {
            Assert.Equal(FuzzySearch.Strength.Strong, "rice".NormalizedFuzzyStrength("rise"));
        }

        [Theory]
        [InlineData("", "")]
        [InlineData("", "steel")]
        [InlineData("steel", "")]
        public void NormalizedStrengthIsUndefinedWhenEitherStringIsEmpty(string source, string target)
        {
            Assert.True(double.IsNaN(source.NormalizedFuzzyStrength(target)));
        }

        [Theory]
        [InlineData("abcd", "bcda", 0.5)]
        [InlineData("steel", "steeel", 1.0 / 6.0)]
        [InlineData("", "steel", 1.0)]
        public void RawStrengthUsesTheDistanceUpperBound(string source, string target, double expected)
        {
            Assert.Equal(expected, source.FuzzyStrength(target), precision: 10);
        }

        [Fact]
        public void RawStrengthIsUndefinedForIdenticalStrings()
        {
            Assert.True(double.IsNaN("steel".FuzzyStrength("steel")));
        }

        [Theory]
        [InlineData("abcd", "bcda", 0.5, 0.5)]
        [InlineData("Пар", "пар", 1d / 3, 1.0)]
        [InlineData("😀", "😁", 0.5, 1.0)]
        [InlineData("木材", "硬木材", 0.0, 1d / 3)]
        public void BothScoresUseUtf16AndAreSymmetric(string left, string right, double normal, double raw)
        {
            Assert.Equal(normal, left.NormalizedFuzzyStrength(right), 10);
            Assert.Equal(normal, right.NormalizedFuzzyStrength(left), 10);
            Assert.Equal(raw, left.FuzzyStrength(right), 10);
            Assert.Equal(raw, right.FuzzyStrength(left), 10);
        }

        [Fact]
        public void FilterAgreesWithFullScoresOnAllShortBinaryStrings()
        {
            for (int i = 1; i < 128; ++i)
            for (int j = 1; j < 128; ++j)
            {
                var a = System.Convert.ToString(i, 2)[1..];
                var b = System.Convert.ToString(j, 2)[1..];
                Assert.Equal(a.NormalizedFuzzyStrength(b) < FuzzySearch.Strength.Strong, FuzzySearch.StrongMatch(a, b));
            }
        }

        [Theory]
        [InlineData("rice", "rise")]
        [InlineData("stone", "stony")]
        [InlineData("stainless steel", "stl")]
        [InlineData("стальная дверь", "ствр")]
        [InlineData("древесина", "дерево")]
        [InlineData("原料鋼鐵板", "鋼板")]
        [InlineData("⚙🛠🔧", "🛠⚙")]
        [InlineData("aaaaa", "aaaabbbb")]
        public void FilterPreservesStrictBoundaryAndUtf16(string left, string right)
        {
            bool expected = left.NormalizedFuzzyStrength(right) < FuzzySearch.Strength.Strong;
            Assert.Equal(expected, FuzzySearch.StrongMatch(left, right));
            Assert.Equal(expected, FuzzySearch.StrongMatch(right, left));
        }

        [Fact]
        public void LongRowsAndNullInputsPreserveTheSearchContract()
        {
            Assert.Equal(1.0, new string('c', 300).NormalizedFuzzyStrength(new string('d', 490)));
            Assert.True(double.IsNaN("".FuzzyStrength("")));
            Assert.Throws<System.NullReferenceException>(() => "x".FuzzyStrength(null));
            Assert.Throws<System.NullReferenceException>(() => FuzzySearch.NormalizedFuzzyStrength(null, "x"));
        }
    }
}
