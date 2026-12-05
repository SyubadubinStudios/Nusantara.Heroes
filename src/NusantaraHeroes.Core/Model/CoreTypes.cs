using System.Runtime.CompilerServices;

namespace NusantaraHeroes.Core.Model;

public enum FactionId : byte
{
    Majapahit = 0,
    Pajajaran = 1,
    BaliRaya = 2,
    DayakBorneo = 3,
    Sriwijaya = 4,
    BoneSulawesi = 5,
    AlamGaib = 6
}

public enum HeroClass : byte
{
    Pendekar = 0,
    Kesatria = 1,
    Resi = 2,
    DukunSakti = 3
}

public enum MagicSchool : byte
{
    IlmuLangit = 0,
    IlmuAlam = 1,
    IlmuRoh = 2,
    IlmuPusaka = 3
}

public enum ExpansionId : byte
{
    RiseOfMajapahit = 0,
    SecretsOfNusantara = 1,
    TheSouthernQueen = 2,
    WrathOfBataraKala = 3
}

public enum TerrainType : byte
{
    DeepOcean = 0,
    ShallowSea = 1,
    CoastalSand = 2,
    EmeraldGrass = 3,
    RiceTerrace = 4,
    JungleForest = 5,
    HighlandRock = 6,
    VolcanicAsh = 7,
    SacredGround = 8,
    Swamp = 9
}

public enum MapObjectKind : byte
{
    None = 0,
    Town = 1,
    ResourceChest = 2,
    GoldMine = 3,
    TimberMill = 4,
    StoneQuarry = 5,
    SpiceMarket = 6,
    SulfurPit = 7,
    CrystalShrine = 8,
    CandiShrine = 9,
    PusakaObelisk = 10,
    NeutralArmy = 11,
    Harbor = 12,
    ColossalBossLair = 13,
    BanyanSanctuary = 14
}

public enum SeasonPhase : byte
{
    MusimKemarau = 0,  // Dry season: +15% land movement, +10% gold
    MusimHujan = 1,    // Monsoon: +20% creature growth & mana regen, swamps slow
    PurnamaSuci = 2,   // Sacred Full Moon: +2 Morale & Luck, +25% Ilmu Langit/Pusaka
    GerhanaKala = 3    // Eclipse of Batara Kala: Alam Gaib empowered, +20% combat XP
}

[Flags]
public enum CreatureAbility : uint
{
    None = 0,
    NoRetaliation = 1 << 0,
    DoubleStrike = 1 << 1,
    FireBreath = 1 << 2,
    FearAura = 1 << 3,
    Poison = 1 << 4,
    LifeDrain = 1 << 5,
    MagicResist = 1 << 6,
    UndeadSpirit = 1 << 7,
    SeaStrider = 1 << 8,
    Colossal = 1 << 9,
    ShieldWall = 1 << 10,
    ChargeBonus = 1 << 11,
    SacredAura = 1 << 12,
    CurseStrike = 1 << 13,
    RangedNoMeleePenalty = 1 << 14
}

public enum TownBuildingId : byte
{
    PendopoAgung = 0,     // Town Hall -> Capitol (+gold/day)
    BentengKeraton = 1,   // Citadel (+creature growth, defense)
    CandiIlmu = 2,        // Mage Guild (unlocks spells)
    PasarRempah = 3,      // Spice Market (resource exchange & spice income)
    PelabuhanPhinisi = 4, // Shipyard / Naval bonus
    BalaiDinasti = 5,     // Dynasty Hall (+legacy & morale)
    DwellingTier1 = 6,
    DwellingTier2 = 7,
    DwellingTier3 = 8,
    DwellingTier4 = 9,
    DwellingTier5 = 10,
    DwellingTier6 = 11,
    DwellingTier7 = 12
}

public enum CouncilDecreeId : byte
{
    None = 0,
    SumpahPalapa = 1,      // +15% Attack/Defense & +200 Move
    ArmadaRempah = 2,      // +600 Gold/day & +2 Spice/day
    SemadiResi = 3,        // +3 Spell Power & Full Mana regen
    WajibMiliter = 4       // +35% Weekly Creature Growth
}

public readonly record struct TileCoord(int X, int Y)
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ManhattanDistance(TileCoord other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ChebyshevDistance(TileCoord other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));

    public override string ToString() => $"({X},{Y})";
}

/// <summary>
/// Odd-r horizontal staggered hex coordinate used by the 15x11 tactical battlefield.
/// Zero-allocation cube distance and neighbor generation via Span.
/// </summary>
public readonly record struct HexCoord(int Col, int Row)
{
    public const int GridCols = 15;
    public const int GridRows = 11;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsInBounds() => (uint)Col < GridCols && (uint)Row < GridRows;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (int Q, int R, int S) ToCube()
    {
        int q = Col - ((Row - (Row & 1)) >> 1);
        int r = Row;
        return (q, r, -q - r);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int DistanceTo(HexCoord other)
    {
        var (q1, r1, s1) = ToCube();
        var (q2, r2, s2) = other.ToCube();
        return (Math.Abs(q1 - q2) + Math.Abs(r1 - r2) + Math.Abs(s1 - s2)) >> 1;
    }

    public int FillNeighbors(Span<HexCoord> buffer)
    {
        bool odd = (Row & 1) != 0;
        ReadOnlySpan<(int dc, int dr)> offsets = odd
            ? [(1, 0), (1, -1), (0, -1), (-1, 0), (0, 1), (1, 1)]
            : [(1, 0), (0, -1), (-1, -1), (-1, 0), (-1, 1), (0, 1)];

        int count = 0;
        for (int i = 0; i < 6; i++)
        {
            var n = new HexCoord(Col + offsets[i].dc, Row + offsets[i].dr);
            if (n.IsInBounds())
            {
                buffer[count++] = n;
            }
        }
        return count;
    }

    public override string ToString() => $"[{Col},{Row}]";
}

/// <summary>
/// Value-type resource container for zero-allocation economy math.
/// </summary>
public readonly record struct ResourceBundle(
    int Gold = 0,
    int Wood = 0,
    int Stone = 0,
    int Spice = 0,
    int Sulfur = 0,
    int Crystal = 0)
{
    public static readonly ResourceBundle Zero;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool CanAfford(in ResourceBundle cost) =>
        Gold >= cost.Gold &&
        Wood >= cost.Wood &&
        Stone >= cost.Stone &&
        Spice >= cost.Spice &&
        Sulfur >= cost.Sulfur &&
        Crystal >= cost.Crystal;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ResourceBundle operator +(in ResourceBundle a, in ResourceBundle b) =>
        new(a.Gold + b.Gold, a.Wood + b.Wood, a.Stone + b.Stone, a.Spice + b.Spice, a.Sulfur + b.Sulfur, a.Crystal + b.Crystal);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ResourceBundle operator -(in ResourceBundle a, in ResourceBundle b) =>
        new(a.Gold - b.Gold, a.Wood - b.Wood, a.Stone - b.Stone, a.Spice - b.Spice, a.Sulfur - b.Sulfur, a.Crystal - b.Crystal);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ResourceBundle operator *(in ResourceBundle a, int multiplier) =>
        new(a.Gold * multiplier, a.Wood * multiplier, a.Stone * multiplier, a.Spice * multiplier, a.Sulfur * multiplier, a.Crystal * multiplier);

    public ResourceBundle ClampNonNegative() =>
        new(Math.Max(0, Gold), Math.Max(0, Wood), Math.Max(0, Stone), Math.Max(0, Spice), Math.Max(0, Sulfur), Math.Max(0, Crystal));
}
