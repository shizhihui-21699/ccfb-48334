using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using BillAudit.Domain;
using BillAudit.Samples;

namespace BillAudit.Demo;

/// <summary>审验报告 JSON 序列化（便于接入行内系统/留痕平台）。</summary>
internal static class ReportJsonSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string ToJson(SampleBill sample, AuditReport report)
        => JsonSerializer.Serialize(new
        {
            sample.Id,
            sample.Scenario,
            sample.Description,
            Report = report
        }, Options);
}
