using BillAudit.Domain;
using BillAudit.Samples;
using BillAudit.Services;
using Xunit;

namespace BillAudit.Tests;

/// <summary>
/// 题面六类难点规则的覆盖映射测试：每个难点至少由一张票样触发对应判定代码，
/// 保证规则引擎在后续重构中不回退。
/// </summary>
public class RuleCoverageTests
{
    private readonly BillEndorsementAuditor _auditor = new();

    private AuditReport ReportOf(string sampleId)
        => _auditor.Audit(SampleCatalog.All().First(s => s.Id == sampleId).Request);

    [Fact]
    public void Rule1_DrawerOrEndorserNonTransferable_ExcludesFromRecourse()
    {
        // 背书人"不得转让"：再后手不得向记载人追索（票据法第34条）。
        var s20 = ReportOf("S20");
        Assert.Contains(s20.Issues, i => i.Code == "ENDORSER_NON_TRANSFERABLE");
        Assert.Contains(s20.ExcludedFromRecourse, x => x.Name == "华东钢铁贸易有限公司");

        // 出票人"不得转让"：票据不得流通（票据法第27条）。
        var s21 = ReportOf("S21");
        Assert.Contains(s21.Issues, i => i.Code == "DRAWER_NON_TRANSFERABLE");
        Assert.False(s21.CanClaimBillRights);
    }

    [Fact]
    public void Rule2_PledgeAndCollectionEndorsees_CannotReTransfer()
    {
        var s26 = ReportOf("S26");
        var s27 = ReportOf("S27");
        Assert.Contains(s26.Issues, i => i.Code == "REENDORSEMENT_AFTER_LIMITED_RIGHT");
        Assert.Contains(s27.Issues, i => i.Code == "REENDORSEMENT_AFTER_LIMITED_RIGHT");
        Assert.Equal(HolderCapacity.NotQualified, s26.Capacity);
        Assert.Equal(HolderCapacity.NotQualified, s27.Capacity);
    }

    [Fact]
    public void Rule3_CircularEndorsement_CutsRecourseToPriorPartiesOnly()
    {
        var s28 = ReportOf("S28");
        Assert.Contains(s28.Issues, i => i.Code == "CIRCULAR_ENDORSEMENT");
        // 原后手岭南电子被排除，前手江南造船仍可追。
        Assert.Contains(s28.ExcludedFromRecourse, x => x.Name == "岭南电子科技股份有限公司");
        Assert.Contains(s28.RecourseParties, p => p.Name == "江南造船配套有限公司");
    }

    [Fact]
    public void Rule4_OverdueEndorsement_IsOrdinaryAssignment()
    {
        var s24 = ReportOf("S24");
        Assert.Equal(HolderCapacity.OrdinaryAssignee, s24.Capacity);
        Assert.Equal(2, s24.FirstOverdueTransferIndex);
        Assert.Empty(s24.RecourseParties);
        Assert.Contains(s24.Issues, i => i.Code == "OVERDUE_TRANSFER");

        // 到期日后委托收款不受影响。
        var s36 = ReportOf("S36");
        Assert.Equal(HolderCapacity.CollectionAgent, s36.Capacity);
        Assert.True(s36.CanClaimBillRights);
    }

    [Fact]
    public void Rule5_NameDiscrepancy_GradedByMatcherPolicy()
    {
        // 单字差异 → 待补证；补证后 → 连续；主体不同 → 不连续。
        var s07 = ReportOf("S07");
        Assert.Equal(ContinuityVerdict.NeedsEvidence, s07.Continuity);
        Assert.Contains(s07.Issues, i => i.Code == "NAME_FUZZY");

        var s08 = ReportOf("S08");
        Assert.Equal(ContinuityVerdict.Continuous, s08.Continuity);
        Assert.Contains(s08.Issues, i => i.Code == "NAME_CONFIRMED");

        var s09 = ReportOf("S09");
        Assert.Equal(ContinuityVerdict.Broken, s09.Continuity);
        Assert.Contains(s09.Issues, i => i.Code == "NAME_MISMATCH");
    }

    [Fact]
    public void Rule6_LongChainAndExtraDefects_AreHandled()
    {
        // 十二手长链。
        var s10 = ReportOf("S10");
        Assert.Equal(12, s10.Links.Count);
        Assert.True(s10.Links.All(l => l.IsContinuous));

        // 部分背书无效、附条件背书有效。
        var s33 = ReportOf("S33");
        Assert.Contains(s33.Issues, i => i.Code == "PARTIAL_ENDORSEMENT");
        var s11 = ReportOf("S11");
        Assert.Contains(s11.Issues, i => i.Code == "CONDITIONAL_ENDORSEMENT");
        Assert.True(s11.CanClaimBillRights);
    }
}
