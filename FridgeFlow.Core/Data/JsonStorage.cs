using System.Text.Json;
using System.Text.Json.Serialization;
using FridgeFlow.Models;

namespace FridgeFlow.Data;

/// Абстракция хранилища коллекции сущностей.
public interface IRepository<T> where T : Entity
{
    List<T> Items { get; }
    void Save();
}

/// Чтение и запись JSON. Запись атомарная: сначала во временный файл, затем замена основного.
public static class JsonFile
{
    /// Предупреждения о повреждённых файлах, которые покажутся пользователю при запуске.
    public static readonly List<string> Warnings = new();

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static T Read<T>(string path, T fallback) where T : class
    {
        if (!File.Exists(path)) return fallback;
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? fallback;
        }
        catch (JsonException)
        {
            // Повреждённый файл не удаляем: сохраняем копию, чтобы данные можно было восстановить вручную.
            var backup = $"{path}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.bak";
            File.Copy(path, backup);
            Warnings.Add($"Файл {Path.GetFileName(path)} повреждён. Его копия: {Path.GetFileName(backup)}");
            return fallback;
        }
    }

    public static void Write<T>(string path, T value)
    {
        var tmp = path + $".{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
            File.Move(tmp, path, true);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}

public class JsonRepository<T> : IRepository<T> where T : Entity
{
    private readonly string _path;

    public List<T> Items { get; }

    public JsonRepository(string path)
    {
        _path = path;
        Items = JsonFile.Read(path, new List<T>());
    }

    public void Save() => JsonFile.Write(_path, Items);
}
