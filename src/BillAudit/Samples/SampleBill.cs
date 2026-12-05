using BillAudit.Domain;

namespace BillAudit.Samples;

/// <summary>
/// 一张内置票样：审验请求 + 业务场景说明 + 预期结论（供自动化测试与演示核对）。
/// </summary>
/// <param name="Id">票样编号（S01…）。</param>
/// <param name="Scenario">业务场景名称。</param>
/// <param name="Description">案情与规则要点说明。</param>
/// <param name="Request">审验输入。</param>
/// <param name="ExpectedCanClaim">预期能否主张票据权利。</param>
/// <param name="ExpectedCapacity">预期持票人资格定性。</param>
/// <param name="ExpectedContinuity">预期背书连续性结论。</param>
/// <param name="ExpectedRecourseCount">预期可追索对象数量。</param>
/// <param name="ExpectedBlockerCount">预期阻断性问题数量。</param>
public sealed record SampleBill(
    string Id,
    string Scenario,
    string Description,
    AuditRequest Request,
    bool ExpectedCanClaim,
    HolderCapacity ExpectedCapacity,
    ContinuityVerdict ExpectedContinuity,
    int ExpectedRecourseCount,
    int ExpectedBlockerCount);
