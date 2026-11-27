using System.IO;
using System.Text.Json;

namespace MyMediaWallpaper;

/// <summary>Persistent local video paths. Missing media remains in the pool for the user to manage.</summary>
internal sealed class VideoPool
{
    private readonly string storagePath;
    private readonly List<string> files = [];
    private readonly IReadOnlyList<string> readOnlyFiles;
    private readonly StringComparer pathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private bool loaded;

    public VideoPool(string storagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);
        this.storagePath = Path.GetFullPath(storagePath);
        readOnlyFiles = files.AsReadOnly();
    }

    public IReadOnlyList<string> Files => readOnlyFiles;

    // A malformed file is reported rather than silently replaced with an empty pool.
    public void Load()
    {
        loaded = false;
        string[]? saved;
        try
        {
            using var stream = File.OpenRead(storagePath);
            saved = JsonSerializer.Deserialize<string[]>(stream);
        }
        catch (FileNotFoundException)
        {
            files.Clear();
            loaded = true;
            return;
        }
        catch (DirectoryNotFoundException)
        {
            files.Clear();
            loaded = true;
            return;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Не удалось прочитать список видео: повреждённый JSON.", ex);
        }

        if (saved == null || saved.Any(path => string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)))
            throw new InvalidDataException("Не удалось прочитать список видео: ожидаются полные пути к файлам.");

        var unique = saved.Distinct(pathComparer).ToArray();
        files.Clear();
        files.AddRange(unique);
        loaded = true;
    }

    public bool Add(string path)
    {
        EnsureLoaded();
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("Требуется полный путь к файлу.", nameof(path));
        string fullPath = Path.GetFullPath(path);
        if (files.Contains(fullPath, pathComparer)) return false;
        files.Add(fullPath);
        return true;
    }

    public bool Remove(string path)
    {
        EnsureLoaded();
        int index = files.FindIndex(item => pathComparer.Equals(item, path));
        if (index < 0) return false;
        files.RemoveAt(index);
        return true;
    }

    public void Save()
    {
        EnsureLoaded();
        string directory = Path.GetDirectoryName(storagePath)!;
        Directory.CreateDirectory(directory);
        string temporaryPath = Path.Combine(directory, "." + Path.GetFileName(storagePath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, files, new JsonSerializerOptions { WriteIndented = true });
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporaryPath, storagePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    public IReadOnlyList<string> AvailableInRandomOrder()
    {
        EnsureLoaded();
        string[] available = files.Where(File.Exists).ToArray();
        Random.Shared.Shuffle(available);
        return available;
    }

    private void EnsureLoaded()
    {
        if (!loaded) throw new InvalidOperationException("Сначала необходимо успешно загрузить список видео.");
    }
}
