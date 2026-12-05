namespace BillAudit.Domain;

/// <summary>
/// 一处背书衔接的审验明细：前一手的被背书人（或票面收款人）与本手背书人是否为同一主体。
/// </summary>
/// <param name="EndorsementIndex">本手背书顺位（1 起）。</param>
/// <param name="ExpectedName">应当出现的背书人名称（前手被背书人记载；第一手为票面收款人）。</param>
/// <param name="ActualName">实际签章的背书人名称。</param>
/// <param name="Match">匹配结论。</param>
/// <param name="ResolvedByConfirmation">FuzzyNeedsEvidence 是否经 NameConfirmations 人工补证后认定连续。</param>
public sealed record LinkAudit(
    int EndorsementIndex,
    string ExpectedName,
    string ActualName,
    LinkMatch Match,
    bool ResolvedByConfirmation = false)
{
    /// <summary>该衔接处是否可认定为连续。</summary>
    public bool IsContinuous =>
        Match is LinkMatch.Exact or LinkMatch.Normalized or LinkMatch.SuffixEquivalent ||
        (Match == LinkMatch.FuzzyNeedsEvidence && ResolvedByConfirmation);
}
