using BillAudit.Domain;

namespace BillAudit.Samples;

/// <summary>票样构造辅助：固定基准日期、票面与背书的流式构造。</summary>
internal static class SampleFactory
{
    // 固定基准日期，保证票样可复现（业务票样不依赖运行当天日期）。
    public static readonly DateOnly Issue = new(2026, 3, 10);
    public static readonly DateOnly Due = new(2026, 9, 10);

    public static DateOnly D(int month, int day) => new(2026, month, day);

    public static BillFace Face(
        string billNo,
        string drawer = "江北机械制造股份有限公司",
        string payee = "华东钢铁贸易有限公司",
        string? acceptor = "渝州商业银行股份有限公司",
        decimal amount = 1_000_000m,
        bool nonTransferable = false)
        => new(billNo, drawer, payee, acceptor, Issue, Due, amount, nonTransferable);

    /// <summary>转让背书。</summary>
    public static Endorsement T(int index, string endorser, string endorsee, DateOnly? date = null,
        bool nonTransferable = false, decimal? amount = null, bool conditional = false)
        => new(index, endorser, endorsee, EndorsementKind.Transfer, date ?? D(3 + index / 2, 15 + index),
            nonTransferable, amount, conditional);

    /// <summary>质押背书。</summary>
    public static Endorsement P(int index, string endorser, string endorsee, DateOnly? date = null)
        => new(index, endorser, endorsee, EndorsementKind.Pledge, date ?? D(5, 20 + index));

    /// <summary>委托收款背书。</summary>
    public static Endorsement C(int index, string endorser, string endorsee, DateOnly? date = null)
        => new(index, endorser, endorsee, EndorsementKind.Collection, date ?? D(9, 5));

    public static AuditRequest Req(BillFace face, params Endorsement[] endorsements)
        => new(face, endorsements);

    public static AuditRequest ReqWithConfirmations(BillFace face,
        IReadOnlyDictionary<string, string> confirmations, params Endorsement[] endorsements)
        => new(face, endorsements, confirmations);
}
