using System.Text;
using DupLines;
using DupLines.Reporting;

try
{
    Console.OutputEncoding = Encoding.UTF8;
}
catch (IOException)
{
    // stdout перенаправлен — кодировку задать нельзя, это не повод падать.
}

if (!Options.TryParse(args, out Options options, out string? error))
{
    if (error is not null)
    {
        Console.Error.WriteLine($"duplines: {error}");
        Console.Error.WriteLine();
        Console.Error.WriteLine(Options.Usage);
        return 2;
    }

    Console.WriteLine(Options.Usage);
    return 0;
}

try
{
    SourceDocument document = SourceDocument.Load(options.InputPath, options);
    IReadOnlyList<CloneClass> classes = new CloneDetector(document, options).Detect();
    var report = new Report(document, classes, options);

    IReportWriter writer = ReportWriterFactory.Create(options.Format);

    if (options.OutputPath is null)
    {
        writer.Write(Console.Out, report);
    }
    else
    {
        if (OutputPathGuard.ConflictsWithInput(options.InputPath, options.OutputPath))
        {
            Console.Error.WriteLine("duplines: --output совпадает со входным файлом, отчёт бы затёр исходник");
            return 2;
        }

        string? directory = Path.GetDirectoryName(Path.GetFullPath(options.OutputPath));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        using var stream = new StreamWriter(options.OutputPath, false, new UTF8Encoding(false));
        writer.Write(stream, report);

        Console.Error.WriteLine(
            $"duplines: {classes.Count} класс(ов) клонов, отчёт записан в {options.OutputPath}");
    }

    return classes.Count == 0 || options.ExitZero ? 0 : 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"duplines: {ex.Message}");
    return 2;
}
