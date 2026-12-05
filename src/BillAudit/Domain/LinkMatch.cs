namespace BillAudit.Domain;

/// <summary>
/// 相邻两次背书（或票面收款人与第一手背书）的名称衔接判定结果。
/// </summary>
public enum LinkMatch
{
    /// <summary>完全一致。</summary>
    Exact,

    /// <summary>经规范化（繁简、全半角、括号、空白等）后一致，认定连续。</summary>
    Normalized,

    /// <summary>规范化后仅企业组织形式后缀不同（如"有限公司"与"有限责任公司"），按同一主体认定连续。</summary>
    SuffixEquivalent,

    /// <summary>存在实质性细微出入（错别字/单字差异），须人工核实或补充证明文件，不能自动认定连续。</summary>
    FuzzyNeedsEvidence,

    /// <summary>名称指向不同主体，背书不连续。</summary>
    Mismatch
}
