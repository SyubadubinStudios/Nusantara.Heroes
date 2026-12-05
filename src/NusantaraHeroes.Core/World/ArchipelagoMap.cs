using System.Runtime.CompilerServices;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;

namespace NusantaraHeroes.Core.World;

public sealed class MapObject
{
    public required string Id { get; set; }
    public MapObjectKind Kind { get; set; }
    public LocalizedText Label { get; set; }
    public int OwnerPlayerId { get; set; } = -1; // -1 = neutral
    public bool Visited { get; set; }
    public string? PayloadId { get; set; } // TownId, ArtifactId, BossId, or CreatureId
    public int PayloadAmount { get; set; }
    public ResourceBundle RewardResources { get; set; }
    public List<CreatureStack>? GuardArmy { get; set; }
}

public struct MapTile
{
    public TerrainType Terrain;
    public byte Elevation;
    public byte DecorationSeed;
    public bool HasRoad;
    public bool HasRiver;
    public MapObject? Object;

    public readonly bool IsWater => Terrain is TerrainType.DeepOcean or TerrainType.ShallowSea;

    public readonly bool IsPassableOnLand =>
        Terrain is not (TerrainType.DeepOcean or TerrainType.ShallowSea or TerrainType.HighlandRock);

    public readonly bool IsPassableOnShip =>
        Terrain is TerrainType.DeepOcean or TerrainType.ShallowSea;

    public readonly int MoveCost(SeasonPhase season, bool onShip)
    {
        if (onShip) return Terrain == TerrainType.ShallowSea ? 90 : 100;
        int baseCost = Terrain switch
        {
            TerrainType.EmeraldGrass => 100,
            TerrainType.RiceTerrace => 95,
            TerrainType.CoastalSand => 110,
            TerrainType.SacredGround => 85,
            TerrainType.JungleForest => 145,
            TerrainType.VolcanicAsh => 135,
            TerrainType.Swamp => 165,
            _ => 9999
        };
        if (season == SeasonPhase.MusimKemarau) baseCost = (int)(baseCost * 0.88f);
        else if (season == SeasonPhase.MusimHujan && Terrain == TerrainType.Swamp) baseCost = (int)(baseCost * 1.25f);
        return baseCost;
    }
}

/// <summary>
/// Cache-friendly flat-array archipelago map with per-tile fog of war visibility.
/// </summary>
public sealed class ArchipelagoMap
{
    private readonly MapTile[] _tiles;
    private readonly byte[] _fogOfWar; // 0 = unexplored, 1 = explored, 2 = visible

    public int Width { get; }
    public int Height { get; }

    public ArchipelagoMap(int width, int height)
    {
        Width = width;
        Height = height;
        _tiles = new MapTile[width * height];
        _fogOfWar = new byte[width * height];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool InBounds(TileCoord c) => InBounds(c.X, c.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref MapTile TileAt(int x, int y) => ref _tiles[y * Width + x];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref MapTile TileAt(TileCoord c) => ref _tiles[c.Y * Width + c.X];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte GetFog(int x, int y) => _fogOfWar[y * Width + x];

    public void RevealAround(TileCoord center, int radius)
    {
        int r2 = radius * radius;
        int minX = Math.Max(0, center.X - radius);
        int maxX = Math.Min(Width - 1, center.X + radius);
        int minY = Math.Max(0, center.Y - radius);
        int maxY = Math.Min(Height - 1, center.Y + radius);

        for (int y = minY; y <= maxY; y++)
        {
            int dy = y - center.Y;
            int rowOff = y * Width;
            for (int x = minX; x <= maxX; x++)
            {
                int dx = x - center.X;
                if (dx * dx + dy * dy <= r2)
                {
                    _fogOfWar[rowOff + x] = 2;
                }
            }
        }
    }

    public void DimVisibleToExplored()
    {
        for (int i = 0; i < _fogOfWar.Length; i++)
        {
            if (_fogOfWar[i] == 2) _fogOfWar[i] = 1;
        }
    }

    public void RevealAll()
    {
        Array.Fill(_fogOfWar, (byte)2);
    }

    public ReadOnlySpan<byte> FogSpan => _fogOfWar;

    public void RestoreFog(ReadOnlySpan<byte> fog)
    {
        int len = Math.Min(fog.Length, _fogOfWar.Length);
        fog[..len].CopyTo(_fogOfWar);
    }
}
