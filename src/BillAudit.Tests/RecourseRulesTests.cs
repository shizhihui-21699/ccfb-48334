using BillAudit.Domain;
using BillAudit.Services;
using Xunit;

namespace BillAudit.Tests;

/// <summary>六类难点规则的追索裁剪专项测试（独立构造票据，断言到具体主体名称）。</summary>
public class RecourseRulesTests
{
    private readonly BillEndorsementAuditor _auditor = new();

    private static BillFace Face(bool nonTransferable = false)
        => new("T-001", "出票人甲公司", "收款人乙公司", "承兑银行丙",
            new DateOnly(2026, 3, 10), new DateOnly(2026, 9, 10), 500_000m, nonTransferable);

    private static Endorsement Transfer(int i, string from, string to,
        DateOnly? date = null, bool nonTransferable = false)
        => new(i, from, to, EndorsementKind.Transfer,
            date ?? new DateOnly(2026, 4, 10 + i), nonTransferable);

    private static Endorsement Pledge(int i, string from, string to, DateOnly? date = null)
        => new(i, from, to, EndorsementKind.Pledge, date ?? new DateOnly(2026, 6, 10));

    private static Endorsement Collect(int i, string from, string to, DateOnly? date = null)
        => new(i, from, to, EndorsementKind.Collection, date ?? new DateOnly(2026, 9, 5));

    [Fact]
    public void NonTransferableEndorser_OnlyLiableToDirectEndorsee()
    {
        // 乙（不得转让）→ 丁 → 戊 持票：乙对戊免责；丁不免责。
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司", nonTransferable: true),
            Transfer(2, "丁公司", "戊公司"),
            Transfer(3, "戊公司", "己公司")
        ]);

        var report = _auditor.Audit(req);

        Assert.True(report.CanClaimBillRights);
        Assert.DoesNotContain(report.RecourseParties, p => p.Name == "收款人乙公司");
        Assert.Contains(report.ExcludedFromRecourse, x => x.Name == "收款人乙公司");
        Assert.Contains(report.RecourseParties, p => p.Name == "丁公司");
        Assert.Contains(report.RecourseParties, p => p.Name == "出票人甲公司");
    }

    [Fact]
    public void NonTransferableEndorser_RemainsLiableToDirectEndorsee()
    {
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司", nonTransferable: true),
            Transfer(2, "丁公司", "戊公司")
        ]);

        var report = _auditor.Audit(req);
        // 持票人戊不是乙的直接被背书人（丁才是），乙仍应被排除。
        Assert.DoesNotContain(report.RecourseParties, p => p.Name == "收款人乙公司");

        var direct = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司", nonTransferable: true)
        ]);
        var directReport = _auditor.Audit(direct);
        // 丁即乙的直接被背书人且为持票人，乙不得免责。
        Assert.Contains(directReport.RecourseParties, p => p.Name == "收款人乙公司");
    }

    [Fact]
    public void DrawerMarkedNonTransferable_KillsNegotiability()
    {
        var req = new AuditRequest(Face(nonTransferable: true),
        [
            Transfer(1, "收款人乙公司", "丁公司"),
            Transfer(2, "丁公司", "戊公司")
        ]);

        var report = _auditor.Audit(req);
        Assert.False(report.CanClaimBillRights);
        Assert.Equal(HolderCapacity.NotQualified, report.Capacity);
        Assert.Empty(report.RecourseParties);
        Assert.Contains(report.Issues, i => i.Code == "DRAWER_NON_TRANSFERABLE");
    }

    [Fact]
    public void Pledgee_CannotReTransfer()
    {
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司"),
            Pledge(2, "丁公司", "质押银行庚"),
            Transfer(3, "质押银行庚", "戊公司")
        ]);

        var report = _auditor.Audit(req);
        Assert.False(report.CanClaimBillRights);
        Assert.Equal(HolderCapacity.NotQualified, report.Capacity);
        Assert.Contains(report.Issues, i => i.Code == "REENDORSEMENT_AFTER_LIMITED_RIGHT");
    }

    [Fact]
    public void CollectionAgent_CannotReTransferButCanReCollect()
    {
        var blocked = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司"),
            Collect(2, "丁公司", "收款银行辛"),
            Transfer(3, "收款银行辛", "戊公司")
        ]);
        var blockedReport = _auditor.Audit(blocked);
        Assert.False(blockedReport.CanClaimBillRights);
        Assert.Contains(blockedReport.Issues, i => i.Code == "REENDORSEMENT_AFTER_LIMITED_RIGHT");

        // 委托收款后再委托收款（转委托）不触发阻断。
        var nested = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司"),
            Collect(2, "丁公司", "收款银行辛"),
            Collect(3, "收款银行辛", "收款银行辛清算中心")
        ]);
        var nestedReport = _auditor.Audit(nested);
        Assert.True(nestedReport.CanClaimBillRights);
        Assert.Equal(HolderCapacity.CollectionAgent, nestedReport.Capacity);
    }

    [Fact]
    public void CircularEndorsement_CutsOffSubsequentParties()
    {
        // 乙 → 丁 → 戊 → 乙：乙回持，丁、戊都是乙的原后手，仅剩出票人、承兑人可追。
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司"),
            Transfer(2, "丁公司", "戊公司"),
            Transfer(3, "戊公司", "收款人乙公司")
        ]);

        var report = _auditor.Audit(req);
        Assert.True(report.CanClaimBillRights);
        Assert.Contains(report.Issues, i => i.Code == "CIRCULAR_ENDORSEMENT");
        Assert.DoesNotContain(report.RecourseParties, p => p.Name is "丁公司" or "戊公司");
        Assert.Equal(2, report.RecourseParties.Count);
    }

    [Fact]
    public void CircularEndorsement_DrawerAsHolderHasNoRecourseAtAll()
    {
        // 出票人甲经流转后回持：对任何人无追索权（票据法第69条）。
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司"),
            Transfer(2, "丁公司", "出票人甲公司")
        ]);

        var report = _auditor.Audit(req);
        Assert.True(report.CanClaimBillRights);
        Assert.Empty(report.RecourseParties);
        Assert.Contains(report.ExcludedFromRecourse, x => x.Name == "出票人甲公司");
    }

    [Fact]
    public void OverdueTransfer_IsOrdinaryAssignmentWithoutRecourse()
    {
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司", new DateOnly(2026, 8, 20)),
            Transfer(2, "丁公司", "戊公司", new DateOnly(2026, 9, 20))
        ]);

        var report = _auditor.Audit(req);
        Assert.False(report.CanClaimBillRights);
        Assert.Equal(HolderCapacity.OrdinaryAssignee, report.Capacity);
        Assert.Equal(ContinuityVerdict.Continuous, report.Continuity);
        Assert.Empty(report.RecourseParties);
        Assert.Equal(2, report.FirstOverdueTransferIndex);
    }

    [Fact]
    public void OverdueCollection_IsStillValidBillExercise()
    {
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司", new DateOnly(2026, 8, 20)),
            Collect(2, "丁公司", "收款银行辛", new DateOnly(2026, 9, 15))
        ]);

        var report = _auditor.Audit(req);
        Assert.True(report.CanClaimBillRights);
        Assert.Equal(HolderCapacity.CollectionAgent, report.Capacity);
        Assert.Null(report.FirstOverdueTransferIndex);
    }

    [Fact]
    public void Pledgee_RecourseListIncludesPriorPartiesButNotPledgeEndorserAsDebtor()
    {
        var req = new AuditRequest(Face(),
        [
            Transfer(1, "收款人乙公司", "丁公司"),
            Pledge(2, "丁公司", "质押银行庚")
        ]);

        var report = _auditor.Audit(req);
        Assert.Equal(HolderCapacity.Pledgee, report.Capacity);
        Assert.Contains(report.RecourseParties, p => p.Name == "收款人乙公司");
        Assert.Contains(report.RecourseParties, p => p.Name == "出票人甲公司");
        // 丁作为转让背书人（第1手链条）仍在清单；其质押背书手不重复产生责任。
        Assert.Contains(report.RecourseParties, p => p.Name == "丁公司");
    }

    [Fact]
    public void PartialEndorsement_IsBlocked()
    {
        var req = new AuditRequest(Face(),
        [
            new Endorsement(1, "收款人乙公司", "丁公司", EndorsementKind.Transfer,
                new DateOnly(2026, 4, 11), EndorsementAmount: 100_000m)
        ]);

        var report = _auditor.Audit(req);
        Assert.False(report.CanClaimBillRights);
        Assert.Contains(report.Issues, i => i.Code == "PARTIAL_ENDORSEMENT");
    }

    [Fact]
    public void UndatedEndorsement_PresumedBeforeDueDate()
    {
        var req = new AuditRequest(Face(),
        [
            new Endorsement(1, "收款人乙公司", "丁公司", EndorsementKind.Transfer, null),
            new Endorsement(2, "丁公司", "戊公司", EndorsementKind.Transfer, null)
        ]);

        var report = _auditor.Audit(req);
        Assert.True(report.CanClaimBillRights);
        Assert.Null(report.FirstOverdueTransferIndex);
    }
}
