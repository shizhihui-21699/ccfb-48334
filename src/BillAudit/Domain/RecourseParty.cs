namespace BillAudit.Domain;

/// <summary>追索对象在票据关系中的角色。</summary>
public enum RecourseRole
{
    /// <summary>出票人。</summary>
    Drawer,

    /// <summary>承兑人（主债务人，与其他票据债务人承担连带责任）。</summary>
    Acceptor,

    /// <summary>前手转让背书人。</summary>
    PriorEndorser
}

/// <summary>
/// 一个可追索对象及其责任范围说明。
/// </summary>
/// <param name="Name">债务人名称。</param>
/// <param name="Role">票据关系角色。</param>
/// <param name="EndorsementIndex">作为背书人出现的顺位；出票人/承兑人为 null。</param>
/// <param name="Basis">承担追索责任的依据说明。</param>
public sealed record RecourseParty(
    string Name,
    RecourseRole Role,
    int? EndorsementIndex,
    string Basis);
