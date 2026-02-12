using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace MusicStoreApp.Services;

public class LocaleDataService
{
    private readonly Dictionary<string, LocaleData> _cache = new();

    public LocaleData GetData(string locale)
    {
        if (_cache.TryGetValue(locale, out var data))
            return data;
        var path = Path.Combine(Directory.GetCurrentDirectory(), "Data", "Localization", $"{locale}.json");
        var json = File.ReadAllText(path);
        data = JsonSerializer.Deserialize<LocaleData>(json);
        _cache[locale] = data;
        return data;
    }
}

public class LocaleData
{
    public string Locale { get; set; }
    public List<string> FirstNames { get; set; }
    public List<string> LastNames { get; set; }
    public List<string> BandPrefixes { get; set; }
    public List<string> BandSuffixes { get; set; }
    public List<string> Adjectives { get; set; }
    public List<string> Nouns { get; set; }
    public List<string> AlbumTemplates { get; set; }
    public List<string> Genres { get; set; }
    public List<string> ReviewPhrases { get; set; }
}