// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using System.Globalization;
using DupLines;
using DupLines.Reporting;

namespace CopyDetectorTests;

public class TextReportWriterTests
{
    [Test]
    public async Task Write_FormatsDuplicationRatioWithInvariantCulture()
    {
        using var file = TempFile.Write("A\nB\nC\nD\nA\nB\nC\nE\n");
        var original = Thread.CurrentThread.CurrentCulture;
        try
        {
            var options = new Options { InputPath = file.Path };
            var document = await SourceDocument.LoadAsync(file.Path, options);
            var classes = new CloneDetector(document, options).Detect();
            var report = new Report(document, classes, options);

            // Any comma-decimal culture works here; ru-RU is used as a deterministic,
            // language-neutral stand-in — the point is CurrentCulture must not leak in.
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

            var sw = new StringWriter();
            await new TextReportWriter().WriteAsync(sw, report);
            var text = sw.ToString();

            Assert.That(text, Does.Contain("75.0%"));
            Assert.That(text, Does.Not.Contain("75,0%"));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = original;
        }
    }
}

public class CloneClassTests
{
    [Test]
    public void LineRangeFor_Converts0BasedStartTo1BasedInclusiveRange()
    {
        var clone = new CloneClass(3, new List<int> { 10 });

        (var startLine, var endLine) = clone.LineRangeFor(10);

        Assert.That(startLine, Is.EqualTo(11));
        Assert.That(endLine, Is.EqualTo(13));
    }
}
