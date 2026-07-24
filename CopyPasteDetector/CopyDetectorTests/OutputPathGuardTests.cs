// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

using DupLines;

namespace CopyDetectorTests;

public class OutputPathGuardTests
{
    [Test]
    public void ConflictsWithInput_SamePath_ReturnsTrue()
    {
        using TempFile file = TempFile.Write("A\nB\nC\n");

        Assert.That(OutputPathGuard.ConflictsWithInput(file.Path, file.Path), Is.True);
    }

    [Test]
    public void ConflictsWithInput_DifferentPaths_ReturnsFalse()
    {
        Assert.That(OutputPathGuard.ConflictsWithInput(@"C:\a\in.cs", @"C:\a\out.sarif"), Is.False);
    }

    [Test]
    public void ConflictsWithInput_RelativeAndAbsoluteFormsOfSamePath_ReturnTrue()
    {
        string full = Path.GetFullPath("same.cs");
        Assert.That(OutputPathGuard.ConflictsWithInput("same.cs", full), Is.True);
    }

    [Test]
    public void ConflictsWithInput_CaseInsensitiveOnWindows()
    {
        if (!OperatingSystem.IsWindows())
            Assert.Ignore("Case-insensitive path comparison only applies on Windows.");

        Assert.That(OutputPathGuard.ConflictsWithInput(@"C:\a\File.cs", @"C:\a\FILE.cs"), Is.True);
    }
}
