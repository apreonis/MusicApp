using System;
using System.Collections.Generic;
using Bogus;
using MusicStoreApp.Models;

namespace MusicStoreApp.Services;

public class SongGenerator
{
    private readonly LocaleDataService _localeDataService;

    public SongGenerator(LocaleDataService localeDataService)
    {
        _localeDataService = localeDataService;
    }

    public List<Song> GenerateSongs(long seed, double avgLikes, string locale, int page, int pageSize, string viewMode)
    {
        var data = _localeDataService.GetData(locale);
        var songs = new List<Song>();
        int startIndex = (page - 1) * pageSize;
        string bogusLocale = locale.Split('-')[0];

        for (int i = 0; i < pageSize; i++)
        {
            int globalIndex = startIndex + i + 1;
            long combinedSeed = CombineSeed(seed, globalIndex);
            Randomizer.Seed = new Random((int)combinedSeed);
            var faker = new Faker(bogusLocale);

            long likesSeed = CombineSeed(seed, globalIndex, BitConverter.DoubleToInt64Bits(avgLikes));
            var likesFaker = new Faker();
            likesFaker.Random = new Randomizer((int)likesSeed);
            int likes = GenerateLikes(likesFaker.Random, avgLikes);

            var title = GenerateTitle(faker, data, locale);
            var artist = GenerateArtist(faker, data);
            string album = GenerateAlbum(faker, data, artist, locale);
            var genre = faker.PickRandom(data.Genres);
            var review = GenerateReview(faker, data.ReviewPhrases);

            var coverUrl = $"/api/songs/cover?seed={seed}&index={globalIndex}&title={Uri.EscapeDataString(title)}&artist={Uri.EscapeDataString(artist)}";
            var audioUrl = $"/api/songs/audio?seed={seed}&index={globalIndex}";

            songs.Add(new Song
            {
                Index = globalIndex,
                Title = title,
                Artist = artist,
                Album = album,
                Genre = genre,
                Likes = likes,
                CoverUrl = coverUrl,
                AudioUrl = audioUrl,
                Review = review
            });
        }

        return songs;
    }

    private string GenerateTitle(Faker faker, LocaleData data, string locale)
    {
        int style = faker.Random.Int(0, 2);
        if (style == 0)
            return $"{faker.PickRandom(data.Adjectives)} {faker.PickRandom(data.Nouns)}";
        else if (style == 1)
        {
            if (locale.StartsWith("uk"))
                return $"{faker.PickRandom(data.Nouns)} і {faker.PickRandom(data.Nouns)}";
            else
                return $"{faker.PickRandom(data.Nouns)} of {faker.PickRandom(data.Nouns)}";
        }
        else
            return $"{faker.PickRandom(data.Adjectives)} {faker.PickRandom(data.Adjectives)}";
    }

    private string GenerateArtist(Faker faker, LocaleData data)
    {
        int style = faker.Random.Int(0, 4);
        if (style == 0)
            return $"{faker.PickRandom(data.BandPrefixes)} {faker.PickRandom(data.BandSuffixes)}";
        else if (style == 1)
            return $"{faker.PickRandom(data.FirstNames)} {faker.PickRandom(data.LastNames)}";
        else if (style == 2)
            return $"{faker.PickRandom(data.BandPrefixes)} {faker.PickRandom(data.Adjectives)}";
        else
            return faker.PickRandom(data.FirstNames);
    }

    private string GenerateAlbum(Faker faker, LocaleData data, string artist, string locale)
    {
        if (faker.Random.Double() < 0.3)
            return locale.StartsWith("uk") ? "Сингл" : "Single";

        string template = faker.PickRandom(data.AlbumTemplates);
        return template
            .Replace("{adjective}", faker.PickRandom(data.Adjectives))
            .Replace("{noun}", faker.PickRandom(data.Nouns))
            .Replace("{band}", artist)
            .Replace("{year}", faker.Date.Past(20).Year.ToString());
    }

    private int GenerateLikes(Randomizer random, double avgLikes)
    {
        if (avgLikes <= 0.0) return 0;
        if (avgLikes >= 10.0) return 10;

        if (avgLikes < 1.0)
        {
            return random.Double() < avgLikes ? 1 : 0;
        }
        else
        {
            double p = avgLikes / 10.0;
            int likes = 0;
            for (int i = 0; i < 10; i++)
            {
                if (random.Double() < p) likes++;
            }
            return likes;
        }
    }

    private string GenerateReview(Faker faker, List<string> phrases)
    {
        int count = faker.Random.Int(1, 3);
        var selected = new HashSet<string>();
        while (selected.Count < count)
            selected.Add(faker.PickRandom(phrases));
        return string.Join(" ", selected);
    }

    private long CombineSeed(long seed, int index)
    {
        return seed + index * 1000003L;
    }

    private long CombineSeed(long seed, int index, long extra)
    {
        return seed ^ (index * 1000003L) ^ extra;
    }
}