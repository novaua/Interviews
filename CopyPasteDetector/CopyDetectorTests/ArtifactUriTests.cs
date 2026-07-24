// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using DupLines.Reporting;

namespace CopyDetectorTests;

public class ArtifactUriTests
{
    [Test]
    public void Build_ReturnsForwardSlashRelativePath_WhenWithinBaseDirectory()
    {
        string uri = ArtifactUri.Build(@"C:\proj\src\File.cs", @"src\File.cs");

        Assert.That(uri, Is.EqualTo("src/File.cs"));
    }

    [Test]
    public void Build_FallsBackToFileUri_WhenRelativePathEscapesUpward()
    {
        string uri = ArtifactUri.Build(@"C:\other\File.cs", @"..\other\File.cs");

        Assert.That(uri, Does.StartWith("file:///"));
    }

    [Test]
    public void Build_FallsBackToFileUri_WhenPathsShareNoCommonRoot()
    {
        // GetRelativePath returns the absolute path unchanged when the two paths don't
        // share a root (e.g. different drives on Windows) — simulated directly here.
        string uri = ArtifactUri.Build(@"D:\other\File.cs", @"D:\other\File.cs");

        Assert.That(uri, Does.StartWith("file:///"));
        Assert.That(uri, Does.Not.StartWith("D:/"));
    }

    [Test]
    public void For_ComputesRelativePathAgainstGivenBaseDirectory()
    {
        string uri = ArtifactUri.For(@"C:\proj\src\File.cs", @"C:\proj");

        Assert.That(uri, Is.EqualTo("src/File.cs"));
    }

    [Test]
    public void For_ProducesFileUri_WhenBaseDirectoryIsOnADifferentDrive()
    {
        string uri = ArtifactUri.For(@"D:\other\File.cs", @"C:\work");

        Assert.That(uri, Does.StartWith("file:///"));
        Assert.That(uri, Does.Not.StartWith("D:/"));
    }
}
