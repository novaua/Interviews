// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using DupLines;
using DupLines.Reporting;

namespace CopyDetectorTests;

public class ReportFormatCatalogTests
{
    [TestCase("text", ReportFormat.Text)]
    [TestCase("txt", ReportFormat.Text)]
    [TestCase("sarif", ReportFormat.Sarif)]
    [TestCase("SARIF", ReportFormat.Sarif)]
    [TestCase("json", ReportFormat.Json)]
    public void TryParseAlias_RecognizesKnownAliases(string alias, ReportFormat expected)
    {
        Assert.That(ReportFormatCatalog.TryParseAlias(alias), Is.EqualTo(expected));
    }

    [Test]
    public void TryParseAlias_ReturnsNullForUnknownAlias()
    {
        Assert.That(ReportFormatCatalog.TryParseAlias("yaml"), Is.Null);
    }

    [TestCase("out.sarif", ReportFormat.Sarif)]
    [TestCase("out.json", ReportFormat.Json)]
    [TestCase("out.txt", ReportFormat.Text)]
    [TestCase("out.unknown", ReportFormat.Text)]
    public void FromExtension_InfersFormatFromKnownExtension(string path, ReportFormat expected)
    {
        Assert.That(ReportFormatCatalog.FromExtension(path), Is.EqualTo(expected));
    }

    [Test]
    public void FromExtension_DefaultsToTextWhenPathIsNull()
    {
        Assert.That(ReportFormatCatalog.FromExtension(null), Is.EqualTo(ReportFormat.Text));
    }
}

public class ReportWriterFactoryTests
{
    [Test]
    public void Create_ReturnsMatchingWriterTypePerFormat()
    {
        Assert.That(ReportWriterFactory.Create(ReportFormat.Text), Is.TypeOf<TextReportWriter>());
        Assert.That(ReportWriterFactory.Create(ReportFormat.Json), Is.TypeOf<JsonReportWriter>());
        Assert.That(ReportWriterFactory.Create(ReportFormat.Sarif), Is.TypeOf<SarifReportWriter>());
    }
}
