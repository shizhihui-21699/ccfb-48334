using BillAudit.Domain;
using BillAudit.Samples;
using BillAudit.Services;
using Xunit;

namespace BillAudit.Tests;

/// <summary>36 张内置票样的预期结论回归测试。</summary>
public class SampleCatalogTests
{
    private readonly BillEndorsementAuditor _auditor = new();

    public static IEnumerable<object[]> SampleData =>
        SampleCatalog.All().Select(s => new object[] { s.Id, s });

    [Theory]
    [MemberData(nameof(SampleData))]
    public void Sample_MatchesExpectedConclusion(string id, SampleBill sample)
    {
        Assert.Equal(id, sample.Id);
        var report = _auditor.Audit(sample.Request);

        Assert.Equal(sample.ExpectedCanClaim, report.CanClaimBillRights);
        Assert.Equal(sample.ExpectedCapacity, report.Capacity);
        Assert.Equal(sample.ExpectedContinuity, report.Continuity);
        Assert.Equal(sample.ExpectedRecourseCount, report.RecourseParties.Count);
        Assert.Equal(sample.ExpectedBlockerCount, report.BlockerCount);
    }

    [Fact]
    public void Catalog_ContainsAtLeastThreeDozenBills()
    {
        Assert.True(SampleCatalog.All().Count >= 36);
        Assert.Equal(36, SampleCatalog.All().Select(s => s.Id).Distinct().Count());
    }
}
