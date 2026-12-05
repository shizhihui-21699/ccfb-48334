using System.Text;
using BillAudit.Domain;

namespace BillAudit.Services;

/// <summary>审验报告的终端文本格式化（供柜面/批量审验输出留痕）。</summary>
public static class AuditReportFormatter
{
    public static string ToText(AuditReport r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("================================================================");
        sb.AppendLine($"票据号码：{r.BillNo}");
        sb.AppendLine($"末手持票人：{r.Holder}");
        sb.AppendLine($"持票人资格：{CapacityText(r.Capacity)}");
        sb.AppendLine($"背书连续性：{ContinuityText(r.Continuity)}");
        sb.AppendLine($"能否主张票据权利：{(r.CanClaimBillRights ? "是" : "否")}");
        if (r.FirstOverdueTransferIndex is { } overdue)
        {
            sb.AppendLine($"到期日后转让首现位置：第 {overdue} 手（普通债权转让）");
        }

        sb.AppendLine("----------------------------------------------------------------");
        sb.AppendLine("一、背书衔接审验：");
        if (r.Links.Count == 0)
        {
            sb.AppendLine("  （无背书记录）");
        }

        foreach (var link in r.Links)
        {
            var flag = link.IsContinuous ? "√" : link.Match == LinkMatch.FuzzyNeedsEvidence ? "?" : "×";
            sb.AppendLine($"  [{flag}] 第{link.EndorsementIndex}手 期望=\"{link.ExpectedName}\" 签章=\"{link.ActualName}\" => {MatchText(link.Match)}");
        }

        sb.AppendLine("----------------------------------------------------------------");
        sb.AppendLine("二、审验事项：");
        foreach (var issue in r.Issues)
        {
            var pos = issue.EndorsementIndex is { } idx ? $"（第{idx}手）" : string.Empty;
            sb.AppendLine($"  [{SeverityText(issue.Severity)}] {issue.Code}{pos} {issue.Message}");
        }

        sb.AppendLine("----------------------------------------------------------------");
        sb.AppendLine($"三、可追索对象（共 {r.RecourseParties.Count} 个）：");
        if (r.RecourseParties.Count == 0)
        {
            sb.AppendLine("  （无票据法上的可追索对象）");
        }

        foreach (var p in r.RecourseParties)
        {
            var pos = p.EndorsementIndex is { } idx ? $"，第{idx}手背书人" : string.Empty;
            sb.AppendLine($"  → {p.Name}（{RoleText(p.Role)}{pos}）");
            sb.AppendLine($"      依据：{p.Basis}");
        }

        if (r.ExcludedFromRecourse.Count > 0)
        {
            sb.AppendLine("----------------------------------------------------------------");
            sb.AppendLine("四、追索排除清单：");
            foreach (var (name, reason) in r.ExcludedFromRecourse)
            {
                sb.AppendLine($"  × {name}");
                sb.AppendLine($"      原因：{reason}");
            }
        }

        sb.AppendLine("================================================================");
        return sb.ToString();
    }

    public static string CapacityText(HolderCapacity c) => c switch
    {
        HolderCapacity.BillRightsHolder => "票据权利人（可主张完整票据权利）",
        HolderCapacity.Pledgee => "质权人（可行使票据权利优先受偿）",
        HolderCapacity.CollectionAgent => "委托收款代理人（可行使付款请求权）",
        HolderCapacity.OrdinaryAssignee => "普通债权受让人（仅一般债权请求权，无票据追索权）",
        HolderCapacity.NotQualified => "主体不适格（不能主张票据权利）",
        _ => c.ToString()
    };

    public static string ContinuityText(ContinuityVerdict v) => v switch
    {
        ContinuityVerdict.Continuous => "连续",
        ContinuityVerdict.NeedsEvidence => "待补证",
        ContinuityVerdict.Broken => "不连续",
        _ => v.ToString()
    };

    public static string MatchText(LinkMatch m) => m switch
    {
        LinkMatch.Exact => "完全一致",
        LinkMatch.Normalized => "规范化一致",
        LinkMatch.SuffixEquivalent => "后缀等价",
        LinkMatch.FuzzyNeedsEvidence => "细微出入·待补证",
        LinkMatch.Mismatch => "主体不一致",
        _ => m.ToString()
    };

    public static string SeverityText(IssueSeverity s) => s switch
    {
        IssueSeverity.Blocker => "阻断",
        IssueSeverity.NeedsEvidence => "补证",
        IssueSeverity.Warning => "提示",
        IssueSeverity.Info => "记录",
        _ => s.ToString()
    };

    public static string RoleText(RecourseRole r) => r switch
    {
        RecourseRole.Drawer => "出票人",
        RecourseRole.Acceptor => "承兑人",
        RecourseRole.PriorEndorser => "前手背书人",
        _ => r.ToString()
    };
}
