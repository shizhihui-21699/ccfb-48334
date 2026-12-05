namespace BillAudit.Domain;

/// <summary>审验问题的严重级别。</summary>
public enum IssueSeverity
{
    /// <summary>阻断性瑕疵：持票人不能主张票据权利。</summary>
    Blocker,

    /// <summary>需补证：补充证明文件后可认定权利，当前暂不能直接主张。</summary>
    NeedsEvidence,

    /// <summary>提示性事项：不阻断票据权利，但影响追索范围或需业务留痕。</summary>
    Warning,

    /// <summary>事实记录：如到期后背书转为普通债权转让的定性说明。</summary>
    Info
}
