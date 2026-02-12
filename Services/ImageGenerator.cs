using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Drawing;
using System;
using System.IO;
using System.Linq;

namespace MusicStoreApp.Services;

public class ImageGenerator
{
    private readonly FontCollection _fontCollection;

    public ImageGenerator()
    {
        _fontCollection = new FontCollection();
        _fontCollection.AddSystemFonts();
    }

    public byte[] GenerateCoverImage(string title, string artist, long seed)
    {
        int width = 500;
        int height = 500;
        var rng = new Random((int)seed);
        using var image = new Image<Rgba32>(width, height);
        var palette = GeneratePalette(rng);
        Color bg = palette[0];
        Color accent1 = palette[1];
        Color accent2 = palette[2];
        image.Mutate(ctx =>
        {
            var gradient = new LinearGradientBrush(
                new Point(0, 0),
                new Point(width, height),
                GradientRepetitionMode.None,
                new ColorStop(0f, bg),
                new ColorStop(0.6f, accent1),
                new ColorStop(1f, accent2));
            ctx.Fill(gradient);
            ApplyNoise(ctx, width, height, rng);
        });
        string patternType = rng.Next(3) switch
        {
            0 => "waves",
            1 => "grid",
            _ => "circles"
        };
        DrawPattern(image, patternType, accent1, accent2, rng);
        FontFamily fontFamily = GetFontFamily("Arial", "Poppins", "Montserrat");
        var fontLarge = new Font(fontFamily, 48, FontStyle.Bold);
        var fontSmall = new Font(fontFamily, 24, FontStyle.Italic);
        image.Mutate(ctx =>
        {
            ctx.DrawText(title, fontLarge, Color.Black.WithAlpha(0.3f), new PointF(25, 175));
            ctx.DrawText(title, fontLarge, Color.White, new PointF(20, 170));
            ctx.DrawText(artist, fontSmall, Color.Black.WithAlpha(0.3f), new PointF(25, 275));
            ctx.DrawText(artist, fontSmall, Color.White, new PointF(20, 270));
            var lineColor = Color.White.WithAlpha(0.5f);
            ctx.DrawLine(lineColor, 2, new PointF(20, 340), new PointF(width - 20, 340));
        });
        using var ms = new MemoryStream();
        image.SaveAsPng(ms);
        return ms.ToArray();
    }

    private Color[] GeneratePalette(Random rng)
    {
        var palettes = new[]
        {
            new[] { "#2C3E50", "#E74C3C", "#ECF0F1" },
            new[] { "#1A2980", "#26D0CE", "#E0E0E0" },
            new[] { "#23074D", "#CC5333", "#F5F5F5" },
            new[] { "#134E5E", "#71B280", "#FFFFFF" },
            new[] { "#642B73", "#C6426E", "#F1F1F1" },
            new[] { "#373B44", "#4286f4", "#F9F9F9" }
        };
        var palette = palettes[rng.Next(palettes.Length)];
        return palette.Select(hex => Color.ParseHex(hex)).ToArray();
    }

    private void ApplyNoise(IImageProcessingContext ctx, int w, int h, Random rng)
    {
        for (int i = 0; i < 3000; i++)
        {
            int x = rng.Next(w);
            int y = rng.Next(h);
            byte noise = (byte)rng.Next(20, 40);
            ctx.Fill(Color.FromRgb(noise, noise, noise).WithAlpha(0.1f), new EllipsePolygon(x, y, 1, 1));
        }
    }

    private void DrawPattern(Image<Rgba32> image, string type, Color c1, Color c2, Random rng)
    {
        image.Mutate(ctx =>
        {
            switch (type)
            {
                case "waves":
                    for (float x = 0; x < image.Width; x += 20)
                    {
                        float y = image.Height / 2 + (float)Math.Sin(x / 30) * 50;
                        var color = (x % 40 < 20) ? c1 : c2;
                        ctx.Fill(color.WithAlpha(0.2f), new EllipsePolygon(x, y, 8, 8));
                    }
                    break;
                case "grid":
                    for (int x = 0; x < image.Width; x += 40)
                        ctx.DrawLine(c1.WithAlpha(0.3f), 1, new PointF(x, 0), new PointF(x, image.Height));
                    for (int y = 0; y < image.Height; y += 40)
                        ctx.DrawLine(c2.WithAlpha(0.3f), 1, new PointF(0, y), new PointF(image.Width, y));
                    break;
                case "circles":
                    for (int i = 0; i < 15; i++)
                    {
                        int x = rng.Next(image.Width);
                        int y = rng.Next(image.Height);
                        int rad = rng.Next(20, 80);
                        var color = (i % 2 == 0) ? c1 : c2;
                        ctx.Draw(color.WithAlpha(0.15f), 2, new EllipsePolygon(x, y, rad, rad));
                    }
                    break;
            }
        });
    }

    private FontFamily GetFontFamily(params string[] familyNames)
    {
        foreach (var name in familyNames)
            if (_fontCollection.TryGet(name, out var family))
                return family;
        return _fontCollection.Families.FirstOrDefault();
    }
}