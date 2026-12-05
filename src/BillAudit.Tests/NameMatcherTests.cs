using BillAudit.Domain;
using BillAudit.Services;
using Xunit;

namespace BillAudit.Tests;

/// <summary>名称同一性判定尺度专项测试。</summary>
public class NameMatcherTests
{
    [Theory]
    [InlineData("华东钢铁贸易有限公司", "华东钢铁贸易有限公司")]
    [InlineData("壳牌(中国)能源有限公司", "壳牌（中国） 能源有限公司")]
    public void ExactOrNormalized_Match(string expected, string actual)
    {
        var m = NameMatcher.Match(expected, actual);
        Assert.True(m is LinkMatch.Exact or LinkMatch.Normalized);
    }

    [Fact]
    public void TraditionalChinese_NormalizesToSimplified()
    {
        Assert.Equal(LinkMatch.Normalized,
            NameMatcher.Match("华东钢铁贸易有限公司", "華東鋼鐵貿易有限公司"));
    }

    [Theory]
    [InlineData("江南造船配套有限责任公司", "江南造船配套有限公司")]
    [InlineData("岭南电子科技股份有限公司", "岭南电子科技股份公司")]
    public void CompanySuffixDifferences_AreEquivalent(string a, string b)
    {
        Assert.Equal(LinkMatch.SuffixEquivalent, NameMatcher.Match(a, b));
    }

    [Fact]
    public void DifferentCoreName_WithSuffixSwap_IsMismatch()
    {
        // 字号不同，即便后缀互换也不得认定同一。
        Assert.Equal(LinkMatch.Mismatch,
            NameMatcher.Match("江南造船配套有限公司", "岭南造船配套有限责任公司"));
    }

    [Fact]
    public void OneCharacterTypo_NeedsEvidence()
    {
        Assert.Equal(LinkMatch.FuzzyNeedsEvidence,
            NameMatcher.Match("岭南电子科技股份有限公司", "岭南电子科枝股份有限公司"));
    }

    [Fact]
    public void PersonAndCompany_NeverFuzzyMatched()
    {
        Assert.Equal(LinkMatch.Mismatch, NameMatcher.Match("王建国", "王建军公司"));
        Assert.Equal(LinkMatch.FuzzyNeedsEvidence, NameMatcher.Match("王建国", "王建军"));
    }

    [Fact]
    public void MultipleCharacterDifferences_AreMismatch()
    {
        Assert.Equal(LinkMatch.Mismatch,
            NameMatcher.Match("蜀道物流集团有限公司", "顺风物流有限公司"));
    }

    [Fact]
    public void Levenshtein_BasicCases()
    {
        Assert.Equal(0, NameMatcher.Levenshtein("abc", "abc"));
        Assert.Equal(1, NameMatcher.Levenshtein("abc", "abd"));
        Assert.Equal(3, NameMatcher.Levenshtein("abc", "xyz"));
    }
}
