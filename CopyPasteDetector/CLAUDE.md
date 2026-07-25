# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

`duplines` — a .NET 10 CLI tool that detects copy-pasted (type-1 clone) blocks of
lines within a single source file and reports them as text, JSON, or SARIF 2.1.0
(consumable directly by GitHub Code Scanning, Azure DevOps, VS Code SARIF Viewer,
ReSharper CLI). README.md has the full spec, algorithm write-up, and rationale —
read it for detail beyond this file.

## Commands

```bash
dotnet build -c Release
dotnet run -- <file> [options]
dotnet run -- Program.cs --min-lines 5 -o clones.sarif
dotnet publish -c Release -r win-x64 --self-contained false
```

Tests live in `CopyDetectorTests/` (NUnit), referencing `CopyPasteDetector.csproj`
directly. Run with `dotnet test`.

Key CLI flags (see `Options.cs` for the authoritative list): `--min-lines`,
`--max-lines`, `--keep-trivial`, `--ignore-indent`, `--ignore-case`, `--preview`,
`--exit-zero`, `-f/--format text|sarif|json`, `-o/--output <path>`.

Exit codes: `0` clean, `1` clones found, `2` argument/read error — designed to be
used as a CI step without extra wrapping.

## Architecture

Pipeline, one file → one report, wired together in `Program.cs`:

1. **`SourceDocument.LoadAsync`** (`SourceDocument.cs`) reads the file and interns each
   line (after normalization — trailing whitespace always stripped, plus optional
   `--ignore-indent`/`--ignore-case`) into an `int[] Ids`. From this point on the
   algorithm never looks at text again — line comparison is `int` equality, O(1).
   Also precomputes a `bool[] Trivial` mask for noise lines (empty, `}`, `});`,
   anything with no letters/digits or under 3 chars).

2. **`CloneDetector.Detect`** (`CloneDetector.cs`) finds maximal repeated blocks
   over `Ids`. Core idea: group line positions by id (blocks of length 1), then
   recursively split each group by the *next* line's id (length 2, 3, …) — a
   group's size is how many times that block occurs; groups of size 1 die
   immediately. A block is only reported if it's maximal both directions (can't
   extend right — not all occurrences share the same next line; can't extend left
   — not all occurrences share the same previous line). This is the same
   left-diverse-LCP-interval criterion used with suffix arrays, achieved without
   building one — and it means nested fragments of a larger clone never get
   reported on their own. Overlapping occurrences (from periodic repeats) are
   resolved greedily to a non-overlapping set. `--max-lines` bounds the
   worst-case `O(n · L_max)` blowup on degenerate files (e.g. thousands of
   identical lines in a row).

3. **`CloneClass`** (`CloneClass.cs`) is one clone *class* (a block + all its
   occurrences), not a pairing — 5 copies of a block is one finding, not 10 pairs.
   `Report` aggregates classes into file-level stats (duplicated lines,
   duplication ratio, redundant lines).

4. **Report writers** (`TextReportWriter.cs`, `JsonReportWriter.cs`,
   `SarifReportWriter.cs`) all implement `IReportWriter.WriteAsync(TextWriter, Report)`
   and are selected in `Program.cs` based on `Options.Format` (explicit `-f`, else
   inferred from `--output`'s extension, else text). SARIF output caps at 64
   locations per result and attaches a SHA-256 fingerprint of the normalized
   block content (`CloneClass.Fingerprint`) as `partialFingerprints`, so a finding
   survives unrelated line shifts elsewhere in the file across CI runs.

## Language

English only — comments, strings, and documentation, including error messages,
CLI help text, report output, and README.md. New comments: keep them short, low
verbosity — only explain non-obvious *why*, not *what*.

## Deliberate scope limits (see README "What's deliberately not done")

- **Single file only.** No cross-file detection. Extending to multi-file would
  mean concatenating files into one id array with a unique separator between
  them (so blocks can't cross file boundaries) plus a global-line→(file, line)
  mapping — the detector core wouldn't need to change.
- **Type-1 clones only** (exact match after whitespace/case normalization). No
  type-2 (renamed identifiers) support — that would require a language lexer to
  normalize identifiers → `$id` and literals → `$lit`, plugged in as a
  replacement for the normalization step in `SourceDocument`; the detection
  algorithm itself would stay the same.
