using System.Text;
using EszkozFoglalo.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace EszkozFoglalo.Tests;

public class PhotoStorageTests
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 };
    private static readonly byte[] Jpg = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 };

    private static PhotoStorage NewStorage(out string dir)
    {
        dir = Path.Combine(Path.GetTempPath(), "foto-teszt-" + Guid.NewGuid().ToString("N"));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["UPLOAD_DIR"] = dir })
            .Build();
        return new PhotoStorage(config);
    }

    private static IFormFile File(byte[] data, string name = "kep.jpg")
        => new FormFile(new MemoryStream(data), 0, data.Length, "file", name);

    [Fact]
    public void Png_felismerve() => Assert.Equal(".png", PhotoStorage.DetectImageType(Png)?.ext);

    [Fact]
    public void Jpg_felismerve() => Assert.Equal(".jpg", PhotoStorage.DetectImageType(Jpg)?.ext);

    [Fact]
    public void Webp_felismerve()
    {
        var webp = Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEBP");
        Assert.Equal(".webp", PhotoStorage.DetectImageType(webp)?.ext);
    }

    [Fact]
    public void Szoveg_nem_kep() => Assert.Null(PhotoStorage.DetectImageType(Encoding.ASCII.GetBytes("<script>alert</script>")));

    [Fact]
    public async Task Ervenyes_kep_mentodik_tartalom_szerinti_kiterjesztessel()
    {
        var storage = NewStorage(out var dir);

        // .jpg néven érkezik, de valójában PNG -> .png-ként mentjük
        var (fileName, error) = await storage.SaveAsync(File(Png, "kep.jpg"));

        Assert.Null(error);
        Assert.EndsWith(".png", fileName);
        Assert.True(System.IO.File.Exists(Path.Combine(dir, fileName!)));
    }

    [Fact]
    public async Task Alcazott_fajl_elutasitva()
    {
        var storage = NewStorage(out _);

        var (fileName, error) = await storage.SaveAsync(File(Encoding.ASCII.GetBytes("#!/bin/sh rm -rf"), "kep.jpg"));

        Assert.Null(fileName);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task Tul_nagy_fajl_elutasitva()
    {
        var storage = NewStorage(out _);
        var nagy = new byte[PhotoStorage.MaxBytes + 1];
        Png.CopyTo(nagy, 0);

        var (fileName, _) = await storage.SaveAsync(File(nagy));

        Assert.Null(fileName);
    }

    [Fact]
    public void Utvonal_manipulacio_nem_lep_ki_a_mappabol()
    {
        var storage = NewStorage(out _);
        Assert.Null(storage.GetPath("../../etc/passwd"));
    }
}
