using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using ToDoList.Models;

namespace ToDoList.Services;

public static class DataService
{
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ToDoList");

    private static readonly string TodosFilePath = Path.Combine(DataDirectory, "data.json");
    private static readonly string SettingsFilePath = Path.Combine(DataDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static Timer? _debounceTimer;
    private static readonly object _lock = new();

    private static void EnsureDirectoryExists()
    {
        if (!Directory.Exists(DataDirectory))
        {
            Directory.CreateDirectory(DataDirectory);
        }
    }

    public static List<TodoItem> LoadTodos()
    {
        try
        {
            if (!File.Exists(TodosFilePath))
                return new List<TodoItem>();

            var json = File.ReadAllText(TodosFilePath);
            var items = JsonSerializer.Deserialize<List<TodoItem>>(json, JsonOptions);
            return items ?? new List<TodoItem>();
        }
        catch
        {
            return new List<TodoItem>();
        }
    }

    public static void SaveTodos(IEnumerable<TodoItem> items)
    {
        try
        {
            EnsureDirectoryExists();
            var json = JsonSerializer.Serialize(items.ToList(), JsonOptions);
            File.WriteAllText(TodosFilePath, json);
        }
        catch
        {
            // 静默失败，避免崩溃
        }
    }

    public static AppSettings LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
                return new AppSettings();

            var json = File.ReadAllText(SettingsFilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            return settings ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void SaveSettings(AppSettings settings)
    {
        try
        {
            EnsureDirectoryExists();
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
            // 静默失败，避免崩溃
        }
    }

    public static void ScheduleSaveTodos(IEnumerable<TodoItem> items)
    {
        lock (_lock)
        {
            _debounceTimer?.Dispose();
            var snapshot = items.ToList();
            _debounceTimer = new Timer(_ =>
            {
                SaveTodos(snapshot);
            }, null, 500, Timeout.Infinite);
        }
    }
}
