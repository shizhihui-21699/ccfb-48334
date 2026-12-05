namespace BillAudit.Domain;

/// <summary>背书连续性审验结论。</summary>
public enum ContinuityVerdict
{
    /// <summary>全部衔接处一致或经规范化后一致，背书连续。</summary>
    Continuous,

    /// <summary>存在名称细微出入，经补充证明（情况说明、工商证明等）后方可认定连续。</summary>
    NeedsEvidence,

    /// <summary>存在硬伤（主体不一致、顺序断裂等），背书不连续。</summary>
    Broken
}
