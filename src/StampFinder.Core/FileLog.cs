namespace StampFinder.Core;

/// <summary>Append-only text log that keeps one previous file once the size limit is reached.</summary>
public sealed class FileLog
{
    private readonly string _path;
    private readonly long _maxBytes;

    public FileLog(string path, long maxBytes)
    {
        _path = path;
        _maxBytes = maxBytes;
    }

    public void Append(string line)
    {
        var info = new FileInfo(_path);
        if (info.Exists && info.Length > _maxBytes) File.Move(_path, _path + ".1", overwrite: true);
        File.AppendAllText(_path, line + Environment.NewLine);
    }
}
