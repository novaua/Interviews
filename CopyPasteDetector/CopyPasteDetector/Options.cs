// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

namespace DupLines;

public enum ReportFormat
{
    Text,
    Sarif,
    Json
}

/// <summary>
/// Single source of truth for supported report formats: aliases for --format
/// and the file extension used to auto-detect from --output.
/// </summary>
public static class ReportFormatCatalog
{
    private static readonly (ReportFormat Format, string[] Aliases, string? Extension)[] Entries =
    {
        (ReportFormat.Text, new[] { "text", "txt" }, null),
        (ReportFormat.Sarif, new[] { "sarif" }, ".sarif"),
        (ReportFormat.Json, new[] { "json" }, ".json")
    };

    public static ReportFormat? TryParseAlias(string alias)
    {
        var lower = alias.ToLowerInvariant();
        foreach ((var format, var aliases, _) in Entries)
            if (Array.IndexOf(aliases, lower) >= 0)
                return format;
        return null;
    }

    public static ReportFormat FromExtension(string? path)
    {
        if (path is null) return ReportFormat.Text;

        var ext = Path.GetExtension(path).ToLowerInvariant();
        foreach ((var format, _, var extension) in Entries)
            if (extension == ext)
                return format;
        return ReportFormat.Text;
    }
}

public sealed class Options
{
    public required string InputPath { get; init; }
    public string? OutputPath { get; init; }
    public ReportFormat Format { get; init; } = ReportFormat.Text;

    /// <summary>Minimum block length in lines. Per spec — more than two.</summary>
    public int MinLines { get; init; } = 3;

    /// <summary>Safety valve against degenerate files (thousands of identical lines in a row).</summary>
    public int MaxLines { get; init; } = 5000;

    /// <summary>Don't drop blocks made entirely of noise lines ("}", "});", empty).</summary>
    public bool KeepTrivial { get; init; }

    /// <summary>Ignore leading indentation when comparing.</summary>
    public bool IgnoreIndent { get; init; }

    public bool IgnoreCase { get; init; }

    /// <summary>Always return exit code 0, even if duplicates were found.</summary>
    public bool ExitZero { get; init; }

    /// <summary>How many lines of a block to show in the text report.</summary>
    public int Preview { get; init; } = 4;

    public static string Usage => """
        duplines — finds copy-pasted blocks of lines in a file

        Usage:
          duplines <file> [options]

        Options:
          -o, --output <path>     write the report to a file (otherwise stdout)
          -f, --format <fmt>      text | sarif | json   (default: text, or
                                  inferred from --output's extension)
              --min-lines <n>     minimum block length (default: 3)
              --max-lines <n>     upper bound on block length (default: 5000)
              --keep-trivial      don't drop blocks of "}" and empty lines
              --ignore-indent     ignore leading indentation
              --ignore-case       compare case-insensitively
              --preview <n>       block lines shown in the text report (default: 4)
              --exit-zero         don't return exit code 1 on findings
          -h, --help              this help

        Exit codes:
          0  no duplicates found (or --exit-zero)
          1  duplicates found
          2  argument error or file read error
        """;

    public static bool TryParse(string[] args, out Options options, out string? error)
    {
        options = null!;
        error = null;

        string? input = null;
        string? output = null;
        ReportFormat? format = null;
        var minLines = 3;
        var maxLines = 5000;
        var preview = 4;
        var keepTrivial = false;
        var ignoreIndent = false;
        var ignoreCase = false;
        var exitZero = false;

        var endOfOptions = false;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];

            if (endOfOptions)
            {
                if (input is not null)
                {
                    error = "expected exactly one input file";
                    return false;
                }
                input = arg;
                continue;
            }

            switch (arg)
            {
                case "-h":
                case "--help":
                    error = null;
                    return false;

                case "--":
                    endOfOptions = true;
                    break;

                case "-o":
                case "--output":
                    if (!TryTakeValue(args, ref i, arg, out output, out error)) return false;
                    break;

                case "-f":
                case "--format":
                    if (!TryTakeValue(args, ref i, arg, out var rawFormat, out error)) return false;
                    format = ReportFormatCatalog.TryParseAlias(rawFormat!);
                    if (format is null)
                    {
                        error = $"unknown report format: {rawFormat}";
                        return false;
                    }
                    break;

                case "--min-lines":
                    if (!TryTakeInt(args, ref i, arg, 3, out minLines, out error)) return false;
                    break;

                case "--max-lines":
                    if (!TryTakeInt(args, ref i, arg, 2, out maxLines, out error)) return false;
                    break;

                case "--preview":
                    if (!TryTakeInt(args, ref i, arg, 0, out preview, out error)) return false;
                    break;

                case "--keep-trivial":
                    keepTrivial = true;
                    break;

                case "--ignore-indent":
                    ignoreIndent = true;
                    break;

                case "--ignore-case":
                    ignoreCase = true;
                    break;

                case "--exit-zero":
                    exitZero = true;
                    break;

                default:
                    if (arg.StartsWith('-'))
                    {
                        error = $"unknown option: {arg}";
                        return false;
                    }
                    if (input is not null)
                    {
                        error = "expected exactly one input file";
                        return false;
                    }
                    input = arg;
                    break;
            }
        }

        if (input is null)
        {
            error = "no input file specified";
            return false;
        }

        if (maxLines < minLines)
        {
            error = "--max-lines cannot be less than --min-lines";
            return false;
        }

        format ??= ReportFormatCatalog.FromExtension(output);

        options = new Options
        {
            InputPath = input,
            OutputPath = output,
            Format = format.Value,
            MinLines = minLines,
            MaxLines = maxLines,
            Preview = preview,
            KeepTrivial = keepTrivial,
            IgnoreIndent = ignoreIndent,
            IgnoreCase = ignoreCase,
            ExitZero = exitZero
        };
        return true;
    }

    private static bool TryTakeValue(string[] args, ref int i, string name, out string? value, out string? error)
    {
        if (i + 1 >= args.Length)
        {
            value = null;
            error = $"{name} requires a value";
            return false;
        }
        value = args[++i];
        error = null;
        return true;
    }

    private static bool TryTakeInt(string[] args, ref int i, string name, int min, out int value, out string? error)
    {
        value = 0;
        if (!TryTakeValue(args, ref i, name, out var raw, out error)) return false;
        if (!int.TryParse(raw, out value) || value < min)
        {
            error = $"{name} expects an integer >= {min}";
            return false;
        }
        return true;
    }
}
