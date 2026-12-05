using Avalonia.Media.Imaging;
using NusantaraHeroes.Engine;

namespace NusantaraHeroes.Desktop;

/// <summary>
/// Lazy-cached Avalonia Bitmap provider backed by the resolved runtime assets folder.
/// Avoids duplicate image decoding across towns, army strips, portraits, and codex views.
/// </summary>
public sealed class UiAssetCache
{
    private readonly string _rootDir;
    private readonly Dictionary<string, Bitmap?> _cache = new(StringComparer.OrdinalIgnoreCase);

    public UiAssetCache(string? rootDir = null)
    {
        _rootDir = rootDir ?? AssetBank.ResolveAssetsRoot();
    }

    public Bitmap? Get(string relativePath)
    {
        if (_cache.TryGetValue(relativePath, out var bmp)) return bmp;

        string fullPath = Path.Combine(_rootDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
        {
            _cache[relativePath] = null;
            return null;
        }

        bmp = new Bitmap(fullPath);
        _cache[relativePath] = bmp;
        return bmp;
    }

    public Bitmap? GetPortrait(string portraitKey) => Get($"assets/portraits/sliced/{portraitKey}.png");
    public Bitmap? GetCreature(string spriteKey) => Get($"assets/sprites/creatures/{spriteKey}.png");
    public Bitmap? GetIcon(string iconKey) => Get($"assets/icons/items/{iconKey}.png");
    public Bitmap? GetArt(string artRelative) => Get(artRelative);
}
