using System.IO;
using System.Windows.Media.Imaging;

namespace ChudoObuv.Services;

public static class ImageLoader
{
    private static readonly Dictionary<string, BitmapImage?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static BitmapImage? LoadProductImage(string? fileName)
    {
        var key = string.IsNullOrWhiteSpace(fileName) ? string.Empty : fileName.Trim();
        if (Cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var resourcesDirectory = Path.Combine(AppContext.BaseDirectory, "Resources");
        var imagesDirectory = Path.Combine(resourcesDirectory, "Images");
        var path = string.Empty;

        if (!string.IsNullOrWhiteSpace(key))
        {
            var candidate = Path.Combine(imagesDirectory, key);
            if (File.Exists(candidate))
            {
                path = candidate;
            }
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            var placeholder = Path.Combine(resourcesDirectory, "picture.png");
            if (File.Exists(placeholder))
            {
                path = placeholder;
            }
        }

        BitmapImage? bitmap = null;
        if (!string.IsNullOrWhiteSpace(path))
        {
            bitmap = new BitmapImage();
            using var stream = File.OpenRead(path);
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
        }

        Cache[key] = bitmap;
        return bitmap;
    }
}
