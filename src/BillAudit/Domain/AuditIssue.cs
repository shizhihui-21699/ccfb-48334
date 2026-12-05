namespace BillAudit.Domain;

/// <summary>审验中发现的单项问题或事实记录。</summary>
/// <param name="Severity">级别。</param>
/// <param name="Code">机器可读问题代码。</param>
/// <param name="Message">面向业务人员的中文说明（含法条依据）。</param>
/// <param name="EndorsementIndex">关联背书顺位；票面级问题为 null。</param>
public sealed record AuditIssue(
    IssueSeverity Severity,
    string Code,
    string Message,
    int? EndorsementIndex = null);
