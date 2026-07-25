// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using DupLines;

namespace DupLines.Reporting;

public interface IReportWriter
{
    Task WriteAsync(TextWriter output, Report report);
}

/// <summary>Shared JSON serialization settings for JsonReportWriter and SarifReportWriter.</summary>
internal static class ReportJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}

public static class ReportWriterFactory
{
    public static IReportWriter Create(ReportFormat format) => format switch
    {
        ReportFormat.Sarif => new SarifReportWriter(),
        ReportFormat.Json => new JsonReportWriter(),
        _ => new TextReportWriter()
    };
}

public sealed class TextReportWriter : IReportWriter
{
    public async Task WriteAsync(TextWriter output, Report report)
    {
        var doc = report.Document;

        await output.WriteLineAsync($"{Report.ToolName} {Report.ToolVersion} — {doc.Path}");
        await output.WriteLineAsync($"{doc.LineCount} lines, {doc.DistinctLines} distinct; " +
                         $"block threshold {report.Options.MinLines} lines");
        await output.WriteLineAsync();

        if (report.Classes.Count == 0)
        {
            await output.WriteLineAsync("No duplicates found.");
            return;
        }

        var index = 0;
        foreach (var clone in report.Classes)
        {
            index++;
            await output.WriteLineAsync($"[{index}] {clone.Length} lines × {clone.Occurrences} occurrences " +
                             $"— {clone.RedundantLines} redundant lines");

            foreach (var start in clone.Starts)
            {
                (var startLine, var endLine) = clone.LineRangeFor(start);
                await output.WriteLineAsync($"    {doc.Path}:{startLine}-{endLine}");
            }

            var preview = Math.Min(report.Options.Preview, clone.Length);
            for (var i = 0; i < preview; i++)
                await output.WriteLineAsync($"    │ {doc.RawLines[clone.Starts[0] + i]}");

            if (clone.Length > preview)
                await output.WriteLineAsync($"    └ … {clone.Length - preview} more lines");

            await output.WriteLineAsync();
        }

        await output.WriteLineAsync(new string('-', 60));
        await output.WriteLineAsync($"Clone classes:       {report.Classes.Count}");
        await output.WriteLineAsync($"Total occurrences:   {report.TotalOccurrences}");
        var ratioText = (report.DuplicationRatio * 100).ToString("F1", CultureInfo.InvariantCulture);
        await output.WriteLineAsync($"Duplicated lines:    {report.DuplicatedLines} of {doc.LineCount} " +
                         $"({ratioText}%)");
        await output.WriteLineAsync($"Redundant lines:     {report.RedundantLines}");
    }
}
