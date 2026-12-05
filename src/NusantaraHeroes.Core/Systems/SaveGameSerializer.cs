using System.Text.Json;
using System.Text.Json.Serialization;
using NusantaraHeroes.Core.Model;

namespace NusantaraHeroes.Core.Systems;

public sealed class GameSaveSnapshot
{
    public ExpansionId ExpansionId { get; set; }
    public FactionId PlayerFaction { get; set; }
    public string PrimaryHeroTemplateId { get; set; } = "gajah_mada";
    public int Day { get; set; }
    public int Week { get; set; }
    public int Month { get; set; }
    public SeasonPhase Season { get; set; }
    public int EclipseThreat { get; set; }
    public int KingdomProsperity { get; set; }
    public CouncilDecreeId ActiveDecree { get; set; }
    public int DecreeDaysRemaining { get; set; }
    public ResourceBundle HumanResources { get; set; }
    public List<string> CollectedSkyRelics { get; set; } = [];
    public string DynastyName { get; set; } = "";
    public int DynastyRank { get; set; }
    public int DynastyLegacy { get; set; }
    public int BattlesWon { get; set; }
    public int BossesDefeated { get; set; }
    public List<HeroSaveData> Heroes { get; set; } = [];
    public List<TownSaveData> Towns { get; set; } = [];
    public byte[] FogOfWar { get; set; } = [];
}

public sealed class HeroSaveData
{
    public string Id { get; set; } = "";
    public string TemplateId { get; set; } = "";
    public int OwnerPlayerId { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Level { get; set; }
    public int Experience { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int SpellPower { get; set; }
    public int Knowledge { get; set; }
    public int MovementPoints { get; set; }
    public int Mana { get; set; }
    public List<string> EquippedArtifacts { get; set; } = [];
    public List<string> LearnedSpells { get; set; } = [];
    public List<CreatureStackSaveData> Army { get; set; } = [];
}

public sealed class CreatureStackSaveData
{
    public string CreatureId { get; set; } = "";
    public int Count { get; set; }
}

public sealed class TownSaveData
{
    public string Id { get; set; } = "";
    public int OwnerPlayerId { get; set; }
    public int Prosperity { get; set; }
    public bool BuiltToday { get; set; }
    public List<TownBuildingId> BuiltBuildings { get; set; } = [];
    public Dictionary<int, int> AvailableCreatures { get; set; } = [];
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GameSaveSnapshot))]
public sealed partial class NusantaraSaveJsonContext : JsonSerializerContext;

/// <summary>
/// AOT-friendly, reflection-free save/load serializer for Nusantara Heroes campaigns.
/// </summary>
public static class SaveGameSerializer
{
    public static GameSaveSnapshot Capture(GameController controller)
    {
        return new GameSaveSnapshot
        {
            ExpansionId = controller.Expansion.Id,
            PlayerFaction = controller.HumanPlayer.Faction,
            PrimaryHeroTemplateId = controller.Heroes.FirstOrDefault(h => h.OwnerPlayerId == 0)?.TemplateId ?? "gajah_mada",
            Day = controller.Kingdom.Day,
            Week = controller.Kingdom.Week,
            Month = controller.Kingdom.Month,
            Season = controller.Kingdom.Season,
            EclipseThreat = controller.Kingdom.EclipseThreat,
            KingdomProsperity = controller.Kingdom.KingdomProsperity,
            ActiveDecree = controller.Kingdom.ActiveDecree,
            DecreeDaysRemaining = controller.Kingdom.DecreeDaysRemaining,
            HumanResources = controller.HumanPlayer.Resources,
            CollectedSkyRelics = [.. controller.HumanPlayer.CollectedSkyRelics],
            DynastyName = controller.Dynasty.LineageName,
            DynastyRank = controller.Dynasty.Rank,
            DynastyLegacy = controller.Dynasty.LegacyPoints,
            BattlesWon = controller.Dynasty.BattlesWon,
            BossesDefeated = controller.Dynasty.BossesDefeated,
            FogOfWar = controller.Map.FogSpan.ToArray(),
            Heroes = controller.Heroes.Select(h => new HeroSaveData
            {
                Id = h.Id,
                TemplateId = h.TemplateId,
                OwnerPlayerId = h.OwnerPlayerId,
                X = h.Position.X,
                Y = h.Position.Y,
                Level = h.Level,
                Experience = h.Experience,
                Attack = h.Attack,
                Defense = h.Defense,
                SpellPower = h.SpellPower,
                Knowledge = h.Knowledge,
                MovementPoints = h.MovementPoints,
                Mana = h.Mana,
                EquippedArtifacts = [.. h.EquippedArtifacts],
                LearnedSpells = [.. h.LearnedSpells],
                Army = h.Army.Select(s => new CreatureStackSaveData { CreatureId = s.CreatureId, Count = s.Count }).ToList()
            }).ToList(),
            Towns = controller.Towns.Select(t => new TownSaveData
            {
                Id = t.Id,
                OwnerPlayerId = t.OwnerPlayerId,
                Prosperity = t.Prosperity,
                BuiltToday = t.BuiltToday,
                BuiltBuildings = [.. t.BuiltBuildings],
                AvailableCreatures = new Dictionary<int, int>(t.AvailableCreaturesByTier)
            }).ToList()
        };
    }

    public static string SerializeToJson(GameController controller) =>
        JsonSerializer.Serialize(Capture(controller), NusantaraSaveJsonContext.Default.GameSaveSnapshot);

    public static bool RestoreFromJson(GameController controller, string json)
    {
        var snap = JsonSerializer.Deserialize(json, NusantaraSaveJsonContext.Default.GameSaveSnapshot);
        if (snap == null) return false;

        controller.StartNewExpedition(snap.ExpansionId, snap.PlayerFaction, snap.PrimaryHeroTemplateId);
        controller.Kingdom.Day = snap.Day;
        controller.Kingdom.Week = snap.Week;
        controller.Kingdom.Month = snap.Month;
        controller.Kingdom.Season = snap.Season;
        controller.Kingdom.EclipseThreat = snap.EclipseThreat;
        controller.Kingdom.KingdomProsperity = snap.KingdomProsperity;
        controller.Kingdom.ActiveDecree = snap.ActiveDecree;
        controller.Kingdom.DecreeDaysRemaining = snap.DecreeDaysRemaining;
        controller.HumanPlayer.Resources = snap.HumanResources;
        controller.HumanPlayer.CollectedSkyRelics.Clear();
        controller.HumanPlayer.CollectedSkyRelics.AddRange(snap.CollectedSkyRelics);

        controller.Dynasty.LineageName = snap.DynastyName;
        controller.Dynasty.Rank = snap.DynastyRank;
        controller.Dynasty.LegacyPoints = snap.DynastyLegacy;
        controller.Dynasty.BattlesWon = snap.BattlesWon;
        controller.Dynasty.BossesDefeated = snap.BossesDefeated;
        controller.Map.RestoreFog(snap.FogOfWar);

        foreach (var hs in snap.Heroes)
        {
            var hero = controller.Heroes.FirstOrDefault(h => h.Id == hs.Id);
            if (hero == null) continue;
            hero.Position = new TileCoord(hs.X, hs.Y);
            hero.Level = hs.Level;
            hero.Experience = hs.Experience;
            hero.Attack = hs.Attack;
            hero.Defense = hs.Defense;
            hero.SpellPower = hs.SpellPower;
            hero.Knowledge = hs.Knowledge;
            hero.MovementPoints = hs.MovementPoints;
            hero.Mana = hs.Mana;
            hero.EquippedArtifacts = [.. hs.EquippedArtifacts];
            hero.LearnedSpells = [.. hs.LearnedSpells];
            hero.Army.Clear();
            foreach (var s in hs.Army)
                hero.Army.Add(new CreatureStack { CreatureId = s.CreatureId, Count = s.Count });
        }

        foreach (var ts in snap.Towns)
        {
            var town = controller.Towns.FirstOrDefault(t => t.Id == ts.Id);
            if (town == null) continue;
            town.OwnerPlayerId = ts.OwnerPlayerId;
            town.Prosperity = ts.Prosperity;
            town.BuiltToday = ts.BuiltToday;
            town.BuiltBuildings = [.. ts.BuiltBuildings];
            town.AvailableCreaturesByTier = new Dictionary<int, int>(ts.AvailableCreatures);
        }

        return true;
    }

    public static void SaveToFile(GameController controller, string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, SerializeToJson(controller));
    }

    public static bool LoadFromFile(GameController controller, string path)
    {
        if (!File.Exists(path)) return false;
        return RestoreFromJson(controller, File.ReadAllText(path));
    }
}
