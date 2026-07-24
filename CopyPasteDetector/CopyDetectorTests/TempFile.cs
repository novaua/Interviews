// Copyright (c) 2026 Vitaly German. Licensed under the MIT License.

namespace CopyDetectorTests;

/// <summary>
/// A temp file scoped via IDisposable — deleted with its scope, even if a test
/// creates several of these.
/// </summary>
internal sealed class TempFile : IDisposable
{
    public string Path { get; }

    private TempFile(string path) => Path = path;

    public static TempFile Write(string content)
    {
        string path = System.IO.Path.GetTempFileName();
        File.WriteAllText(path, content);
        return new TempFile(path);
    }

    public void Dispose()
    {
        if (File.Exists(Path))
            File.Delete(Path);
    }
}
