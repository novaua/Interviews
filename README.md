# Interview Task Solutions

Solutions to coding tasks given during interviews for Software Developer
positions. Each task lives in its own folder with a self-contained README,
build instructions and notes on how the task statement was interpreted.

Tasks are stated in my own words: they were given verbally, so what follows is a
formalization rather than a quotation.

| #    | Task                                               | Folder                                   | Stack        |
| ---- | -------------------------------------------------- | ---------------------------------------- | ------------ |
| 1    | Copy-paste detector for source code and text files | [`CopyPasteDetector`](CopyPasteDetector) | .NET 10 / C# |

---

## 1. Copy-paste detector

**Folder:** [`CopyPasteDetector`](CopyPasteDetector)
**Stack:** .NET 10, C#, no external dependencies

### Problem

Given a text file of `n` lines, find every block of consecutive lines that is
copy-pasted within the file.

A **duplicated block** is a sequence of `k` consecutive lines that occurs at two
or more distinct positions in the file, where the corresponding lines at every
position are identical and `k >= 2`.

Report each duplicated block once, together with all positions where it occurs.

**Input:** the path to one text file.

**Output:** for every duplicated block — its length in lines and the line range
of each occurrence.

### Example

```
 1  using System;
 2
 3  void ProcessOrder(Order x)
 4  {
 5      Log("start");
 6      Validate(x);
 7      Save(x);
 8  }
 9
10  void ProcessRefund(Order x)
11  {
12      Log("start");
13      Validate(x);
14      Save(x);
15  }
```

Expected output:

```
5 lines x 2 occurrences: 4-8, 11-15
```

Lines 5-7 and 12-14 are identical, but so are the braces around them, so the
duplicated block is 4-8 and 11-15. Only this maximal block is reported: its
sub-blocks (5-7, 4-7, 6-8, ...) are duplicated too, but reporting them would add
nothing. Lines 3 and 10 differ, so the block cannot grow further.

### Constraints and definitions

1. **Exact matches only.** Lines must be identical. Renamed identifiers,
   changed literals or reformatted code do not count.
2. **Minimum block length is 2.** A single repeated line is not a copy-paste.
3. **Maximal blocks only.** If a block of `k` lines is duplicated, its
   sub-blocks are not reported separately.
4. **Occurrences are grouped.** A block appearing `m` times is one result with
   `m` locations, not `m(m-1)/2` pairs.
5. **Occurrences do not overlap.** For a periodically repeating block, report a
   maximal set of non-overlapping occurrences.

### Points the spoken statement left open

- **"Exact"** — implemented as byte-identical after normalizing line endings and
  stripping trailing whitespace. A block that survives a `CRLF` → `LF`
  conversion or a stray trailing space is still a copy-paste; anything looser
  (renamed identifiers, reformatting) is a type-2 clone and out of scope.
- **"Two or more lines"** — the minimum is 2, which is the default. On real
  source code a threshold of 2 is noisy, so it is a flag: `--min-lines 5` is the
  setting I would actually use.
- **"The same as the previous lines"** — read as *anywhere else in the file*,
  not only immediately preceding. A block repeated at lines 10 and 400 is a
  copy-paste by any reasonable definition; the adjacency-only reading would make
  the tool useless.

### Relation to known problems

This is LeetCode 1044, *Longest Duplicate Substring*, generalized along two axes:
characters become lines, and "return one longest repeat" becomes "return all
maximal repeats, grouped by class".

The second generalization is the substantive one. When the answer is a single
scalar you can binary-search the block length and Rabin-Karp each candidate,
because "a repeat of length `>= L` exists" is monotonic in `L`. Asking for every
maximal block at every length removes that monotonicity, which is what forces
either a suffix array with left-diverse LCP intervals or the group-partitioning
used here.

Note that 1044 permits overlapping occurrences; constraint 5 above does not.

Closest relatives: 1062 *Longest Repeating Substring* (same problem, length
only) and 187 *Repeated DNA Sequences*, which does report all repeats, but only
for a fixed window length of 10.

### Follow-ups

Natural extensions, none of which change the core algorithm:

- Detect duplication **across** files rather than within one.
- Detect type-2 clones (renamed identifiers) by normalizing through a lexer.
- Achieve `O(n)` worst-case time, including on degenerate inputs.

### Solution

Finds maximal exact duplicated blocks of lines (type-1 clones) and reports them
as SARIF 2.1.0, JSON, or plain text.

Lines are interned into an `int[]`, so comparison is integer equality and the
problem size is the line count rather than the byte count. Positions are grouped
by line id, then each group is split by the id of the following line, and so on;
a group of size 1 dies immediately. A block is reported only when it cannot be
extended left or right across all of its occurrences — the same left-diverse
maximality criterion used for LCP intervals of a suffix array, without needing to
build one. Linear in the number of lines on real input.

Reporting is SARIF 2.1.0 because GitHub Code Scanning, Azure DevOps and the
VS Code SARIF Viewer ingest it without conversion, which makes the tool usable
as a CI step rather than a one-off script.

### Build and run

Requires the .NET 10 SDK.

```bash
cd CopyPasteDetector
dotnet run -- path/to/file.cs
dotnet run -- path/to/file.cs --min-lines 5 -o clones.sarif
```

Exit codes: `0` clean, `1` duplicates found, `2` error.

Full options and design notes: [`CopyPasteDetector/README.md`](CopyPasteDetector/README.md)