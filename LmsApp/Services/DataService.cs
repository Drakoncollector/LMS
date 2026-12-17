using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LmsApp.Services;

public class DataService
{
    public string DataDirectory { get; }
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public DataService()
    {
        DataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(DataDirectory);
    }

    public async Task SaveAsync<T>(string fileName, T data, CancellationToken ct = default)
    {
        var path = Path.Combine(DataDirectory, fileName);
        var tmp  = path + ".tmp";
        await using (var fs = File.Create(tmp))
            await JsonSerializer.SerializeAsync(fs, data, Options, ct);
        File.Move(tmp, path, overwrite: true);
    }

    public async Task<T> LoadAsync<T>(string fileName, CancellationToken ct = default) where T : new()
    {
        var path = Path.Combine(DataDirectory, fileName);
        if (!File.Exists(path)) return new T();
        try
        {
            await using var fs = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<T>(fs, Options, ct) ?? new T();
        }
        catch (Exception ex)
        {
            try { File.Copy(path, path + ".bad", true); } catch { }
            throw new IOException(
                $"Ошибка чтения файла {fileName}. Повреждённая копия сохранена как {fileName}.bad",
                ex);
        }
    }
}