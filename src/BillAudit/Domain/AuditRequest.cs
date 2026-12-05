namespace BillAudit.Domain;

/// <summary>
/// 审验请求：票面 + 按背书栏顺序排列的逐手背书。
/// </summary>
/// <param name="Face">票面记载。</param>
/// <param name="Endorsements">背书序列，Index 可缺省（按数组顺序补位）。</param>
/// <param name="NameConfirmations">名称确认表：键为"背书顺位:存疑被背书人名称"，值为经人工核实确认的同一主体规范名称。用于 FuzzyNeedsEvidence 的人工补证。</param>
public sealed record AuditRequest(
    BillFace Face,
    IReadOnlyList<Endorsement> Endorsements,
    IReadOnlyDictionary<string, string>? NameConfirmations = null);
