using System.Security.Cryptography;
using System.Text;

namespace DupLines;

/// <summary>
/// Класс клонов: один блок строк и все места, где он встречается.
/// Именно класс, а не пара — 5 копий одного блока это одна находка, а не 10 пар.
/// </summary>
public sealed class CloneClass
{
    public CloneClass(int length, IReadOnlyList<int> starts)
    {
        Length = length;
        Starts = starts;
    }

    /// <summary>Длина блока в строках.</summary>
    public int Length { get; }

    /// <summary>Начала вхождений, индексы строк с нуля, по возрастанию.</summary>
    public IReadOnlyList<int> Starts { get; }

    public int Occurrences => Starts.Count;

    /// <summary>Сколько строк можно было бы убрать, оставив одну копию.</summary>
    public int RedundantLines => (Occurrences - 1) * Length;

    /// <summary>1-based диапазон строк для вхождения, начинающегося с нулевого индекса <paramref name="start"/>.</summary>
    public (int StartLine, int EndLine) LineRangeFor(int start) => (start + 1, start + Length);

    /// <summary>Строки блока как в файле.</summary>
    public IEnumerable<string> BlockLines(SourceDocument doc)
    {
        for (int i = 0; i < Length; i++)
            yield return doc.RawLines[Starts[0] + i];
    }

    /// <summary>
    /// Стабильный отпечаток содержимого блока — SARIF partialFingerprints,
    /// чтобы находка не считалась новой после сдвига строк в файле.
    /// </summary>
    public string Fingerprint(SourceDocument doc)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < Length; i++)
            sb.Append(doc.NormalizedLines[Starts[0] + i]).Append('\n');

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(hash, 0, 16).ToLowerInvariant();
    }
}

public sealed class Report
{
    public Report(SourceDocument document, IReadOnlyList<CloneClass> classes, Options options)
    {
        Document = document;
        Classes = classes;
        Options = options;

        var covered = new HashSet<int>();
        foreach (CloneClass c in classes)
            foreach (int start in c.Starts)
                for (int i = 0; i < c.Length; i++)
                    covered.Add(start + i);

        DuplicatedLines = covered.Count;
        TotalOccurrences = classes.Sum(c => c.Occurrences);
        RedundantLines = classes.Sum(c => c.RedundantLines);
    }

    public SourceDocument Document { get; }
    public IReadOnlyList<CloneClass> Classes { get; }
    public Options Options { get; }

    /// <summary>Уникальные строки файла, задействованные хотя бы в одном клоне.</summary>
    public int DuplicatedLines { get; }

    public int TotalOccurrences { get; }
    public int RedundantLines { get; }

    public double DuplicationRatio =>
        Document.LineCount == 0 ? 0 : (double)DuplicatedLines / Document.LineCount;

    public const string ToolName = "duplines";
    public const string ToolVersion = "1.0.0";
}
