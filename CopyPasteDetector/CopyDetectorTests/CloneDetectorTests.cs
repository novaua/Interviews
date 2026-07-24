// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using DupLines;

namespace CopyDetectorTests;

public class CloneDetectorTests
{
    [Test]
    public void Detect_FindsDuplicateBlockMadeOfShortLines()
    {
        // Regression test: a block of single-character lines must not be treated as
        // "trivial noise" just because each line is short — only lines with no
        // letters/digits at all are noise.
        using TempFile file = TempFile.Write("A\nB\nC\nD\nA\nB\nC\nE\n");
        var options = new Options { InputPath = file.Path };
        SourceDocument document = SourceDocument.Load(file.Path, options);

        IReadOnlyList<CloneClass> classes = new CloneDetector(document, options).Detect();

        Assert.That(classes, Has.Count.EqualTo(1));
        Assert.That(classes[0].Length, Is.EqualTo(3));
        Assert.That(classes[0].Starts, Is.EqualTo(new[] { 0, 4 }));
    }

    [Test]
    public void Detect_StillIgnoresPurePunctuationBlocksByDefault()
    {
        // The noise filter itself (no letters/digits at all) must still work after
        // removing the overly broad "length < 3" short-circuit.
        using TempFile file = TempFile.Write("}\n);\n\nX\n}\n);\n\nY\n");
        var options = new Options { InputPath = file.Path };
        SourceDocument document = SourceDocument.Load(file.Path, options);

        IReadOnlyList<CloneClass> classes = new CloneDetector(document, options).Detect();

        Assert.That(classes, Is.Empty);
    }

    [Test]
    public void Detect_KeepTrivialIncludesPunctuationOnlyBlocks()
    {
        using TempFile file = TempFile.Write("}\n);\n\nX\n}\n);\n\nY\n");
        var options = new Options { InputPath = file.Path, KeepTrivial = true };
        SourceDocument document = SourceDocument.Load(file.Path, options);

        IReadOnlyList<CloneClass> classes = new CloneDetector(document, options).Detect();

        Assert.That(classes, Has.Count.EqualTo(1));
        Assert.That(classes[0].Starts, Is.EqualTo(new[] { 0, 4 }));
    }
}
