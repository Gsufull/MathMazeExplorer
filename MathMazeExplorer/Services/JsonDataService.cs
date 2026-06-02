using MathMazeExplorer.Models;
using Newtonsoft.Json;
using System.IO;

namespace MathMazeExplorer.Services;

/// <summary>
/// Репозиторій для роботи з даними у форматі JSON з підтримкою атомарного запису та резервного копіювання.
/// </summary>
public class JsonDataService<T> where T : class
{
    private readonly string _filePath;
    private readonly string _backupPath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private List<T> _cache = new();
    private bool _cacheLoaded;

    private static readonly JsonSerializerSettings _settings = new()
    {
        Formatting = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
        TypeNameHandling = TypeNameHandling.None
    };

    public JsonDataService(string fileName)
    {
        string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);
        _filePath = Path.Combine(dataDir, fileName);
        _backupPath = _filePath + ".bak";
    }

    /// <summary>
    /// Отримує всі сутності з файлу або кешу.
    /// </summary>
    public async Task<List<T>> GetAllAsync()
    {
        await EnsureCacheAsync();
        return [.._cache];
    }

    /// <summary>
    /// Знаходить першу сутність, що відповідає умові.
    /// </summary>
    public async Task<T?> GetByIdAsync(Func<T, bool> predicate)
    {
        await EnsureCacheAsync();
        return _cache.FirstOrDefault(predicate);
    }

    /// <summary>
    /// Зберігає (створює або оновлює) сутність у файлі.
    /// </summary>
    public async Task SaveAsync(T entity, Func<T, bool> identityMatch)
    {
        await _lock.WaitAsync();
        try
        {
            await EnsureCacheInternalAsync();
            int idx = _cache.FindIndex(x => identityMatch(x));
            if (idx >= 0) _cache[idx] = entity;
            else _cache.Add(entity);
            await FlushAsync();
        }
        finally { _lock.Release(); }
    }

    /// <summary>
    /// Видаляє сутність, яка відповідає заданій умові.
    /// </summary>
    public async Task DeleteAsync(Func<T, bool> identityMatch)
    {
        await _lock.WaitAsync();
        try
        {
            await EnsureCacheInternalAsync();
            _cache.RemoveAll(x => identityMatch(x));
            await FlushAsync();
        }
        finally { _lock.Release(); }
    }

    /// <summary>
    /// Записує повний список сутностей до файлу.
    /// </summary>
    public async Task SaveAllAsync(IEnumerable<T> entities)
    {
        await _lock.WaitAsync();
        try
        {
            _cache = [..entities];
            await FlushAsync();
        }
        finally { _lock.Release(); }
    }

    /// <summary>
    /// Виконує фільтрацію, сортування та пагінацію даних.
    /// </summary>
    public async Task<List<T>> QueryAsync(
        Func<T, bool>? filter = null,
        Func<T, object>? orderBy = null,
        bool descending = false,
        int skip = 0,
        int take = int.MaxValue)
    {
        var data = await GetAllAsync();
        IEnumerable<T> q = data;
        if (filter is not null) q = q.Where(filter);
        if (orderBy is not null) q = descending ? q.OrderByDescending(orderBy) : q.OrderBy(orderBy);
        return q.Skip(skip).Take(take).ToList();
    }

    /// <summary>
    /// Повертає кількість сутностей, що відповідають фільтру.
    /// </summary>
    public async Task<int> CountAsync(Func<T, bool>? filter = null)
    {
        var data = await GetAllAsync();
        return filter is null ? data.Count : data.Count(filter);
    }

    /// <summary>
    /// Експортує дані репозиторію у формат JSON-рядка.
    /// </summary>
    public async Task<string> ExportJsonAsync() => JsonConvert.SerializeObject(await GetAllAsync(), _settings);

    /// <summary>
    /// Імпортує дані з JSON-рядка до репозиторію.
    /// </summary>
    public async Task ImportJsonAsync(string json)
    {
        var items = JsonConvert.DeserializeObject<List<T>>(json, _settings) ?? [];
        await SaveAllAsync(items);
    }

    private async Task EnsureCacheAsync()
    {
        if (_cacheLoaded) return;
        await _lock.WaitAsync();
        try { await EnsureCacheInternalAsync(); }
        finally { _lock.Release(); }
    }

    private async Task EnsureCacheInternalAsync()
    {
        if (_cacheLoaded) return;
        _cache = await LoadFromDiskAsync();
        _cacheLoaded = true;
    }

    /// <summary>
    /// Завантажує дані з диска (із основного або резервного файлу).
    /// </summary>
    private async Task<List<T>> LoadFromDiskAsync()
    {
        foreach (var path in new[] { _filePath, _backupPath })
        {
            if (!File.Exists(path)) continue;
            try
            {
                string json = await File.ReadAllTextAsync(path);
                return JsonConvert.DeserializeObject<List<T>>(json, _settings) ?? [];
            }
            catch { /* файл пошкоджено, спробуємо резервну копію */ }
        }
        return [];
    }

    /// <summary>
    /// Атомарно записує кеш на диск із перейменуванням тимчасового файлу та створенням бекапу.
    /// </summary>
    private async Task FlushAsync()
    {
        string json = JsonConvert.SerializeObject(_cache, _settings);
        string tmp = _filePath + ".tmp";

        await File.WriteAllTextAsync(tmp, json);

        if (File.Exists(_filePath))
            File.Copy(_filePath, _backupPath, overwrite: true);

        File.Move(tmp, _filePath, overwrite: true);
        _cacheLoaded = true;
    }

    public void InvalidateCache() => _cacheLoaded = false;
}
