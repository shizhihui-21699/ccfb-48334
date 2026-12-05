namespace BillAudit.Domain;

/// <summary>
/// 逐手背书记载（背书栏一次记载为一手）。
/// </summary>
/// <param name="Index">背书顺位（从 1 开始，按票面背书栏顺序）。</param>
/// <param name="Endorser">背书人名称（签章）。</param>
/// <param name="Endorsee">被背书人名称（记载）。</param>
/// <param name="Kind">背书种类：转让 / 质押 / 委托收款。</param>
/// <param name="Date">背书日期；未记载日期为 null，依法推定为期前背书（票据法第29条）。</param>
/// <param name="MarkedNonTransferable">本手背书人是否记载"不得转让"。</param>
/// <param name="EndorsementAmount">本手背书转让金额；与票面金额不一致即构成部分背书（票据法第33条第2款，部分背书无效）。null 表示全额背书。</param>
/// <param name="Conditional">是否附条件背书；所附条件不具有票据上的效力（票据法第33条第1款），背书本身仍有效。</param>
public sealed record Endorsement(
    int Index,
    string Endorser,
    string Endorsee,
    EndorsementKind Kind,
    DateOnly? Date,
    bool MarkedNonTransferable = false,
    decimal? EndorsementAmount = null,
    bool Conditional = false);
