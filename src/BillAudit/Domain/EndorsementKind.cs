namespace BillAudit.Domain;

/// <summary>
/// 背书种类。
/// </summary>
public enum EndorsementKind
{
    /// <summary>转让背书（记名背书），票据权利随背书移转。</summary>
    Transfer,

    /// <summary>质押背书，被背书人取得票据质权而非票据所有权。</summary>
    Pledge,

    /// <summary>委托收款背书，被背书人仅取得代理权，代为收款。</summary>
    Collection
}
