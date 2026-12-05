namespace BillAudit.Domain;

/// <summary>
/// 背书审验与追索判定的完整结论。
/// </summary>
public sealed record AuditReport
{
    /// <summary>票据号码。</summary>
    public required string BillNo { get; init; }

    /// <summary>末手持票人名称（最后一手被背书人；无背书时为票面收款人）。</summary>
    public required string Holder { get; init; }

    /// <summary>持票人资格定性。</summary>
    public required HolderCapacity Capacity { get; init; }

    /// <summary>背书连续性结论。</summary>
    public required ContinuityVerdict Continuity { get; init; }

    /// <summary>能否主张票据权利（付款请求权 / 票据法上的追索权）。</summary>
    public required bool CanClaimBillRights { get; init; }

    /// <summary>各衔接处审验明细。</summary>
    public required IReadOnlyList<LinkAudit> Links { get; init; }

    /// <summary>全部问题与事实记录（按严重级别排序）。</summary>
    public required IReadOnlyList<AuditIssue> Issues { get; init; }

    /// <summary>可追索前手及其他票据债务人清单。到期后受让等无票据追索权场景为空。</summary>
    public required IReadOnlyList<RecourseParty> RecourseParties { get; init; }

    /// <summary>被排除追索的主体及排除原因（如"不得转让"记载人、回头背书中持票人的原后手）。</summary>
    public required IReadOnlyList<(string Name, string Reason)> ExcludedFromRecourse { get; init; }

    /// <summary>第一手到期后转让背书的顺位；不存在则为 null。</summary>
    public int? FirstOverdueTransferIndex { get; init; }

    /// <summary>阻断性问题数量。</summary>
    public int BlockerCount => Issues.Count(i => i.Severity == IssueSeverity.Blocker);

    /// <summary>待补证问题数量。</summary>
    public int NeedsEvidenceCount => Issues.Count(i => i.Severity == IssueSeverity.NeedsEvidence);
}
