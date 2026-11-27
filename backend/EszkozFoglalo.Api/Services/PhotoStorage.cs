namespace EszkozFoglalo.Api.Services;

// Hibajegy-fotók tárolása a lemezen (UPLOAD_DIR, Dockerben külön volume).
// Az adatbázisba csak a fájlnév kerül (Tickets.PhotoPath).
public class PhotoStorage
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    private readonly string _dir;

    public PhotoStorage(IConfiguration config)
    {
        _dir = config["UPLOAD_DIR"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
        Directory.CreateDirectory(_dir);
    }

    // A fájl típusát a tartalma (első bájtok) alapján döntjük el, nem a kiterjesztésből,
    // így nem lehet pl. .jpg-nek álcázott szkriptet feltölteni.
    public static (string ext, string mime)? DetectImageType(ReadOnlySpan<byte> head)
    {
        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF)
            return (".jpg", "image/jpeg");
        if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return (".png", "image/png");
        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8))
            return (".webp", "image/webp");
        return null;
    }

    public static string MimeFromFileName(string fileName) => Path.GetExtension(fileName) switch
    {
        ".jpg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };

    public async Task<(string? fileName, string? error)> SaveAsync(IFormFile file)
    {
        if (file.Length == 0) return (null, "Üres fájl.");
        if (file.Length > MaxBytes) return (null, "A fotó legfeljebb 5 MB lehet.");

        var head = new byte[12];
        int read;
        await using (var headStream = file.OpenReadStream())
            read = await headStream.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false);

        var type = DetectImageType(head.AsSpan(0, read));
        if (type is null) return (null, "Csak JPG, PNG vagy WEBP kép tölthető fel.");

        var fileName = $"{Guid.NewGuid():N}{type.Value.ext}";
        await using var input = file.OpenReadStream();
        await using var output = File.Create(Path.Combine(_dir, fileName));
        await input.CopyToAsync(output);
        return (fileName, null);
    }

    // Csak a saját mappánkból adunk vissza fájlt (útvonal-manipuláció ellen)
    public string? GetPath(string fileName)
    {
        var path = Path.Combine(_dir, Path.GetFileName(fileName));
        return File.Exists(path) ? path : null;
    }

    public void Delete(string? fileName)
    {
        if (fileName is null) return;
        var path = GetPath(fileName);
        if (path is not null) File.Delete(path);
    }
}
