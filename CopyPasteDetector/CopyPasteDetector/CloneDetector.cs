// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

namespace DupLines;

/// <summary>
/// Finds maximal repeated blocks of lines.
///
/// Idea: group positions by line id (level L = 1), then split each group by
/// the id of the following line (L = 2), and so on. Each node of this tree is
/// a block of length L, occurring as many times as there are positions in the
/// group. Groups of size 1 die immediately.
///
/// A finding is reported when the block is maximal:
///   * to the right — not all occurrences are followed by the same line
///     (otherwise the real finding lives deeper, at L+1);
///   * to the left — not all occurrences are preceded by the same line
///     (otherwise the real finding was one level up and includes this line).
/// This is the same criterion as left-diverse LCP intervals in a suffix array,
/// so nested fragments of one large clone never end up in the report for free.
///
/// Complexity: O(sum of group sizes) ~ O(n) on real code;
/// worst case O(n * L_max) on periodic files, which is what --max-lines guards against.
/// </summary>
public sealed class CloneDetector
{
    private readonly SourceDocument _doc;
    private readonly Options _options;

    public CloneDetector(SourceDocument doc, Options options)
    {
        _doc = doc;
        _options = options;
    }

    public IReadOnlyList<CloneClass> Detect()
    {
        var found = new List<CloneClass>();

        int n = _doc.LineCount;
        int[] ids = _doc.Ids;
        if (n < _options.MinLines * 2) return found;

        var work = new Stack<(List<int> Positions, int Length)>();

        // Level 1: all positions, grouped by line id.
        var initial = new Dictionary<int, List<int>>();
        for (int i = 0; i < n; i++)
        {
            if (!initial.TryGetValue(ids[i], out List<int>? bucket))
            {
                bucket = new List<int>();
                initial.Add(ids[i], bucket);
            }
            bucket.Add(i);
        }

        foreach (List<int> bucket in initial.Values)
            if (bucket.Count >= 2)
                work.Push((bucket, 1));

        var next = new Dictionary<int, List<int>>();

        while (work.Count > 0)
        {
            (List<int> positions, int length) = work.Pop();

            // Split the group by the next line. Positions within buckets stay in
            // ascending order because the source list is already ordered.
            next.Clear();
            int reachedEof = 0;

            foreach (int p in positions)
            {
                int q = p + length;
                if (q >= n)
                {
                    reachedEof++;
                    continue;
                }
                if (!next.TryGetValue(ids[q], out List<int>? bucket))
                {
                    bucket = new List<int>();
                    next.Add(ids[q], bucket);
                }
                bucket.Add(p);
            }

            bool rightMaximal = next.Count != 1 || reachedEof > 0;

            if (length >= _options.MinLines && rightMaximal && IsLeftMaximal(positions))
            {
                List<int> occurrences = SelectNonOverlapping(positions, length);

                if (occurrences.Count >= 2 && (_options.KeepTrivial || !IsAllTrivial(occurrences[0], length)))
                    found.Add(new CloneClass(length, occurrences));
            }

            if (length >= _options.MaxLines) continue;

            foreach (List<int> bucket in next.Values)
                if (bucket.Count >= 2)
                    work.Push((bucket, length + 1));
        }

        return found
            .OrderByDescending(c => c.Length)
            .ThenByDescending(c => c.Occurrences)
            .ThenBy(c => c.Starts[0])
            .ToList();
    }

    /// <summary>
    /// A block is left-maximal when its occurrences don't all share the same
    /// preceding line. The start of the file counts as a unique predecessor —
    /// there's nowhere left to extend.
    /// </summary>
    private bool IsLeftMaximal(List<int> positions)
    {
        int[] ids = _doc.Ids;

        if (positions[0] == 0) return true;
        int reference = ids[positions[0] - 1];

        for (int i = 1; i < positions.Count; i++)
        {
            int p = positions[i];
            if (p == 0) return true;
            if (ids[p - 1] != reference) return true;
        }
        return false;
    }

    /// <summary>
    /// Periodic repeats (one line repeated many times) produce overlapping
    /// occurrences. Greedily keep the largest non-overlapping subset.
    /// </summary>
    private static List<int> SelectNonOverlapping(List<int> positions, int length)
    {
        var result = new List<int>(positions.Count) { positions[0] };
        int lastEnd = positions[0] + length;

        for (int i = 1; i < positions.Count; i++)
        {
            if (positions[i] >= lastEnd)
            {
                result.Add(positions[i]);
                lastEnd = positions[i] + length;
            }
        }
        return result;
    }

    private bool IsAllTrivial(int start, int length)
    {
        bool[] trivial = _doc.Trivial;
        for (int i = 0; i < length; i++)
            if (!trivial[start + i])
                return false;
        return true;
    }
}
