namespace DupLines.Reporting;

/// <summary>Строит SARIF artifactLocation.uri: относительный путь, либо file:// URI как запасной вариант.</summary>
public static class ArtifactUri
{
    public static string For(string path, string? baseDirectory = null)
    {
        string full = Path.GetFullPath(path);
        string relative = Path.GetRelativePath(baseDirectory ?? Directory.GetCurrentDirectory(), full);
        return Build(full, relative);
    }

    /// <summary>
    /// GetRelativePath возвращает вход без изменений (путь остаётся абсолютным), когда
    /// пути не имеют общего корня — например, разные диски в Windows. В этом случае
    /// относительный путь непригоден как URI (ведущая буква диска похожа на схему),
    /// поэтому используется полноценный file:// URI.
    /// </summary>
    public static string Build(string fullPath, string relativePath)
    {
        if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
            return new Uri(fullPath).AbsoluteUri;

        return relativePath.Replace('\\', '/');
    }
}
