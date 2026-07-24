namespace DupLines;

public enum ReportFormat
{
    Text,
    Sarif,
    Json
}

/// <summary>
/// Единый источник истины о поддерживаемых форматах отчёта: алиасы для --format
/// и расширение файла для авто-определения по --output.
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
        string lower = alias.ToLowerInvariant();
        foreach ((ReportFormat format, string[] aliases, _) in Entries)
            if (Array.IndexOf(aliases, lower) >= 0)
                return format;
        return null;
    }

    public static ReportFormat FromExtension(string? path)
    {
        if (path is null) return ReportFormat.Text;

        string ext = Path.GetExtension(path).ToLowerInvariant();
        foreach ((ReportFormat format, _, string? extension) in Entries)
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

    /// <summary>Минимальная длина блока в строках. По условию — больше двух.</summary>
    public int MinLines { get; init; } = 3;

    /// <summary>Предохранитель против вырожденных файлов (тысячи одинаковых строк подряд).</summary>
    public int MaxLines { get; init; } = 5000;

    /// <summary>Не отбрасывать блоки, целиком состоящие из шумовых строк ("}", "});", пустые).</summary>
    public bool KeepTrivial { get; init; }

    /// <summary>Игнорировать ведущие отступы при сравнении.</summary>
    public bool IgnoreIndent { get; init; }

    public bool IgnoreCase { get; init; }

    /// <summary>Всегда возвращать код 0, даже если дубликаты найдены.</summary>
    public bool ExitZero { get; init; }

    /// <summary>Сколько строк блока показывать в текстовом отчёте.</summary>
    public int Preview { get; init; } = 4;

    public static string Usage => """
        duplines — поиск скопированных блоков строк в файле

        Использование:
          duplines <file> [опции]

        Опции:
          -o, --output <path>     записать отчёт в файл (иначе — в stdout)
          -f, --format <fmt>      text | sarif | json   (по умолчанию: text,
                                  либо выводится из расширения --output)
              --min-lines <n>     минимальная длина блока (по умолчанию: 3)
              --max-lines <n>     верхний предел длины блока (по умолчанию: 5000)
              --keep-trivial      не отбрасывать блоки из "}" и пустых строк
              --ignore-indent     не учитывать ведущие отступы
              --ignore-case       сравнивать без учёта регистра
              --preview <n>       строк блока в текстовом отчёте (по умолчанию: 4)
              --exit-zero         не возвращать код 1 при находках
          -h, --help              эта справка

        Коды возврата:
          0  дубликаты не найдены (или --exit-zero)
          1  дубликаты найдены
          2  ошибка в аргументах или при чтении файла
        """;

    public static bool TryParse(string[] args, out Options options, out string? error)
    {
        options = null!;
        error = null;

        string? input = null;
        string? output = null;
        ReportFormat? format = null;
        int minLines = 3;
        int maxLines = 5000;
        int preview = 4;
        bool keepTrivial = false;
        bool ignoreIndent = false;
        bool ignoreCase = false;
        bool exitZero = false;

        bool endOfOptions = false;

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];

            if (endOfOptions)
            {
                if (input is not null)
                {
                    error = "ожидается ровно один входной файл";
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
                    if (!TryTakeValue(args, ref i, arg, out string? rawFormat, out error)) return false;
                    format = ReportFormatCatalog.TryParseAlias(rawFormat!);
                    if (format is null)
                    {
                        error = $"неизвестный формат отчёта: {rawFormat}";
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
                        error = $"неизвестная опция: {arg}";
                        return false;
                    }
                    if (input is not null)
                    {
                        error = "ожидается ровно один входной файл";
                        return false;
                    }
                    input = arg;
                    break;
            }
        }

        if (input is null)
        {
            error = "не указан входной файл";
            return false;
        }

        if (maxLines < minLines)
        {
            error = "--max-lines не может быть меньше --min-lines";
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
            error = $"{name} требует значение";
            return false;
        }
        value = args[++i];
        error = null;
        return true;
    }

    private static bool TryTakeInt(string[] args, ref int i, string name, int min, out int value, out string? error)
    {
        value = 0;
        if (!TryTakeValue(args, ref i, name, out string? raw, out error)) return false;
        if (!int.TryParse(raw, out value) || value < min)
        {
            error = $"{name} ожидает целое число >= {min}";
            return false;
        }
        return true;
    }
}
