// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using System.Globalization;
using DupLines;
using DupLines.Reporting;

namespace CopyDetectorTests;

public class TextReportWriterTests
{
    [Test]
    public void Write_FormatsDuplicationRatioWithInvariantCulture()
    {
        using TempFile file = TempFile.Write("A\nB\nC\nD\nA\nB\nC\nE\n");
        CultureInfo original = Thread.CurrentThread.CurrentCulture;
        try
        {
            var options = new Options { InputPath = file.Path };
            SourceDocument document = SourceDocument.Load(file.Path, options);
            IReadOnlyList<CloneClass> classes = new CloneDetector(document, options).Detect();
            var report = new Report(document, classes, options);

            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

            var sw = new StringWriter();
            new TextReportWriter().Write(sw, report);
            string text = sw.ToString();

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

        (int startLine, int endLine) = clone.LineRangeFor(10);

        Assert.That(startLine, Is.EqualTo(11));
        Assert.That(endLine, Is.EqualTo(13));
    }
}
