using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;

namespace NusantaraHeroes.Engine;

/// <summary>
/// Shared, lazy-cached texture bank for Blitz.Net rendering.
/// Loads PNG assets once and provides horizontally mirrored variants on demand
/// to keep memory usage tight and avoid redundant disk IO.
/// </summary>
public sealed class AssetBank
{
    private readonly string _rootDir;
    private readonly Dictionary<string, Texture2D> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Texture2D> _flippedCache = new(StringComparer.OrdinalIgnoreCase);

    public AssetBank(string? rootDirectory = null)
    {
        _rootDir = rootDirectory ?? ResolveAssetsRoot();
    }

    public string RootDirectory => _rootDir;

    public Texture2D? GetTexture(string relativePath)
    {
        if (_cache.TryGetValue(relativePath, out var tex)) return tex;

        string fullPath = Path.Combine(_rootDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
        {
            // Also try resolving relative to assets/ directly
            string alt = Path.Combine(_rootDir, "assets", relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(alt)) fullPath = alt;
            else return null;
        }

        tex = Texture2D.LoadPng(fullPath);
        _cache[relativePath] = tex;
        return tex;
    }

    public Texture2D? GetTextureFlippedX(string relativePath)
    {
        if (_flippedCache.TryGetValue(relativePath, out var flipped)) return flipped;
        var src = GetTexture(relativePath);
        if (src == null) return null;

        int w = src.Width;
        int h = src.Height;
        var dst = new Texture2D(w, h) { Name = $"{src.Name}_flipX" };
        var srcPx = src.Pixels;
        var dstPx = dst.Pixels;
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                dstPx[row + (w - 1 - x)] = srcPx[row + x];
            }
        }
        dst.MarkDirty();
        _flippedCache[relativePath] = dst;
        return dst;
    }

    public Texture2D? GetCreatureSprite(string spriteKey, bool flipX = false) =>
        flipX
            ? GetTextureFlippedX($"assets/sprites/creatures/{spriteKey}.png")
            : GetTexture($"assets/sprites/creatures/{spriteKey}.png");

    public Texture2D? GetAnimStrip(string stripKey, bool flipX = false) =>
        flipX
            ? GetTextureFlippedX($"assets/sprites/strips/{stripKey}.png")
            : GetTexture($"assets/sprites/strips/{stripKey}.png");

    public Texture2D? GetMapObject(string objectKey) =>
        GetTexture($"assets/sprites/map/{objectKey}.png");

    public Texture2D? GetTerrainTexture(string terrainKey) =>
        GetTexture($"assets/sprites/terrain/{terrainKey}.png");

    public Texture2D? GetIcon(string iconKey) =>
        GetTexture($"assets/icons/items/{iconKey}.png");

    /// <summary>Gets frame 0..3 from a 4-frame horizontal pose-to-pose animation strip.</summary>
    public TextureRegion? GetPoseFrame(string stripKey, int frameIndex, bool flipX)
    {
        var tex = GetAnimStrip(stripKey, flipX);
        if (tex == null) return null;
        int frameW = tex.Width / 4;
        int idx = Math.Clamp(frameIndex, 0, 3);
        int actualCol = flipX ? (3 - idx) : idx;
        return new TextureRegion(tex, new RectI(actualCol * frameW, 0, frameW, tex.Height));
    }

    public static string ResolveAssetsRoot()
    {
        string baseDir = AppContext.BaseDirectory;
        if (Directory.Exists(Path.Combine(baseDir, "assets"))) return baseDir;

        var dir = new DirectoryInfo(Environment.CurrentDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "assets")))
                return dir.FullName;
            dir = dir.Parent;
        }
        return baseDir;
    }
}
