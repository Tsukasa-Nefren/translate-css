using System.Collections.Concurrent;
using Newtonsoft.Json;
using Microsoft.Extensions.Logging;

namespace ChatTranslator;

public class TranslationCache
{
    private readonly ILogger _logger;
    private readonly ChatTranslatorConfig _config;
    private readonly string _cacheDirectory;
    private readonly ConcurrentDictionary<string, string> _memoryCache = new();
    private string _currentMapName = "";
    private bool _cacheDirty = false;

    public TranslationCache(ILogger logger, ChatTranslatorConfig config, string pluginDirectory)
    {
        _logger = logger;
        _config = config;
        _cacheDirectory = Path.Combine(pluginDirectory, "translation_cache");
        
        if (!Directory.Exists(_cacheDirectory))
        {
            Directory.CreateDirectory(_cacheDirectory);
        }
    }

    public void SetCurrentMap(string mapName)
    {
        if (_currentMapName != mapName)
        {
            if (_cacheDirty && !string.IsNullOrWhiteSpace(_currentMapName))
            {
                _ = Task.Run(() => SaveMapCache(_currentMapName));
            }
            
            _memoryCache.Clear();
            _currentMapName = mapName;
            _cacheDirty = false;
            _ = Task.Run(() => LoadMapCache(mapName));
        }
    }

    public bool TryGetTranslation(string originalText, out string? translatedText)
    {
        if (!_config.CacheTranslations)
        {
            translatedText = null;
            return false;
        }

        return _memoryCache.TryGetValue(originalText, out translatedText);
    }

    public void SaveTranslation(string originalText, string translatedText)
    {
        if (!_config.CacheTranslations || string.IsNullOrWhiteSpace(_currentMapName))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(originalText) || string.IsNullOrWhiteSpace(translatedText))
        {
            return;
        }

        _memoryCache[originalText] = translatedText;
        _ = Task.Run(() => SaveMapCache(_currentMapName));
        _cacheDirty = false;
    }
    
    public void FlushCache()
    {
        if (_cacheDirty && !string.IsNullOrWhiteSpace(_currentMapName))
        {
            _ = Task.Run(() => SaveMapCache(_currentMapName));
            _cacheDirty = false;
        }
    }

    private void LoadMapCache(string mapName)
    {
        if (string.IsNullOrWhiteSpace(mapName))
        {
            return;
        }

        var cacheFile = GetCacheFilePath(mapName);
        if (!File.Exists(cacheFile))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(cacheFile);
            var cache = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
            
            if (cache != null)
            {
                foreach (var entry in cache)
                {
                    _memoryCache[entry.Key] = entry.Value;
                }
                
                _logger.LogInformation("Map cache loaded: {MapName} ({Count} items)", mapName, cache.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load map cache: {MapName}", mapName);
        }
    }

    private void SaveMapCache(string mapName)
    {
        if (string.IsNullOrWhiteSpace(mapName))
        {
            return;
        }

        var cacheFile = GetCacheFilePath(mapName);
        
        try
        {
            var cache = new Dictionary<string, string>(_memoryCache);
            var json = JsonConvert.SerializeObject(cache, Formatting.Indented);
            
            File.WriteAllText(cacheFile, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save map cache: {MapName}", mapName);
        }
    }

    private string GetCacheFilePath(string mapName)
    {
        var safeMapName = string.Join("_", mapName.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_cacheDirectory, $"{safeMapName}.json");
    }
}

