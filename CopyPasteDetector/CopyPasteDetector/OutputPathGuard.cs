namespace DupLines;

/// <summary>Защита от того, чтобы --output затёр входной файл.</summary>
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
