using Microsoft.AspNetCore.Mvc;
using MusicStoreApp.Services;
using System;
using System.IO;
using System.IO.Compression;

namespace MusicStoreApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SongsController : ControllerBase
{
    private readonly SongGenerator _songGenerator;
    private readonly ImageGenerator _imageGenerator;
    private readonly MusicGenerator _musicGenerator;

    public SongsController(SongGenerator songGenerator, ImageGenerator imageGenerator, MusicGenerator musicGenerator)
    {
        _songGenerator = songGenerator;
        _imageGenerator = imageGenerator;
        _musicGenerator = musicGenerator;
    }

    [HttpGet]
    public IActionResult GetSongs(long seed, double likes, string locale, string view, int page = 1, int offset = 0)
    {
        int pageSize = 20;
        int actualPage = view == "table" ? page : (offset / pageSize) + 1;
        var songs = _songGenerator.GenerateSongs(seed, likes, locale, actualPage, pageSize, view);
        return Ok(songs);
    }

    [HttpGet("cover")]
    public IActionResult GetCover(long seed, int index, string title, string artist)
    {
        long combined = seed + index * 1000003L;
        var bytes = _imageGenerator.GenerateCoverImage(title, artist, combined);
        return File(bytes, "image/png");
    }

    [HttpGet("audio")]
    public IActionResult GetAudio(long seed, int index)
    {
        var bytes = _musicGenerator.GenerateMusic(seed, index);
        return File(bytes, "audio/wav");
    }

    [HttpGet("export")]
    public IActionResult Export(long seed, double likes, string locale, int count = 20)
    {
        var songs = _songGenerator.GenerateSongs(seed, likes, locale, 1, count, "table");
        var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var song in songs)
            {
                var audioBytes = _musicGenerator.GenerateMusic(seed, song.Index);
                var fileName = $"{SanitizeFileName(song.Title)} - {SanitizeFileName(song.Album)} - {SanitizeFileName(song.Artist)}.wav";
                var entry = archive.CreateEntry(fileName);
                using var entryStream = entry.Open();
                entryStream.Write(audioBytes, 0, audioBytes.Length);
            }
        }
        ms.Position = 0;
        return File(ms, "application/zip", "songs.zip");
    }

    private string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }
}