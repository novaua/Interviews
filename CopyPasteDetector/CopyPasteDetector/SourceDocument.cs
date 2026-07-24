namespace DupLines;

/// <summary>
/// Файл, подготовленный к анализу: исходные строки для отчёта плюс массив
/// целочисленных идентификаторов нормализованных строк для сравнения.
/// Дальше алгоритм работает не с текстом, а с int[] — сравнение за O(1).
/// </summary>
public sealed class SourceDocument
{
    private SourceDocument(
        string path,
        string[] rawLines,
        string[] normalizedLines,
        int[] ids,
        bool[] trivial,
        int distinctLines)
    {
        Path = path;
        RawLines = rawLines;
        NormalizedLines = normalizedLines;
        Ids = ids;
        Trivial = trivial;
        DistinctLines = distinctLines;
    }

    public string Path { get; }

    /// <summary>Строки как в файле (за вычетом хвостовых пробелов) — для вывода.</summary>
    public string[] RawLines { get; }

    /// <summary>Строки после нормализации — для отпечатков блоков.</summary>
    public string[] NormalizedLines { get; }

    /// <summary>Ids[i] == Ids[j] тогда и только тогда, когда строки i и j совпадают после нормализации.</summary>
    public int[] Ids { get; }

    /// <summary>Строка не несёт смысла сама по себе: пустая, только пунктуация, короче 3 символов.</summary>
    public bool[] Trivial { get; }

    public int DistinctLines { get; }

    public int LineCount => Ids.Length;

    public static SourceDocument Load(string path, Options options)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"файл не найден: {path}");

        // ReadAllLines сам разбирает и \n, и \r\n — нормализация переводов строк бесплатна.
        string[] rawLines = File.ReadAllLines(path);

        int n = rawLines.Length;
        var normalized = new string[n];
        var ids = new int[n];
        var trivial = new bool[n];

        var interner = new Dictionary<string, int>(
            capacity: n,
            comparer: options.IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

        for (int i = 0; i < n; i++)
        {
            string raw = rawLines[i].TrimEnd();
            rawLines[i] = raw;

            string key = options.IgnoreIndent ? raw.TrimStart() : raw;
            normalized[i] = key;

            if (!interner.TryGetValue(key, out int id))
            {
                id = interner.Count;
                interner.Add(key, id);
            }
            ids[i] = id;
            trivial[i] = IsTrivial(key);
        }

        return new SourceDocument(path, rawLines, normalized, ids, trivial, interner.Count);
    }

    /// <summary>
    /// Шумовые строки — главный источник ложных срабатываний: закрывающие скобки,
    /// пустые строки, одиночные ключевые символы. Блок, состоящий только из них,
    /// не является копипастой в содержательном смысле.
    /// </summary>
    private static bool IsTrivial(string normalizedLine)
    {
        string t = normalizedLine.Trim();
        if (t.Length == 0) return true;
        if (t.Length < 3) return true;

        foreach (char c in t)
            if (char.IsLetterOrDigit(c))
                return false;

        return true;
    }
}
