namespace CopyDetectorTests;

/// <summary>
/// Временный файл, привязанный к своей области видимости через IDisposable —
/// удаляется вместе со скоупом, даже если тест создаёт несколько таких файлов.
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
