// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

namespace DupLines;

/// <summary>
/// A file prepared for analysis: raw lines for reporting plus an array of
/// integer ids for the normalized lines used for comparison. From here on
/// the algorithm works with int[], not text — comparison is O(1).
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

    /// <summary>Lines as they appear in the file (minus trailing whitespace) — used for output.</summary>
    public string[] RawLines { get; }

    /// <summary>Lines after normalization — used for block fingerprints.</summary>
    public string[] NormalizedLines { get; }

    /// <summary>Ids[i] == Ids[j] iff lines i and j are equal after normalization.</summary>
    public int[] Ids { get; }

    /// <summary>Whether the line carries no meaning on its own: empty or punctuation-only.</summary>
    public bool[] Trivial { get; }

    public int DistinctLines { get; }

    public int LineCount => Ids.Length;

    public static async Task<SourceDocument> LoadAsync(string path, Options options)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"file not found: {path}");

        // ReadAllLinesAsync handles both \n and \r\n — line-ending normalization is free.
        var rawLines = await File.ReadAllLinesAsync(path);

        var n = rawLines.Length;
        var normalized = new string[n];
        var ids = new int[n];
        var trivial = new bool[n];

        var interner = new Dictionary<string, int>(
            capacity: n,
            comparer: options.IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

        for (var i = 0; i < n; i++)
        {
            var raw = rawLines[i].TrimEnd();
            rawLines[i] = raw;

            var key = options.IgnoreIndent ? raw.TrimStart() : raw;
            normalized[i] = key;

            if (!interner.TryGetValue(key, out var id))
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
    /// Noise lines are the main source of false positives: closing braces, empty
    /// lines, lone punctuation. A block made up of only these isn't a meaningful
    /// copy-paste finding.
    /// </summary>
    private static bool IsTrivial(string normalizedLine)
    {
        var t = normalizedLine.Trim();
        if (t.Length == 0) return true;

        foreach (var c in t)
            if (char.IsLetterOrDigit(c))
                return false;

        return true;
    }
}
