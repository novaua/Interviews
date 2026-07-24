// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

namespace DupLines.Reporting;

/// <summary>Builds a SARIF artifactLocation.uri: a relative path, or a file:// URI as fallback.</summary>
public static class ArtifactUri
{
    public static string For(string path, string? baseDirectory = null)
    {
        string full = Path.GetFullPath(path);
        string relative = Path.GetRelativePath(baseDirectory ?? Directory.GetCurrentDirectory(), full);
        return Build(full, relative);
    }

    /// <summary>
    /// GetRelativePath returns the input unchanged (still absolute) when the paths
    /// share no common root — e.g. different drives on Windows. In that case a
    /// relative path isn't a valid URI (a leading drive letter looks like a scheme),
    /// so a full file:// URI is used instead.
    /// </summary>
    public static string Build(string fullPath, string relativePath)
    {
        if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
            return new Uri(fullPath).AbsoluteUri;

        return relativePath.Replace('\\', '/');
    }
}
