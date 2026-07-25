// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using System.Text;
using DupLines;
using DupLines.Reporting;

try
{
    Console.OutputEncoding = Encoding.UTF8;
}
catch (IOException)
{
    // stdout is redirected — can't set the encoding, not worth failing over.
}

if (!Options.TryParse(args, out var options, out var error))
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
    var document = await SourceDocument.LoadAsync(options.InputPath, options);
    var classes = new CloneDetector(document, options).Detect();
    var report = new Report(document, classes, options);

    var writer = ReportWriterFactory.Create(options.Format);

    if (options.OutputPath is null)
    {
        await writer.WriteAsync(Console.Out, report);
    }
    else
    {
        if (OutputPathGuard.ConflictsWithInput(options.InputPath, options.OutputPath))
        {
            Console.Error.WriteLine("duplines: --output matches the input file, the report would overwrite the source");
            return 2;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(options.OutputPath));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await using var stream = new StreamWriter(options.OutputPath, false, new UTF8Encoding(false));
        await writer.WriteAsync(stream, report);

        Console.Error.WriteLine(
            $"duplines: {classes.Count} clone class(es), report written to {options.OutputPath}");
    }

    return classes.Count == 0 || options.ExitZero ? 0 : 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"duplines: {ex.Message}");
    return 2;
}
