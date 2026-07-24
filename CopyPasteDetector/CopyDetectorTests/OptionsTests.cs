// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using DupLines;

namespace CopyDetectorTests;

public class OptionsTests
{
    [Test]
    public void TryParse_RejectsMinLinesBelowThree()
    {
        var ok = Options.TryParse(["file.cs", "--min-lines", "2"], out _, out var error);

        Assert.That(ok, Is.False);
        Assert.That(error, Does.Contain(">= 3"));
    }

    [Test]
    public void TryParse_AcceptsMinLinesThree()
    {
        var ok = Options.TryParse(["file.cs", "--min-lines", "3"], out var options, out var error);

        Assert.That(ok, Is.True);
        Assert.That(error, Is.Null);
        Assert.That(options.MinLines, Is.EqualTo(3));
    }

    [Test]
    public void TryParse_DoubleDashAllowsDashPrefixedFilename()
    {
        var ok = Options.TryParse(["--", "-legacy.cs"], out var options, out var error);

        Assert.That(ok, Is.True);
        Assert.That(error, Is.Null);
        Assert.That(options.InputPath, Is.EqualTo("-legacy.cs"));
    }

    [Test]
    public void TryParse_WithoutDoubleDashRejectsDashPrefixedFilename()
    {
        var ok = Options.TryParse(["-legacy.cs"], out _, out var error);

        Assert.That(ok, Is.False);
        Assert.That(error, Does.Contain("unknown option"));
    }

    [Test]
    public void TryParse_DoubleDashStopsConsumingOptionsAfterward()
    {
        var ok = Options.TryParse(["--", "--keep-trivial"], out var options, out var error);

        Assert.That(ok, Is.True);
        Assert.That(error, Is.Null);
        Assert.That(options.InputPath, Is.EqualTo("--keep-trivial"));
        Assert.That(options.KeepTrivial, Is.False);
    }
}
