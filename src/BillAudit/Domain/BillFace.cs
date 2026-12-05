namespace BillAudit.Domain;

/// <summary>
/// 票面记载事项（纸质商业汇票正面要素）。
/// </summary>
/// <param name="BillNo">票据号码。</param>
/// <param name="Drawer">出票人名称（票面签章全称）。</param>
/// <param name="Payee">收款人名称（第一手背书的合法权利人）。</param>
/// <param name="Acceptor">承兑人名称；未承兑时为 null。</param>
/// <param name="IssueDate">出票日期。</param>
/// <param name="DueDate">到期日。到期日后的转让背书按普通债权转让处理。</param>
/// <param name="Amount">票面金额（元）。</param>
/// <param name="MarkedNonTransferable">出票人是否在票面记载"不得转让"。</param>
public sealed record BillFace(
    string BillNo,
    string Drawer,
    string Payee,
    string? Acceptor,
    DateOnly IssueDate,
    DateOnly DueDate,
    decimal Amount,
    bool MarkedNonTransferable);
