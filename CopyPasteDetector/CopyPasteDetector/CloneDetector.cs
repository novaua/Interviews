namespace DupLines;

/// <summary>
/// Поиск максимальных повторов блоков строк.
///
/// Идея: группируем позиции по идентификатору строки (уровень L = 1), затем
/// каждую группу разбиваем по идентификатору следующей строки (L = 2), и так далее.
/// Каждый узел этого дерева — блок длины L, встречающийся столько раз, сколько
/// позиций в группе. Группы размером 1 отмирают сразу.
///
/// Находка репортится, если блок максимален:
///   * справа — не все вхождения продолжаются одной и той же строкой
///     (иначе настоящая находка живёт глубже, на L+1);
///   * слева — не всем вхождениям предшествует одна и та же строка
///     (иначе настоящая находка была на уровень выше и включает эту строку).
/// Это тот же критерий, что у left-diverse LCP-интервалов в суффиксном массиве,
/// поэтому вложенные фрагменты одного большого клона не попадают в отчёт даром.
///
/// Сложность: O(суммы размеров групп) ~ O(n) на реальном коде;
/// худший случай O(n * L_max) на периодических файлах, чем и оправдан --max-lines.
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

        // Уровень 1: все позиции, сгруппированные по идентификатору строки.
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

            // Разбиваем группу по следующей строке. Позиции внутри бакетов
            // остаются упорядоченными по возрастанию, так как исходный список упорядочен.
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
    /// Блок левомаксимален, если предшествующие строки у вхождений различаются.
    /// Начало файла считается уникальным предшественником: расширять влево там некуда.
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
    /// Периодические повторы (одна строка, повторённая много раз) дают вхождения,
    /// налезающие друг на друга. Жадно оставляем максимальный непересекающийся набор.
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
