// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using System.Security.Cryptography;
using System.Text;

namespace DupLines;

/// <summary>
/// A clone class: one block of lines and every place it occurs. A class, not a
/// pair — 5 copies of one block is one finding, not 10 pairs.
/// </summary>
public sealed class CloneClass
{
    public CloneClass(int length, IReadOnlyList<int> starts)
    {
        Length = length;
        Starts = starts;
    }

    /// <summary>Block length in lines.</summary>
    public int Length { get; }

    /// <summary>Occurrence starts, 0-based line indices, in ascending order.</summary>
    public IReadOnlyList<int> Starts { get; }

    public int Occurrences => Starts.Count;

    /// <summary>How many lines could be removed, keeping a single copy.</summary>
    public int RedundantLines => (Occurrences - 1) * Length;

    /// <summary>1-based line range for the occurrence starting at 0-based index <paramref name="start"/>.</summary>
    public (int StartLine, int EndLine) LineRangeFor(int start) => (start + 1, start + Length);

    /// <summary>Block lines as they appear in the file.</summary>
    public IEnumerable<string> BlockLines(SourceDocument doc)
    {
        for (int i = 0; i < Length; i++)
            yield return doc.RawLines[Starts[0] + i];
    }

    /// <summary>
    /// A stable fingerprint of the block's content — SARIF partialFingerprints,
    /// so a finding isn't treated as new after lines shift elsewhere in the file.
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

    /// <summary>Distinct file lines that are part of at least one clone.</summary>
    public int DuplicatedLines { get; }

    public int TotalOccurrences { get; }
    public int RedundantLines { get; }

    public double DuplicationRatio =>
        Document.LineCount == 0 ? 0 : (double)DuplicatedLines / Document.LineCount;

    public const string ToolName = "duplines";
    public const string ToolVersion = "1.0.0";
}
