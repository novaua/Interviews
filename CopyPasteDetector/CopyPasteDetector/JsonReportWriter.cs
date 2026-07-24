using System.Text.Encodings.Web;
using System.Text.Json;

namespace DupLines.Reporting;

/// <summary>Плоский JSON без обвязки SARIF — когда отчёт разбирает свой же скрипт.</summary>
public sealed class JsonReportWriter : IReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public void Write(TextWriter output, Report report)
    {
        SourceDocument doc = report.Document;

        var payload = new Dictionary<string, object?>
        {
            ["tool"] = Report.ToolName,
            ["version"] = Report.ToolVersion,
            ["file"] = doc.Path,
            ["totalLines"] = doc.LineCount,
            ["distinctLines"] = doc.DistinctLines,
            ["minBlockLines"] = report.Options.MinLines,
            ["summary"] = new Dictionary<string, object?>
            {
                ["cloneClasses"] = report.Classes.Count,
                ["occurrences"] = report.TotalOccurrences,
                ["duplicatedLines"] = report.DuplicatedLines,
                ["redundantLines"] = report.RedundantLines,
                ["duplicationRatio"] = Math.Round(report.DuplicationRatio, 4)
            },
            ["cloneClasses"] = report.Classes.Select(c => new Dictionary<string, object?>
            {
                ["fingerprint"] = c.Fingerprint(doc),
                ["lines"] = c.Length,
                ["occurrences"] = c.Occurrences,
                ["redundantLines"] = c.RedundantLines,
                ["ranges"] = c.Starts.Select(s => new Dictionary<string, object?>
                {
                    ["startLine"] = s + 1,
                    ["endLine"] = s + c.Length
                }).ToArray(),
                ["block"] = c.BlockLines(doc).ToArray()
            }).ToArray()
        };

        output.Write(JsonSerializer.Serialize(payload, JsonOptions));
        output.WriteLine();
    }
}
