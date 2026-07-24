namespace DupLines.Reporting;

public interface IReportWriter
{
    void Write(TextWriter output, Report report);
}

public sealed class TextReportWriter : IReportWriter
{
    public void Write(TextWriter output, Report report)
    {
        SourceDocument doc = report.Document;

        output.WriteLine($"{Report.ToolName} {Report.ToolVersion} — {doc.Path}");
        output.WriteLine($"{doc.LineCount} строк, из них уникальных {doc.DistinctLines}; " +
                         $"порог блока {report.Options.MinLines} строк");
        output.WriteLine();

        if (report.Classes.Count == 0)
        {
            output.WriteLine("Дубликатов не найдено.");
            return;
        }

        int index = 0;
        foreach (CloneClass clone in report.Classes)
        {
            index++;
            output.WriteLine($"[{index}] {clone.Length} строк × {clone.Occurrences} вхожд. " +
                             $"— избыточно {clone.RedundantLines} строк");

            foreach (int start in clone.Starts)
                output.WriteLine($"    {doc.Path}:{start + 1}-{start + clone.Length}");

            int preview = Math.Min(report.Options.Preview, clone.Length);
            for (int i = 0; i < preview; i++)
                output.WriteLine($"    │ {doc.RawLines[clone.Starts[0] + i]}");

            if (clone.Length > preview)
                output.WriteLine($"    └ … ещё {clone.Length - preview} строк");

            output.WriteLine();
        }

        output.WriteLine(new string('-', 60));
        output.WriteLine($"Классов клонов:      {report.Classes.Count}");
        output.WriteLine($"Всего вхождений:     {report.TotalOccurrences}");
        output.WriteLine($"Строк в дубликатах:  {report.DuplicatedLines} из {doc.LineCount} " +
                         $"({report.DuplicationRatio * 100:F1}%)");
        output.WriteLine($"Избыточных строк:    {report.RedundantLines}");
    }
}
