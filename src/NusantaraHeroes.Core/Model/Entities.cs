using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;

namespace NusantaraHeroes.Core.Model;

public sealed class CreatureStack
{
    public required string CreatureId { get; set; }
    public int Count { get; set; }

    public CreatureDefinition Definition => FactionCatalog.GetCreature(CreatureId);

    public CreatureStack Clone() => new() { CreatureId = CreatureId, Count = Count };
}

public sealed class Hero
{
    public const int MaxArmySlots = 7;

    public required string Id { get; set; }
    public required string TemplateId { get; set; }
    public required string Name { get; set; }
    public HeroClass HeroClass { get; set; }
    public FactionId Faction { get; set; }
    public int OwnerPlayerId { get; set; }
    public string PortraitKey { get; set; } = "gajah_mada";

    public TileCoord Position { get; set; }
    public bool IsOnShip { get; set; }
    public int Level { get; set; } = 1;
    public int Experience { get; set; }

    public int Attack { get; set; }
    public int Defense { get; set; }
    public int SpellPower { get; set; }
    public int Knowledge { get; set; }

    public int MovementPoints { get; set; } = 1600;
    public int MaxMovementPoints { get; set; } = 1600;
    public int Mana { get; set; } = 20;

    public List<CreatureStack> Army { get; set; } = new(MaxArmySlots);
    public List<string> EquippedArtifacts { get; set; } = [];
    public List<string> LearnedSpells { get; set; } = [];

    public int MaxMana => Math.Max(10, EffectiveKnowledge * 10);

    public int EffectiveAttack => Attack + SumArtifact(a => a.AttackBonus);
    public int EffectiveDefense => Defense + SumArtifact(a => a.DefenseBonus);
    public int EffectiveSpellPower => SpellPower + SumArtifact(a => a.SpellPowerBonus);
    public int EffectiveKnowledge => Knowledge + SumArtifact(a => a.KnowledgeBonus);
    public int EffectiveMorale => 1 + SumArtifact(a => a.MoraleBonus);
    public int EffectiveLuck => 1 + SumArtifact(a => a.LuckBonus);
    public int EffectiveMaxMovement => MaxMovementPoints + SumArtifact(a => a.MovementBonus);

    public int SkyRelicCount => EquippedArtifacts.Count(id => GameCatalogs.GetArtifact(id).IsSkyRelic);
    public bool HasCompleteSkyRelicSet => SkyRelicCount >= 7;

    public int XpForNextLevel => Level * 1000;

    private int SumArtifact(Func<ArtifactDefinition, int> selector)
    {
        int sum = 0;
        for (int i = 0; i < EquippedArtifacts.Count; i++)
        {
            sum += selector(GameCatalogs.GetArtifact(EquippedArtifacts[i]));
        }
        if (SkyRelicCount >= 3) sum += 2; // Partial Tujuh Pusaka set bonus
        if (SkyRelicCount >= 7) sum += 5; // Complete Tujuh Pusaka Langit bonus!
        return sum;
    }

    public bool AddExperience(int xp)
    {
        Experience += xp;
        bool leveled = false;
        while (Experience >= XpForNextLevel)
        {
            Experience -= XpForNextLevel;
            Level++;
            leveled = true;
            switch (HeroClass)
            {
                case HeroClass.Kesatria: Attack += 1; Defense += 1; break;
                case HeroClass.Pendekar: Attack += 2; Knowledge += (Level % 2 == 0 ? 1 : 0); break;
                case HeroClass.Resi: SpellPower += 1; Knowledge += 1; break;
                case HeroClass.DukunSakti: SpellPower += 2; Knowledge += (Level % 2 == 0 ? 1 : 0); break;
            }
            MaxMovementPoints += 50;
            Mana = MaxMana;
        }
        return leveled;
    }

    public bool TryAddCreatures(string creatureId, int count)
    {
        if (count <= 0) return false;
        for (int i = 0; i < Army.Count; i++)
        {
            if (string.Equals(Army[i].CreatureId, creatureId, StringComparison.Ordinal))
            {
                Army[i].Count += count;
                return true;
            }
        }
        if (Army.Count >= MaxArmySlots) return false;
        Army.Add(new CreatureStack { CreatureId = creatureId, Count = count });
        return true;
    }

    public int TotalArmyPower()
    {
        int total = 0;
        for (int i = 0; i < Army.Count; i++)
        {
            var def = Army[i].Definition;
            total += Army[i].Count * (def.MaxHp + (def.MinDamage + def.MaxDamage) * 3 + def.Tier * 15);
        }
        return total;
    }
}

public sealed class Town
{
    public required string Id { get; set; }
    public required LocalizedText Name { get; set; }
    public FactionId Faction { get; set; }
    public int OwnerPlayerId { get; set; }
    public TileCoord Position { get; set; }
    public int Prosperity { get; set; } = 65;
    public bool BuiltToday { get; set; }

    public HashSet<TownBuildingId> BuiltBuildings { get; set; } =
    [
        TownBuildingId.DwellingTier1,
        TownBuildingId.DwellingTier2
    ];

    public Dictionary<int, int> AvailableCreaturesByTier { get; set; } = new()
    {
        [1] = 18,
        [2] = 10,
        [3] = 0,
        [4] = 0,
        [5] = 0,
        [6] = 0,
        [7] = 0
    };

    public ResourceBundle DailyIncome()
    {
        int gold = 1000;
        int spice = 0;
        if (BuiltBuildings.Contains(TownBuildingId.PendopoAgung)) gold += 1500;
        if (BuiltBuildings.Contains(TownBuildingId.PasarRempah)) { gold += 500; spice += 2; }
        gold = (int)(gold * (0.85 + Prosperity * 0.003));
        return new ResourceBundle(Gold: gold, Spice: spice);
    }

    public void ApplyWeeklyGrowth(float multiplier = 1f)
    {
        if (BuiltBuildings.Contains(TownBuildingId.BentengKeraton)) multiplier *= 1.5f;
        var roster = FactionCatalog.GetFactionRoster(Faction);
        for (int tier = 1; tier <= 7; tier++)
        {
            var dwelling = (TownBuildingId)((int)TownBuildingId.DwellingTier1 + (tier - 1));
            if (!BuiltBuildings.Contains(dwelling)) continue;
            int growth = Math.Max(1, (int)MathF.Round(roster[tier - 1].WeeklyGrowth * multiplier));
            AvailableCreaturesByTier[tier] = AvailableCreaturesByTier.GetValueOrDefault(tier) + growth;
        }
    }
}

public enum BondKind : byte
{
    Acquaintance = 0,
    SumpahSedarah = 1,   // Blood Oath: +2 Attack & +1 Morale
    RivalTerhormat = 2,  // Honorable Rivalry: +15% XP & +1 Luck
    GuruDanMurid = 3     // Sage & Disciple: +2 SpellPower & +15% Mana
}

public sealed class HeroRelationship
{
    public required string HeroAId { get; set; }
    public required string HeroBId { get; set; }
    public required string HeroAName { get; set; }
    public required string HeroBName { get; set; }
    public int Affinity { get; set; } = 35; // 0-100
    public BondKind Bond { get; set; } = BondKind.SumpahSedarah;

    public string GetBonusSummary(GameLanguage lang) => Bond switch
    {
        BondKind.SumpahSedarah => lang == GameLanguage.English
            ? "+2 Attack, +1 Morale in combat"
            : "+2 Serangan, +1 Moral di pertempuran",
        BondKind.RivalTerhormat => lang == GameLanguage.English
            ? "+15% Combat XP, +1 Luck"
            : "+15% XP Pertempuran, +1 Keberuntungan",
        BondKind.GuruDanMurid => lang == GameLanguage.English
            ? "+2 Spell Power, +10 Max Mana"
            : "+2 Daya Sihir, +10 Sakti Maks",
        _ => lang == GameLanguage.English ? "Growing camaraderie" : "Persahabatan bertumbuh"
    };
}

public sealed class DynastyState
{
    public string LineageName { get; set; } = "Wangsa Surya Dwipantara";
    public int Rank { get; set; } = 1;
    public int LegacyPoints { get; set; } = 60;
    public int Generation { get; set; } = 1;
    public int BattlesWon { get; set; }
    public int BossesDefeated { get; set; }
    public List<string> UnlockedPerks { get; set; } = ["Darah Pendiri (+10% Emas Harian)"];

    public int LegacyForNextRank => Rank * 150;

    public bool AddLegacy(int points)
    {
        LegacyPoints += points;
        bool rankedUp = false;
        while (LegacyPoints >= LegacyForNextRank)
        {
            LegacyPoints -= LegacyForNextRank;
            Rank++;
            rankedUp = true;
            if (Rank == 2 && UnlockedPerks.Count < 2)
                UnlockedPerks.Add("Warisan Bhayangkara (+1 Serangan & Pertahanan semua pahlawan)");
            else if (Rank == 3 && UnlockedPerks.Count < 3)
                UnlockedPerks.Add("Restu Leluhur (+20% Pertumbuhan Makhluk di seluruh Keraton)");
            else if (Rank == 4 && UnlockedPerks.Count < 4)
                UnlockedPerks.Add("Tahta Nusantara (+2 Daya Sihir & +2 Moral seluruh pasukan)");
        }
        return rankedUp;
    }

    public int HeroStatBonus => Rank >= 2 ? 1 : 0;
    public int SpellAndMoraleBonus => Rank >= 4 ? 2 : 0;
}

public sealed class LivingKingdomState
{
    public int Day { get; set; } = 1;
    public int Week { get; set; } = 1;
    public int Month { get; set; } = 1;
    public SeasonPhase Season { get; set; } = SeasonPhase.MusimKemarau;
    public int EclipseThreat { get; set; } = 22; // 0..100
    public int KingdomProsperity { get; set; } = 68; // 0..100
    public CouncilDecreeId ActiveDecree { get; set; } = CouncilDecreeId.None;
    public int DecreeDaysRemaining { get; set; }

    public int TotalDays => (Month - 1) * 28 + (Week - 1) * 7 + Day;
}

public sealed class PlayerState
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public FactionId Faction { get; set; }
    public bool IsHuman { get; set; }
    public ResourceBundle Resources { get; set; } = new(Gold: 8500, Wood: 14, Stone: 12, Spice: 6, Sulfur: 4, Crystal: 5);
    public List<string> OwnedMineCoords { get; set; } = [];
    public List<string> CollectedSkyRelics { get; set; } = [];
}

public sealed class ChronicleEntry
{
    public int Day { get; set; }
    public required LocalizedText Message { get; set; }
}
