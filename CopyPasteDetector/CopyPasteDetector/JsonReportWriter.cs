// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using System.Text.Json;

namespace DupLines.Reporting;

/// <summary>Flat JSON without SARIF's wrapping — for when the report is parsed by your own script.</summary>
public sealed class JsonReportWriter : IReportWriter
{
    public async Task WriteAsync(TextWriter output, Report report)
    {
        var doc = report.Document;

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
                ["ranges"] = c.Starts.Select(s =>
                {
                    (var startLine, var endLine) = c.LineRangeFor(s);
                    return new Dictionary<string, object?>
                    {
                        ["startLine"] = startLine,
                        ["endLine"] = endLine
                    };
                }).ToArray(),
                ["block"] = c.BlockLines(doc).ToArray()
            }).ToArray()
        };

        await output.WriteAsync(JsonSerializer.Serialize(payload, ReportJson.Options));
        await output.WriteLineAsync();
    }
}
