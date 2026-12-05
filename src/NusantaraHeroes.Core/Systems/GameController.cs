using NusantaraHeroes.Core.Combat;
using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;
using NusantaraHeroes.Core.World;

namespace NusantaraHeroes.Core.Systems;

public sealed record BattleContext(
    HexBattleEngine Engine,
    Hero Attacker,
    TileCoord ObjectCoord,
    MapObject? MapObject,
    Hero? RivalHero,
    Town? RivalTown);

public enum GameVictoryState : byte
{
    Playing = 0,
    VictoryBySkyRelics = 1,
    VictoryByBossDefeat = 2,
    Defeat = 3
}

/// <summary>
/// Central turn-based strategy RPG controller orchestrating all archipelago systems:
/// Adventure exploration, Town management, Tactical Hex Combat, Living Kingdom,
/// Hero Relationships, Dynasty progression, Mythological Events, and Royal Decrees.
/// </summary>
public sealed class GameController
{
    private readonly ArchipelagoPathfinder _pathfinder = new();
    private readonly List<PathStep> _plannedPath = new(64);

    public ExpansionDefinition Expansion { get; private set; } = GameCatalogs.GetExpansion(ExpansionId.RiseOfMajapahit);
    public ArchipelagoMap Map { get; private set; } = new(28, 22);
    public List<PlayerState> Players { get; } = [];
    public List<Town> Towns { get; } = [];
    public List<Hero> Heroes { get; } = [];
    public List<HeroRelationship> Relationships { get; } = [];
    public DynastyState Dynasty { get; } = new();
    public LivingKingdomState Kingdom { get; } = new();
    public List<ChronicleEntry> Chronicle { get; } = [];

    public string SelectedHeroId { get; set; } = string.Empty;
    public string SelectedTownId { get; set; } = string.Empty;
    public MythologicalEventDefinition? PendingEvent { get; private set; }
    public BattleContext? ActiveBattle { get; private set; }
    public GameVictoryState VictoryState { get; private set; } = GameVictoryState.Playing;
    public TileCoord BossCoord { get; private set; }
    public IReadOnlyList<PathStep> PlannedPath => _plannedPath;

    public PlayerState HumanPlayer => Players[0];
    public Hero? SelectedHero => Heroes.FirstOrDefault(h => h.Id == SelectedHeroId && h.OwnerPlayerId == 0)
                                 ?? Heroes.FirstOrDefault(h => h.OwnerPlayerId == 0);
    public Town? SelectedTown => Towns.FirstOrDefault(t => t.Id == SelectedTownId && t.OwnerPlayerId == 0)
                                 ?? Towns.FirstOrDefault(t => t.OwnerPlayerId == 0);

    public event Action<LocalizedText>? NotificationRaised;
    public event Action<BattleContext>? BattleStarted;
    public event Action<BattleOutcome>? BattleFinished;
    public event Action<MythologicalEventDefinition>? MythologicalEventTriggered;
    public event Action? StateChanged;

    public void StartNewExpedition(ExpansionId expansionId, FactionId playerFaction, string heroTemplateId)
    {
        Expansion = GameCatalogs.GetExpansion(expansionId);
        FactionId rivalFaction = playerFaction == FactionId.AlamGaib ? FactionId.Majapahit : FactionId.AlamGaib;

        var world = ArchipelagoMapGenerator.Generate(Expansion, playerFaction, heroTemplateId, rivalFaction);
        Map = world.Map;
        BossCoord = world.BossCoord;

        Players.Clear();
        Players.Add(new PlayerState
        {
            Id = 0,
            Name = FactionCatalog.GetFaction(playerFaction).Name.Id,
            Faction = playerFaction,
            IsHuman = true,
            Resources = new ResourceBundle(Gold: 9500, Wood: 16, Stone: 14, Spice: 8, Sulfur: 5, Crystal: 6)
        });
        Players.Add(new PlayerState
        {
            Id = 1,
            Name = FactionCatalog.GetFaction(rivalFaction).Name.Id,
            Faction = rivalFaction,
            IsHuman = false
        });

        Towns.Clear();
        Towns.AddRange(world.Towns);
        Heroes.Clear();
        Heroes.AddRange(world.Heroes);

        SelectedHeroId = Heroes[0].Id;
        SelectedTownId = Towns[0].Id;

        Relationships.Clear();
        if (Heroes.Count >= 2)
        {
            Relationships.Add(new HeroRelationship
            {
                HeroAId = Heroes[0].Id,
                HeroBId = Heroes[1].Id,
                HeroAName = Heroes[0].Name,
                HeroBName = Heroes[1].Name,
                Affinity = 45,
                Bond = BondKind.SumpahSedarah
            });
        }

        Dynasty.LineageName = $"Wangsa {FactionCatalog.GetFaction(playerFaction).Name.Id}";
        Dynasty.Rank = 1;
        Dynasty.LegacyPoints = 60;
        Dynasty.Generation = 1;
        Dynasty.BattlesWon = 0;
        Dynasty.BossesDefeated = 0;

        Kingdom.Day = 1;
        Kingdom.Week = 1;
        Kingdom.Month = 1;
        Kingdom.Season = SeasonPhase.MusimKemarau;
        Kingdom.EclipseThreat = 22;
        Kingdom.KingdomProsperity = 68;
        Kingdom.ActiveDecree = CouncilDecreeId.None;
        Kingdom.DecreeDaysRemaining = 0;

        PendingEvent = null;
        ActiveBattle = null;
        VictoryState = GameVictoryState.Playing;
        _plannedPath.Clear();
        Chronicle.Clear();

        AddChronicle(Expansion.StoryIntro);
        AddChronicle(new(
            $"Ekspedisi dimulai! {Heroes[0].Name} memimpin {FactionCatalog.GetFaction(playerFaction).Name.Id} mencari Tujuh Pusaka Langit.",
            $"Expedition begins! {Heroes[0].Name} leads {FactionCatalog.GetFaction(playerFaction).Name.En} in search of the Seven Sky Relics."));

        StateChanged?.Invoke();
    }

    /// <summary>Launches an immediate Colossal Boss Battle preview (e.g. from Main Menu quick mode).</summary>
    public BattleContext StartQuickColossalBossEncounter(FactionId playerFaction = FactionId.Majapahit, string heroTemplateId = "gajah_mada")
    {
        StartNewExpedition(ExpansionId.WrathOfBataraKala, playerFaction, heroTemplateId);
        var hero = SelectedHero!;
        hero.Level = 6;
        hero.Attack += 5;
        hero.Defense += 4;
        hero.SpellPower += 4;
        hero.Knowledge += 3;
        hero.Mana = hero.MaxMana;
        hero.EquippedArtifacts.Add("keris_mpu_gandring");
        hero.EquippedArtifacts.Add("mahkota_sriwijaya");
        hero.LearnedSpells.Add("hujan_meteor_pusaka");
        hero.LearnedSpells.Add("bangkitkan_leluhur");
        hero.Army.Clear();
        var roster = FactionCatalog.GetFactionRoster(playerFaction);
        hero.TryAddCreatures(roster[1].Id, 24);
        hero.TryAddCreatures(roster[3].Id, 16);
        hero.TryAddCreatures(roster[4].Id, 10);
        hero.TryAddCreatures(roster[5].Id, 5);
        hero.TryAddCreatures(roster[6].Id, 3);

        var bossObj = Map.TileAt(BossCoord).Object!;
        return BeginBattle(hero, bossObj.GuardArmy!, BossCoord, bossObj, rivalHero: null, rivalTown: null, volcanic: true);
    }

    public BattleContext StartQuickTacticalSkirmish(FactionId playerFaction = FactionId.Majapahit)
    {
        StartNewExpedition(ExpansionId.RiseOfMajapahit, playerFaction, "gajah_mada");
        var hero = SelectedHero!;
        hero.EquippedArtifacts.Add("keris_mpu_gandring");
        var enemies = new List<CreatureStack>
        {
            new() { CreatureId = "gai_pocong", Count = 14 },
            new() { CreatureId = "gai_kuntilanak", Count = 8 },
            new() { CreatureId = "bal_rangda", Count = 5 },
            new() { CreatureId = "gai_banaspati", Count = 4 },
            new() { CreatureId = "bal_barong_agung", Count = 1 }
        };
        return BeginBattle(hero, enemies, new TileCoord(hero.Position.X + 2, hero.Position.Y), null, null, null, volcanic: false);
    }

    public bool PlanPathTo(TileCoord destination)
    {
        var hero = SelectedHero;
        if (hero == null || ActiveBattle != null) return false;

        return _pathfinder.FindPath(
            Map,
            hero.Position,
            destination,
            hero.IsOnShip,
            Kingdom.Season,
            _plannedPath,
            c => Heroes.Any(other => other.Id != hero.Id && other.Position == c));
    }

    public void ClearPlannedPath() => _plannedPath.Clear();

    /// <summary>Moves the currently selected hero along the planned path as far as MovementPoints allow.</summary>
    public bool ExecutePlannedMove()
    {
        var hero = SelectedHero;
        if (hero == null || _plannedPath.Count == 0 || ActiveBattle != null) return false;

        int spentPrev = 0;
        bool movedAny = false;

        for (int i = 0; i < _plannedPath.Count; i++)
        {
            var step = _plannedPath[i];
            int stepDelta = step.CumulativeCost - spentPrev;
            if (hero.MovementPoints < stepDelta)
                break;

            spentPrev = step.CumulativeCost;
            hero.MovementPoints -= stepDelta;
            hero.Position = step.Coord;
            hero.IsOnShip = step.RequiresShip;
            movedAny = true;

            Map.RevealAround(hero.Position, 5);

            // Check if stepping near another friendly hero -> deepen Relationship!
            BoostNearbyRelationships(hero);

            // Check interaction on tile
            var obj = Map.TileAt(hero.Position).Object;
            var enemyHero = Heroes.FirstOrDefault(h => h.OwnerPlayerId != hero.OwnerPlayerId && h.Position == hero.Position);
            if (enemyHero != null)
            {
                _plannedPath.Clear();
                BeginBattle(hero, enemyHero.Army, hero.Position, null, enemyHero, null, volcanic: false);
                StateChanged?.Invoke();
                return true;
            }

            if (obj != null)
            {
                bool stopped = HandleMapObjectInteraction(hero, hero.Position, obj);
                if (stopped)
                {
                    _plannedPath.Clear();
                    StateChanged?.Invoke();
                    return true;
                }
            }
        }

        if (movedAny)
        {
            _plannedPath.RemoveAll(s => s.Coord == hero.Position || s.CumulativeCost <= spentPrev);
            StateChanged?.Invoke();
        }
        return movedAny;
    }

    public bool TryInteractOrMoveTo(TileCoord target)
    {
        var hero = SelectedHero;
        if (hero == null) return false;

        if (_plannedPath.Count > 0 && _plannedPath[^1].Coord == target)
        {
            return ExecutePlannedMove();
        }

        if (PlanPathTo(target))
        {
            StateChanged?.Invoke();
            return true;
        }
        return false;
    }

    private bool HandleMapObjectInteraction(Hero hero, TileCoord coord, MapObject obj)
    {
        switch (obj.Kind)
        {
            case MapObjectKind.ResourceChest:
                HumanPlayer.Resources += obj.RewardResources;
                Map.TileAt(coord).Object = null;
                Notify(new(
                    $"{hero.Name} menemukan peti harta: +{obj.RewardResources.Gold} Mas!",
                    $"{hero.Name} opens treasure chest: +{obj.RewardResources.Gold} Gold!"));
                return true;

            case MapObjectKind.GoldMine:
            case MapObjectKind.TimberMill:
            case MapObjectKind.StoneQuarry:
            case MapObjectKind.SpiceMarket:
            case MapObjectKind.SulfurPit:
            case MapObjectKind.CrystalShrine:
                if (obj.OwnerPlayerId != hero.OwnerPlayerId)
                {
                    obj.OwnerPlayerId = hero.OwnerPlayerId;
                    string key = $"{coord.X},{coord.Y}";
                    if (!HumanPlayer.OwnedMineCoords.Contains(key)) HumanPlayer.OwnedMineCoords.Add(key);
                    Dynasty.AddLegacy(15);
                    Notify(new(
                        $"{hero.Name} menguasai {obj.Label.Id}!",
                        $"{hero.Name} claims {obj.Label.En}!"));
                }
                return true;

            case MapObjectKind.CandiShrine:
                if (obj.PayloadId != null && !hero.LearnedSpells.Contains(obj.PayloadId))
                {
                    hero.LearnedSpells.Add(obj.PayloadId);
                    var sp = GameCatalogs.GetSpell(obj.PayloadId);
                    Notify(new(
                        $"{hero.Name} mempelajari ilmu suci: {sp.Name.Id}!",
                        $"{hero.Name} learns sacred spell: {sp.Name.En}!"));
                }
                hero.Mana = hero.MaxMana;
                obj.Visited = true;
                return true;

            case MapObjectKind.BanyanSanctuary:
                if (!obj.Visited)
                {
                    hero.MovementPoints += 400;
                    hero.AddExperience(300);
                    obj.Visited = true;
                    Notify(new(
                        $"{hero.Name} bertapa di Beringin Keramat (+400 Gerak, +300 XP)!",
                        $"{hero.Name} meditates at the Sacred Banyan (+400 Move, +300 XP)!"));
                }
                return true;

            case MapObjectKind.Harbor:
                Notify(new(
                    $"Pelabuhan Phinisi siap! Klik laut untuk berlayar melintasi selat.",
                    $"Phinisi Harbor ready! Click water tiles to sail across the strait."));
                return false;

            case MapObjectKind.Town:
                var town = Towns.FirstOrDefault(t => t.Id == obj.PayloadId);
                if (town != null && town.OwnerPlayerId == hero.OwnerPlayerId)
                {
                    SelectedTownId = town.Id;
                    hero.Mana = hero.MaxMana;
                    if (town.BuiltBuildings.Contains(TownBuildingId.CandiIlmu))
                    {
                        foreach (var sp in GameCatalogs.Spells.Where(s => s.Tier <= 2))
                        {
                            if (!hero.LearnedSpells.Contains(sp.Id)) hero.LearnedSpells.Add(sp.Id);
                        }
                    }
                    return true;
                }
                if (town != null && town.OwnerPlayerId != hero.OwnerPlayerId)
                {
                    var garrison = new List<CreatureStack>
                    {
                        new() { CreatureId = FactionCatalog.GetTierCreature(town.Faction, 2).Id, Count = 10 },
                        new() { CreatureId = FactionCatalog.GetTierCreature(town.Faction, 4).Id, Count = 5 },
                        new() { CreatureId = FactionCatalog.GetTierCreature(town.Faction, 6).Id, Count = 2 }
                    };
                    BeginBattle(hero, garrison, coord, obj, rivalHero: null, rivalTown: town, volcanic: false);
                    return true;
                }
                return true;

            case MapObjectKind.NeutralArmy:
            case MapObjectKind.PusakaObelisk:
            case MapObjectKind.ColossalBossLair:
                if (obj.GuardArmy is { Count: > 0 })
                {
                    bool volcanic = obj.Kind == MapObjectKind.ColossalBossLair || Map.TileAt(coord).Terrain == TerrainType.VolcanicAsh;
                    BeginBattle(hero, obj.GuardArmy, coord, obj, rivalHero: null, rivalTown: null, volcanic);
                    return true;
                }
                return true;
        }
        return false;
    }

    private BattleContext BeginBattle(
        Hero attacker,
        IReadOnlyList<CreatureStack> defenders,
        TileCoord coord,
        MapObject? mapObject,
        Hero? rivalHero,
        Town? rivalTown,
        bool volcanic)
    {
        int relBonus = GetHeroRelationshipCombatBonus(attacker.Id);
        int decreeBonus = Kingdom.ActiveDecree == CouncilDecreeId.SumpahPalapa ? 2 : 0;
        var engine = new HexBattleEngine(
            attacker,
            defenders,
            rivalHero,
            relationshipAttackBonus: relBonus + decreeBonus,
            dynastyStatBonus: Dynasty.HeroStatBonus,
            volcanicBackdrop: volcanic,
            seed: Expansion.MapSeed + Kingdom.TotalDays * 31 + coord.X * 7 + coord.Y);

        var ctx = new BattleContext(engine, attacker, coord, mapObject, rivalHero, rivalTown);
        ActiveBattle = ctx;
        BattleStarted?.Invoke(ctx);
        return ctx;
    }

    public void CompleteActiveBattle()
    {
        if (ActiveBattle == null) return;
        var ctx = ActiveBattle;
        var outcome = ctx.Engine.Outcome;
        ctx.Engine.SyncSurvivorsToAttacker();

        if (outcome == BattleOutcome.AttackerVictory)
        {
            Dynasty.BattlesWon++;
            Dynasty.AddLegacy(ctx.Engine.IsColossalBossBattle ? 120 : 35);
            int xp = Math.Max(350, ctx.Engine.TotalXpEarned);
            if (Kingdom.Season == SeasonPhase.GerhanaKala) xp = (int)(xp * 1.2f);
            bool leveled = ctx.Attacker.AddExperience(xp);

            // Boost relationship affinity after triumphant battle
            foreach (var rel in Relationships.Where(r => r.HeroAId == ctx.Attacker.Id || r.HeroBId == ctx.Attacker.Id))
                rel.Affinity = Math.Min(100, rel.Affinity + 8);

            if (ctx.RivalHero != null)
                Heroes.Remove(ctx.RivalHero);

            if (ctx.RivalTown != null)
            {
                ctx.RivalTown.OwnerPlayerId = ctx.Attacker.OwnerPlayerId;
                if (ctx.MapObject != null) ctx.MapObject.OwnerPlayerId = ctx.Attacker.OwnerPlayerId;
                Notify(new($"Keraton {ctx.RivalTown.Name.Id} berhasil ditaklukkan!", $"{ctx.RivalTown.Name.En} has been conquered!"));
            }
            else if (ctx.MapObject != null)
            {
                if (ctx.MapObject.Kind == MapObjectKind.PusakaObelisk && ctx.MapObject.PayloadId != null)
                {
                    var art = GameCatalogs.GetArtifact(ctx.MapObject.PayloadId);
                    if (!ctx.Attacker.EquippedArtifacts.Contains(art.Id))
                        ctx.Attacker.EquippedArtifacts.Add(art.Id);
                    if (!HumanPlayer.CollectedSkyRelics.Contains(art.Id))
                        HumanPlayer.CollectedSkyRelics.Add(art.Id);
                    Map.TileAt(ctx.ObjectCoord).Object = null;
                    Kingdom.EclipseThreat = Math.Max(0, Kingdom.EclipseThreat - 12);
                    Notify(new(
                        $"PUSAKA LANGIT DIPEROLEH: {art.Name.Id}! ({HumanPlayer.CollectedSkyRelics.Count}/3 untuk Kemenangan)",
                        $"SKY RELIC CLAIMED: {art.Name.En}! ({HumanPlayer.CollectedSkyRelics.Count}/3 for Victory)"));
                }
                else if (ctx.MapObject.Kind == MapObjectKind.ColossalBossLair)
                {
                    Dynasty.BossesDefeated++;
                    Map.TileAt(ctx.ObjectCoord).Object = null;
                    VictoryState = GameVictoryState.VictoryByBossDefeat;
                    Notify(new(
                        "LEGENDA ABADI! Boss Kolosal Nusantara telah ditaklukkan dan segel Batara Kala dipulihkan!",
                        "ETERNAL LEGEND! The Colossal Boss is vanquished and Batara Kala's seal is restored!"));
                }
                else if (ctx.MapObject.Kind == MapObjectKind.NeutralArmy)
                {
                    Map.TileAt(ctx.ObjectCoord).Object = null;
                    HumanPlayer.Resources += new ResourceBundle(Gold: 900, Crystal: 1);
                }
            }

            if (leveled)
            {
                Notify(new(
                    $"{ctx.Attacker.Name} naik ke Tingkat {ctx.Attacker.Level}!",
                    $"{ctx.Attacker.Name} reached Level {ctx.Attacker.Level}!"));
            }

            if (VictoryState == GameVictoryState.Playing && HumanPlayer.CollectedSkyRelics.Count >= 3)
            {
                VictoryState = GameVictoryState.VictoryBySkyRelics;
                Notify(new(
                    "KEMENANGAN DWIPANTARA! Tujuh Pusaka Langit telah bangkit menyatukan Nusantara!",
                    "ARCHIPELAGO VICTORY! The Sky Relics awaken to unite Nusantara!"));
            }
        }
        else if (outcome == BattleOutcome.DefenderVictory)
        {
            // Keep hero alive at capital with small rally garrison so campaign never soft-locks
            var capital = Towns.FirstOrDefault(t => t.OwnerPlayerId == 0);
            if (capital != null)
            {
                ctx.Attacker.Position = capital.Position;
                var tier1 = FactionCatalog.GetTierCreature(ctx.Attacker.Faction, 1);
                ctx.Attacker.TryAddCreatures(tier1.Id, 10);
            }
            Notify(new(
                $"{ctx.Attacker.Name} mundur ke Keraton untuk menyusun ulang pasukan.",
                $"{ctx.Attacker.Name} retreats to the Keraton to regroup."));
        }

        ActiveBattle = null;
        BattleFinished?.Invoke(outcome);
        StateChanged?.Invoke();
    }

    // ============================== TOWN MANAGEMENT ==============================

    public bool TryConstructBuilding(Town town, TownBuildingId buildingId)
    {
        if (town.OwnerPlayerId != 0 || town.BuiltToday || town.BuiltBuildings.Contains(buildingId))
            return false;

        var def = GameCatalogs.GetBuilding(buildingId);
        if (!HumanPlayer.Resources.CanAfford(def.Cost)) return false;

        HumanPlayer.Resources -= def.Cost;
        town.BuiltBuildings.Add(buildingId);
        town.BuiltToday = true;
        town.Prosperity = Math.Min(100, town.Prosperity + 4);

        if (def.DwellingTier > 0)
        {
            var creature = FactionCatalog.GetTierCreature(town.Faction, def.DwellingTier);
            town.AvailableCreaturesByTier[def.DwellingTier] =
                town.AvailableCreaturesByTier.GetValueOrDefault(def.DwellingTier) + creature.WeeklyGrowth;
        }

        if (buildingId == TownBuildingId.PelabuhanPhinisi)
        {
            foreach (var h in Heroes.Where(h => h.OwnerPlayerId == 0))
            {
                h.MaxMovementPoints += 250;
                h.MovementPoints += 250;
            }
        }

        Dynasty.AddLegacy(20);
        Notify(new(
            $"{def.Name.Id} selesai dibangun di {town.Name.Id}!",
            $"{def.Name.En} constructed in {town.Name.En}!"));
        StateChanged?.Invoke();
        return true;
    }

    public bool TryRecruitCreature(Town town, int tier, int amount)
    {
        var hero = SelectedHero;
        if (hero == null || town.OwnerPlayerId != 0 || amount <= 0) return false;
        int available = town.AvailableCreaturesByTier.GetValueOrDefault(tier);
        int count = Math.Min(available, amount);
        if (count <= 0) return false;

        var def = FactionCatalog.GetTierCreature(town.Faction, tier);
        var totalCost = def.Cost * count;
        if (!HumanPlayer.Resources.CanAfford(totalCost)) return false;

        if (!hero.TryAddCreatures(def.Id, count)) return false;
        HumanPlayer.Resources -= totalCost;
        town.AvailableCreaturesByTier[tier] = available - count;

        Notify(new(
            $"Merekrut {count} {def.Name.Id} ke pasukan {hero.Name}!",
            $"Recruited {count} {def.Name.En} into {hero.Name}'s army!"));
        StateChanged?.Invoke();
        return true;
    }

    // ============================== MODERN SYSTEMS ==============================

    public bool TryIssueCouncilDecree(CouncilDecreeId decreeId)
    {
        var def = GameCatalogs.Decrees.FirstOrDefault(d => d.Id == decreeId);
        if (def == null) return false;
        if (!HumanPlayer.Resources.CanAfford(def.ActivationCost)) return false;

        HumanPlayer.Resources -= def.ActivationCost;
        Kingdom.ActiveDecree = decreeId;
        Kingdom.DecreeDaysRemaining = 7;

        if (decreeId == CouncilDecreeId.SumpahPalapa)
        {
            foreach (var h in Heroes.Where(h => h.OwnerPlayerId == 0)) h.MovementPoints += 250;
        }
        else if (decreeId == CouncilDecreeId.SemadiResi)
        {
            foreach (var h in Heroes.Where(h => h.OwnerPlayerId == 0)) h.Mana = h.MaxMana;
        }

        Notify(new($"Titah ditetapkan: {def.Name.Id}!", $"Royal Decree issued: {def.Name.En}!"));
        StateChanged?.Invoke();
        return true;
    }

    public void ResolveMythologicalEvent(string choiceId)
    {
        if (PendingEvent == null) return;
        var choice = PendingEvent.Choices.FirstOrDefault(c => c.Id == choiceId) ?? PendingEvent.Choices[0];

        HumanPlayer.Resources = (HumanPlayer.Resources + choice.ResourceDelta).ClampNonNegative();
        Kingdom.EclipseThreat = Math.Clamp(Kingdom.EclipseThreat + choice.EclipseThreatDelta, 0, 100);
        Kingdom.KingdomProsperity = Math.Clamp(Kingdom.KingdomProsperity + choice.ProsperityDelta, 0, 100);
        Dynasty.AddLegacy(choice.DynastyLegacyDelta);

        if (SelectedHero is { } hero)
        {
            if (choice.HeroManaDelta != 0) hero.Mana = Math.Clamp(hero.Mana + choice.HeroManaDelta, 0, hero.MaxMana);
            if (choice.HeroXpDelta > 0) hero.AddExperience(choice.HeroXpDelta);
            if (choice.BonusCreatureId != null && choice.BonusCreatureCount > 0)
            {
                string cId = choice.BonusCreatureId switch
                {
                    "TIER1" => FactionCatalog.GetTierCreature(hero.Faction, 1).Id,
                    "TIER4" => FactionCatalog.GetTierCreature(hero.Faction, 4).Id,
                    _ => choice.BonusCreatureId
                };
                hero.TryAddCreatures(cId, choice.BonusCreatureCount);
            }
        }

        Notify(choice.OutcomeText);
        PendingEvent = null;
        StateChanged?.Invoke();
    }

    public int GetHeroRelationshipCombatBonus(string heroId)
    {
        int bonus = 0;
        for (int i = 0; i < Relationships.Count; i++)
        {
            var r = Relationships[i];
            if ((r.HeroAId == heroId || r.HeroBId == heroId) && r.Affinity >= 40 && r.Bond == BondKind.SumpahSedarah)
                bonus += 2;
        }
        return bonus;
    }

    private void BoostNearbyRelationships(Hero mover)
    {
        foreach (var other in Heroes)
        {
            if (other.Id == mover.Id || other.OwnerPlayerId != mover.OwnerPlayerId) continue;
            if (mover.Position.ChebyshevDistance(other.Position) <= 3)
            {
                var rel = Relationships.FirstOrDefault(r =>
                    (r.HeroAId == mover.Id && r.HeroBId == other.Id) ||
                    (r.HeroAId == other.Id && r.HeroBId == mover.Id));
                if (rel != null && rel.Affinity < 100)
                {
                    rel.Affinity = Math.Min(100, rel.Affinity + 3);
                }
            }
        }
    }

    // ============================== END TURN / LIVING KINGDOM ==============================

    public void EndTurn()
    {
        if (ActiveBattle != null || PendingEvent != null) return;

        // 1. Advance Calendar
        Kingdom.Day++;
        bool newWeek = false;
        if (Kingdom.Day > 7)
        {
            Kingdom.Day = 1;
            Kingdom.Week++;
            newWeek = true;
            if (Kingdom.Week > 4)
            {
                Kingdom.Week = 1;
                Kingdom.Month++;
            }
        }

        // 2. Daily Income (Towns + Mines + Dynasty + Decree)
        var daily = ResourceBundle.Zero;
        foreach (var town in Towns.Where(t => t.OwnerPlayerId == 0))
        {
            daily += town.DailyIncome();
            town.BuiltToday = false;
        }

        for (int y = 0; y < Map.Height; y++)
        {
            for (int x = 0; x < Map.Width; x++)
            {
                var obj = Map.TileAt(x, y).Object;
                if (obj != null && obj.OwnerPlayerId == 0 && obj.RewardResources != ResourceBundle.Zero)
                    daily += obj.RewardResources;
            }
        }

        if (Kingdom.ActiveDecree == CouncilDecreeId.ArmadaRempah)
            daily += new ResourceBundle(Gold: 700, Spice: 2);
        if (Kingdom.Season == SeasonPhase.MusimKemarau)
            daily += new ResourceBundle(Gold: daily.Gold / 10);

        // Dynasty Rank 1 perk: +10% gold
        daily += new ResourceBundle(Gold: daily.Gold / 10);
        HumanPlayer.Resources += daily;

        // 3. Refresh Hero movement & mana
        int decreeMoveBonus = Kingdom.ActiveDecree == CouncilDecreeId.SumpahPalapa ? 250 : 0;
        foreach (var hero in Heroes.Where(h => h.OwnerPlayerId == 0))
        {
            hero.MovementPoints = hero.EffectiveMaxMovement + decreeMoveBonus;
            int manaRegen = Kingdom.Season == SeasonPhase.MusimHujan ? 12 : 6;
            if (Kingdom.ActiveDecree == CouncilDecreeId.SemadiResi) hero.Mana = hero.MaxMana;
            else hero.Mana = Math.Min(hero.MaxMana, hero.Mana + manaRegen);
        }

        if (Kingdom.DecreeDaysRemaining > 0)
        {
            Kingdom.DecreeDaysRemaining--;
            if (Kingdom.DecreeDaysRemaining == 0) Kingdom.ActiveDecree = CouncilDecreeId.None;
        }

        // 4. Weekly Living Kingdom cycle: creature growth, season shift, dynasty legacy
        if (newWeek)
        {
            Kingdom.Season = (SeasonPhase)(((int)Kingdom.Season + 1) % 4);
            Kingdom.EclipseThreat = Math.Min(100, Kingdom.EclipseThreat + 6);

            float growthMult = 1.0f;
            if (Kingdom.Season == SeasonPhase.MusimHujan) growthMult *= 1.2f;
            if (Kingdom.ActiveDecree == CouncilDecreeId.WajibMiliter) growthMult *= 1.4f;
            if (Dynasty.Rank >= 3) growthMult *= 1.2f;

            foreach (var town in Towns)
            {
                town.ApplyWeeklyGrowth(growthMult);
                if (town.OwnerPlayerId == 0 && town.BuiltBuildings.Contains(TownBuildingId.BalaiDinasti))
                    Dynasty.AddLegacy(25);
            }

            Notify(new(
                $"Pekan Baru ({Kingdom.Week}) — Musim berganti ke {Kingdom.Season}! Pasukan baru siap direkrut di Keraton.",
                $"New Week ({Kingdom.Week}) — Season shifts to {Kingdom.Season}! New troops ready at Keraton."));
        }

        // 5. Simple Rival AI hero patrol
        RunRivalAiTurn();

        // 6. Trigger Mythological Event every 3 days (Day 3, Day 6, etc.)
        if (Kingdom.TotalDays % 3 == 0 && VictoryState == GameVictoryState.Playing)
        {
            int idx = (Kingdom.TotalDays / 3 - 1) % GameCatalogs.MythologicalEvents.Count;
            PendingEvent = GameCatalogs.MythologicalEvents[idx];
            MythologicalEventTriggered?.Invoke(PendingEvent);
        }

        AddChronicle(new(
            $"Hari {Kingdom.Day}, Pekan {Kingdom.Week} — Pendapatan: +{daily.Gold} Mas.",
            $"Day {Kingdom.Day}, Week {Kingdom.Week} — Income: +{daily.Gold} Gold."));
        StateChanged?.Invoke();
    }

    private void RunRivalAiTurn()
    {
        var aiHero = Heroes.FirstOrDefault(h => h.OwnerPlayerId == 1);
        var aiTown = Towns.FirstOrDefault(t => t.OwnerPlayerId == 1);
        if (aiHero == null || aiTown == null) return;

        // Patrol around rival citadel organically
        int dx = ((Kingdom.TotalDays % 4) switch { 0 => 1, 1 => 0, 2 => -1, _ => 0 });
        int dy = ((Kingdom.TotalDays % 4) switch { 0 => 0, 1 => 1, 2 => 0, _ => -1 });
        var next = new TileCoord(aiHero.Position.X + dx, aiHero.Position.Y + dy);
        if (Map.InBounds(next) && Map.TileAt(next).IsPassableOnLand &&
            Map.TileAt(next).Object == null &&
            !Heroes.Any(h => h.Position == next))
        {
            aiHero.Position = next;
        }
    }

    private void Notify(LocalizedText text)
    {
        AddChronicle(text);
        NotificationRaised?.Invoke(text);
    }

    private void AddChronicle(LocalizedText text)
    {
        Chronicle.Add(new ChronicleEntry { Day = Kingdom.TotalDays, Message = text });
        if (Chronicle.Count > 40) Chronicle.RemoveAt(0);
    }
}
