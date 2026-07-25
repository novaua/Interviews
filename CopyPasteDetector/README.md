# Copy paste detector for a source code and a text file.

Finds exact ("as-is") duplicated blocks of lines in a file (type-1 clones) and
reports them as SARIF 2.1.0, JSON, or plain text to the console.

## Build and run

```bash
dotnet build -c Release
dotnet run -- Program.cs
dotnet run -- src/Service.cs --min-lines 5 -o clones.sarif
```

Or a single output file:

```bash
dotnet publish -c Release -r win-x64 --self-contained false
```

## Usage

```
duplines <file> [options]

  -o, --output <path>     write the report to a file (otherwise stdout)
  -f, --format <fmt>      text | sarif | json (default is inferred from
                          --output's extension, otherwise text)
      --min-lines <n>     minimum block length, default 3
      --max-lines <n>     upper bound on block length, default 5000
      --keep-trivial      don't drop blocks of "}", "});" and empty lines
      --ignore-indent     ignore leading indentation
      --ignore-case       compare case-insensitively
      --preview <n>       block lines shown in the text report, default 4
      --exit-zero         don't return exit code 1 on findings
```

Exit codes: `0` — clean, `1` — duplicates found, `2` — error. Works as a CI
step without extra wrapping.

## Why SARIF

SARIF 2.1.0 is the OASIS standard for static analysis results. A `.sarif`
file is accepted without conversion by GitHub Code Scanning (`upload-sarif`),
Azure DevOps, VS Code (SARIF Viewer extension), ReSharper CLI.

Each clone class is one `result` with multiple `locations`. The spec allows
multiple locations for one finding when the fix requires editing every
location at once — copy-paste is exactly that case. `partialFingerprints`
holds a SHA-256 of the normalized block, so a line shift earlier in the file
doesn't turn an old finding into a new one.

Example CI step:

```yaml
- run: dotnet run --project tools/duplines -- src/Service.cs -o clones.sarif --exit-zero
- uses: github/codeql-action/upload-sarif@v3
  with:
    sarif_file: clones.sarif
```

## Algorithm

1. **Line interning.** The file is turned into an `int[]`: lines that are
   equal after normalization get the same id. From then on, line comparison
   is integer comparison in O(1), and the problem size is the number of
   lines, not bytes.

2. **Recursive group splitting.** Positions are grouped by line id (blocks of
   length 1), then each group is split by the id of the next line (length 2),
   and so on. Groups of a single position die immediately. A tree node is a
   block of length `L` occurring as many times as there are positions in the
   group.

3. **Maximality criterion.** A finding is reported only if the block can't be
   extended:
   - *right* — not all occurrences are followed by the same line;
   - *left* — not all occurrences are preceded by the same line.

   This is the same criterion as left-diverse LCP intervals in a suffix
   array, without actually building one. A side effect: nested fragments of
   a larger clone never end up in the report on their own — no separate
   nesting suppression is needed.

4. **Non-overlapping occurrences.** Periodic repeats produce overlapping
   occurrences; the largest non-overlapping set is kept greedily.

5. **Noise filter.** A block made entirely of empty lines, `}`, `});` and
   other lines with no letters or digits is dropped: formally a repeat,
   but not a meaningful one.

Complexity on real code is linear in the number of lines. Worst case is
`O(n · L_max)` on degenerate files (thousands of identical lines in a row),
which is what `--max-lines` exists for.

## What's deliberately not done

- **Single file only.** Cross-file search would mean concatenating files into
  one id array with a unique separator between them (so a block can't cross
  a boundary), plus mapping a global line index back to a (file, line) pair.
  The detector core wouldn't need to change.
- **Type-1 only.** Clones with renamed identifiers (type-2) need
  normalization through a language lexer: names → `$id`, literals → `$lit`.
  Pluggable as a replacement for the normalization step in `SourceDocument`;
  the algorithm stays the same.
