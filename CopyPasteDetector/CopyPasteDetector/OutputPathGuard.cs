// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

namespace DupLines;

/// <summary>Guards against --output overwriting the input file.</summary>
public static class OutputPathGuard
{
    public static bool ConflictsWithInput(string inputPath, string outputPath)
    {
        StringComparison comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return string.Equals(Path.GetFullPath(outputPath), Path.GetFullPath(inputPath), comparison);
    }
}
