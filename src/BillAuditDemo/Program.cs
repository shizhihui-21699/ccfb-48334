using BillAudit.Samples;
using BillAudit.Services;

namespace BillAudit.Demo;

/// <summary>
/// 背书审验服务演示入口。
/// 用法：
///   BillAuditDemo              列出全部票样汇总表
///   BillAuditDemo S07          输出指定票样完整审验报告
///   BillAuditDemo S07 --json   输出指定票样的 JSON 审验结果
///   BillAuditDemo --all        逐张输出全部票样完整报告
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        var auditor = new BillEndorsementAuditor();
        var samples = SampleCatalog.All();

        if (args.Length == 0)
        {
            PrintSummary(samples, auditor);
            return 0;
        }

        if (args[0] == "--all")
        {
            foreach (var sample in samples)
            {
                Console.WriteLine($"票样 {sample.Id}｜{sample.Scenario}");
                Console.WriteLine(sample.Description);
                Console.WriteLine(AuditReportFormatter.ToText(auditor.Audit(sample.Request)));
            }

            return 0;
        }

        var id = args[0].ToUpperInvariant();
        var target = samples.FirstOrDefault(s => s.Id == id);
        if (target is null)
        {
            Console.Error.WriteLine($"未找到票样 {id}。可选范围：{string.Join(", ", samples.Select(s => s.Id))}");
            return 2;
        }

        var report = auditor.Audit(target.Request);
        if (args.Contains("--json", StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine(ReportJsonSerializer.ToJson(target, report));
        }
        else
        {
            Console.WriteLine($"票样 {target.Id}｜{target.Scenario}");
            Console.WriteLine(target.Description);
            Console.WriteLine(AuditReportFormatter.ToText(report));
        }

        return 0;
    }

    private static void PrintSummary(IReadOnlyList<SampleBill> samples, BillEndorsementAuditor auditor)
    {
        Console.WriteLine("纸质商业汇票背书审验与追索判定服务 —— 内置票样汇总");
        Console.WriteLine($"票样总数：{samples.Count}");
        Console.WriteLine();
        Console.WriteLine($"{"编号",-5} {"场景",-22} {"资格",-12} {"连续性",-8} {"票据权利",-8} {"追索数",-5} {"阻断",-4}");
        Console.WriteLine(new string('-', 80));
        foreach (var s in samples)
        {
            var r = auditor.Audit(s.Request);
            var capacity = r.Capacity switch
            {
                Domain.HolderCapacity.BillRightsHolder => "票据权利人",
                Domain.HolderCapacity.Pledgee => "质权人",
                Domain.HolderCapacity.CollectionAgent => "收款代理人",
                Domain.HolderCapacity.OrdinaryAssignee => "普通受让人",
                _ => "不适格"
            };
            var continuity = r.Continuity switch
            {
                Domain.ContinuityVerdict.Continuous => "连续",
                Domain.ContinuityVerdict.NeedsEvidence => "待补证",
                _ => "不连续"
            };
            Console.WriteLine(
                $"{s.Id,-5} {s.Scenario,-22} {capacity,-12} {continuity,-8} {(r.CanClaimBillRights ? "可主张" : "不可"),-8} {r.RecourseParties.Count,-5} {r.BlockerCount,-4}");
        }

        Console.WriteLine();
        Console.WriteLine("查看单张完整报告：BillAuditDemo <编号>，例如 BillAuditDemo S20；加 --json 输出 JSON。");
    }
}
