namespace BillAudit.Domain;

/// <summary>
/// 持票人主张权利的资格定性。
/// </summary>
public enum HolderCapacity
{
    /// <summary>票据权利人：背书连续且无阻断性瑕疵，可主张完整票据权利。</summary>
    BillRightsHolder,

    /// <summary>质权人：经质押背书取得质权，可在债务不履行时行使票据权利以优先受偿。</summary>
    Pledgee,

    /// <summary>委托收款代理人：经委托收款背书取得收款代理权，可行使付款请求权但不享有票据权利。</summary>
    CollectionAgent,

    /// <summary>普通债权人：票据到期后受让，仅依一般债权转让规则主张权利，不享有票据法上的追索权。</summary>
    OrdinaryAssignee,

    /// <summary>主体不适格：背书不连续或存在阻断性瑕疵，不能依法主张票据权利。</summary>
    NotQualified
}
