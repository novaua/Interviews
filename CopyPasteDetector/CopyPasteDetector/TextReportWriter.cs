// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using DupLines;

namespace DupLines.Reporting;

public interface IReportWriter
{
    void Write(TextWriter output, Report report);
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
    public void Write(TextWriter output, Report report)
    {
        SourceDocument doc = report.Document;

        output.WriteLine($"{Report.ToolName} {Report.ToolVersion} — {doc.Path}");
        output.WriteLine($"{doc.LineCount} lines, {doc.DistinctLines} distinct; " +
                         $"block threshold {report.Options.MinLines} lines");
        output.WriteLine();

        if (report.Classes.Count == 0)
        {
            output.WriteLine("No duplicates found.");
            return;
        }

        int index = 0;
        foreach (CloneClass clone in report.Classes)
        {
            index++;
            output.WriteLine($"[{index}] {clone.Length} lines × {clone.Occurrences} occurrences " +
                             $"— {clone.RedundantLines} redundant lines");

            foreach (int start in clone.Starts)
            {
                (int startLine, int endLine) = clone.LineRangeFor(start);
                output.WriteLine($"    {doc.Path}:{startLine}-{endLine}");
            }

            int preview = Math.Min(report.Options.Preview, clone.Length);
            for (int i = 0; i < preview; i++)
                output.WriteLine($"    │ {doc.RawLines[clone.Starts[0] + i]}");

            if (clone.Length > preview)
                output.WriteLine($"    └ … {clone.Length - preview} more lines");

            output.WriteLine();
        }

        output.WriteLine(new string('-', 60));
        output.WriteLine($"Clone classes:       {report.Classes.Count}");
        output.WriteLine($"Total occurrences:   {report.TotalOccurrences}");
        string ratioText = (report.DuplicationRatio * 100).ToString("F1", CultureInfo.InvariantCulture);
        output.WriteLine($"Duplicated lines:    {report.DuplicatedLines} of {doc.LineCount} " +
                         $"({ratioText}%)");
        output.WriteLine($"Redundant lines:     {report.RedundantLines}");
    }
}
