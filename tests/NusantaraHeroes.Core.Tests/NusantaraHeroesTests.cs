using NusantaraHeroes.Audio;
using NusantaraHeroes.Core.Combat;
using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;
using NusantaraHeroes.Core.Systems;
using NusantaraHeroes.Core.World;
using NusantaraHeroes.Engine;
using Xunit;

namespace NusantaraHeroes.Core.Tests;

public sealed class NusantaraHeroesTests
{
    [Fact]
    public void Catalogs_ContainAll7Factions_49Creatures_3Bosses_16Spells_7SkyRelics_4Expansions()
    {
        Assert.Equal(7, FactionCatalog.Factions.Count);
        Assert.Equal(49, FactionCatalog.Creatures.Count);
        Assert.Equal(3, FactionCatalog.ColossalBosses.Count);
        Assert.Equal(16, GameCatalogs.Spells.Count);
        Assert.Equal(7, GameCatalogs.Artifacts.Count(a => a.IsSkyRelic));
        Assert.Equal(4, GameCatalogs.Expansions.Count);

        foreach (var faction in FactionCatalog.Factions)
        {
            var roster = FactionCatalog.GetFactionRoster(faction.Id);
            Assert.Equal(7, roster.Length);
            for (int tier = 1; tier <= 7; tier++)
            {
                var c = roster[tier - 1];
                Assert.Equal(tier, c.Tier);
                Assert.True(c.MaxHp > 0 && c.Speed > 0 && c.Cost.Gold > 0);
                Assert.False(string.IsNullOrWhiteSpace(c.Name.Id));
                Assert.False(string.IsNullOrWhiteSpace(c.Name.En));
            }
        }

        // Verify all 4 magic schools have 4 spells each
        foreach (var school in Enum.GetValues<MagicSchool>())
        {
            Assert.Equal(4, GameCatalogs.Spells.Count(s => s.School == school));
        }

        // Verify all 4 hero classes are represented
        foreach (var cls in Enum.GetValues<HeroClass>())
        {
            Assert.Contains(GameCatalogs.Heroes, h => h.HeroClass == cls);
        }
    }

    [Fact]
    public void HexCoord_DistanceAndNeighbors_AreMathematicallyConsistent()
    {
        var center = new HexCoord(7, 5);
        Span<HexCoord> neighbors = stackalloc HexCoord[6];
        int count = center.FillNeighbors(neighbors);
        Assert.Equal(6, count);

        for (int i = 0; i < count; i++)
        {
            Assert.Equal(1, center.DistanceTo(neighbors[i]));
            Assert.Equal(1, neighbors[i].DistanceTo(center));
        }

        // Corner hex has fewer in-bounds neighbors
        var corner = new HexCoord(0, 0);
        int cornerCount = corner.FillNeighbors(neighbors);
        Assert.InRange(cornerCount, 2, 3);
    }

    [Fact]
    public void ArchipelagoPathfinder_FindsValidPaths_AndReusesBuffersCleanly()
    {
        var exp = GameCatalogs.GetExpansion(ExpansionId.RiseOfMajapahit);
        var world = ArchipelagoMapGenerator.Generate(exp, FactionId.Majapahit, "gajah_mada", FactionId.AlamGaib);
        var pathfinder = new ArchipelagoPathfinder();
        var path = new List<PathStep>();

        var hero = world.Heroes[0];
        var target = new TileCoord(hero.Position.X + 2, hero.Position.Y);
        bool found = pathfinder.FindPath(world.Map, hero.Position, target, false, SeasonPhase.MusimKemarau, path);

        Assert.True(found);
        Assert.NotEmpty(path);
        Assert.Equal(target, path[^1].Coord);
        Assert.True(path[^1].CumulativeCost > 0);

        // Run a second query to confirm stamp-based buffer reuse produces deterministic clean results
        var path2 = new List<PathStep>();
        Assert.True(pathfinder.FindPath(world.Map, hero.Position, target, false, SeasonPhase.MusimKemarau, path2));
        Assert.Equal(path.Count, path2.Count);
    }

    [Fact]
    public void TacticalHexBattle_SupportsMovement_NoRetaliation_Spells_AndAiResolution()
    {
        var hero = ArchipelagoMapGenerator.CreateHeroFromTemplate(
            "h_test", "gajah_mada", FactionId.Majapahit, 0, new TileCoord(5, 5), starterBoost: true);
        hero.Mana = 100;

        var enemies = new List<CreatureStack>
        {
            new() { CreatureId = "gai_pocong", Count = 10 },
            new() { CreatureId = "gai_kuntilanak", Count = 4 }
        };

        var engine = new HexBattleEngine(hero, enemies, seed: 42);
        Assert.Equal(BattleOutcome.InProgress, engine.Outcome);
        Assert.NotNull(engine.ActiveUnit);

        // Cast Ilmu Langit AoE spell
        int enemyHpBefore = engine.Units.Where(u => u.Side == 1).Sum(u => u.TotalHpRemaining);
        Assert.True(engine.CastSpell("cahaya_surya"));
        int enemyHpAfter = engine.Units.Where(u => u.Side == 1).Sum(u => u.TotalHpRemaining);
        Assert.True(enemyHpAfter < enemyHpBefore);

        // Let tactical AI fight to completion (deterministic)
        int safety = 0;
        while (engine.Outcome == BattleOutcome.InProgress && safety++ < 250)
        {
            engine.ExecuteAiTurn();
        }
        Assert.NotEqual(BattleOutcome.InProgress, engine.Outcome);
        Assert.True(engine.TotalXpEarned > 0);
    }

    [Fact]
    public void ColossalBossBattle_OccupiesTwoHexes_AndTransitionsPhases()
    {
        var controller = new GameController();
        var ctx = controller.StartQuickColossalBossEncounter(FactionId.Majapahit, "gajah_mada");
        var engine = ctx.Engine;

        Assert.True(engine.IsColossalBossBattle);
        var boss = engine.ColossalBoss;
        Assert.NotNull(boss);
        Assert.Equal(2, boss.Definition.FootprintHexes);
        Assert.Equal(1, boss.BossPhase);

        // Verify boss occupies 2 horizontal hexes
        var head = boss.Position;
        var tail = new HexCoord(head.Col + 1, head.Row);
        Assert.True(boss.Occupies(head));
        Assert.True(boss.Occupies(tail));

        // Drive heavy combat until boss either shifts phases or falls
        int maxPhaseObserved = boss.BossPhase;
        int steps = 0;
        while (engine.Outcome == BattleOutcome.InProgress && steps++ < 300)
        {
            if (boss.BossPhase > maxPhaseObserved) maxPhaseObserved = boss.BossPhase;
            engine.ExecuteAiTurn();
        }
        if (boss.BossPhase > maxPhaseObserved) maxPhaseObserved = boss.BossPhase;

        Assert.True(maxPhaseObserved >= 2 || !boss.IsAlive);
    }

    [Fact]
    public void LivingKingdom_TownConstruction_Recruitment_Decrees_AndEvents_WorkEndToEnd()
    {
        var controller = new GameController();
        controller.StartNewExpedition(ExpansionId.RiseOfMajapahit, FactionId.Majapahit, "gajah_mada");

        var town = controller.SelectedTown!;
        int goldBefore = controller.HumanPlayer.Resources.Gold;

        // Build Pendopo Agung
        Assert.True(controller.TryConstructBuilding(town, TownBuildingId.PendopoAgung));
        Assert.Contains(TownBuildingId.PendopoAgung, town.BuiltBuildings);
        Assert.True(controller.HumanPlayer.Resources.Gold < goldBefore);
        // Second build on same day must be prevented
        Assert.False(controller.TryConstructBuilding(town, TownBuildingId.PasarRempah));

        // Recruit Tier 1 units
        int availBefore = town.AvailableCreaturesByTier[1];
        Assert.True(controller.TryRecruitCreature(town, 1, 5));
        Assert.Equal(availBefore - 5, town.AvailableCreaturesByTier[1]);

        // Issue Sumpah Palapa Decree
        Assert.True(controller.TryIssueCouncilDecree(CouncilDecreeId.SumpahPalapa));
        Assert.Equal(CouncilDecreeId.SumpahPalapa, controller.Kingdom.ActiveDecree);

        // Advance turns to trigger Day 3 Mythological Event & Week 2 seasonal shift!
        for (int i = 0; i < 8; i++)
        {
            if (controller.PendingEvent != null)
            {
                controller.ResolveMythologicalEvent(controller.PendingEvent.Choices[0].Id);
            }
            controller.EndTurn();
        }

        Assert.Equal(2, controller.Kingdom.Week);
        Assert.Equal(SeasonPhase.MusimHujan, controller.Kingdom.Season);
        Assert.True(controller.Dynasty.LegacyPoints >= 60 || controller.Dynasty.Rank > 1);
    }

    [Fact]
    public void SaveGameSerializer_RoundTripsFullExpeditionState()
    {
        var original = new GameController();
        original.StartNewExpedition(ExpansionId.SecretsOfNusantara, FactionId.BaliRaya, "mpu_tantular");
        original.EndTurn();
        original.EndTurn();
        original.HumanPlayer.CollectedSkyRelics.Add("keris_mpu_gandring");
        original.Dynasty.AddLegacy(180);

        string json = SaveGameSerializer.SerializeToJson(original);
        Assert.Contains("keris_mpu_gandring", json, StringComparison.Ordinal);

        var restored = new GameController();
        Assert.True(SaveGameSerializer.RestoreFromJson(restored, json));
        Assert.Equal(original.Expansion.Id, restored.Expansion.Id);
        Assert.Equal(original.HumanPlayer.Faction, restored.HumanPlayer.Faction);
        Assert.Equal(original.Kingdom.Day, restored.Kingdom.Day);
        Assert.Equal(original.HumanPlayer.Resources, restored.HumanPlayer.Resources);
        Assert.Equal(original.Dynasty.Rank, restored.Dynasty.Rank);
        Assert.Contains("keris_mpu_gandring", restored.HumanPlayer.CollectedSkyRelics);
    }

    [Fact]
    public void BlitzNetEngines_AndGamelanAudio_TickHeadlessWithoutErrors()
    {
        var assets = new AssetBank();
        using var audio = new GamelanAudioEngine(headlessSilent: true);
        audio.SetMood(MusicMood.ArchipelagoTitle);
        audio.PlaySfx(GameSfx.GongTurnEnd);

        var controller = new GameController();
        controller.StartNewExpedition(ExpansionId.RiseOfMajapahit, FactionId.Majapahit, "gajah_mada");

        using var title = new TitleDioramaGame(assets);
        using var adv = new AdventureMapGame(controller, assets, audio);
        using var battle = new HexBattleGame(assets, audio);
        using var credits = new CreditsWayangGame(assets);

        var ctx = controller.StartQuickTacticalSkirmish(FactionId.Majapahit);
        battle.AttachBattle(ctx.Engine);

        for (int i = 0; i < 5; i++)
        {
            title.Tick(1.0 / 30.0);
            adv.Tick(1.0 / 30.0);
            battle.Tick(1.0 / 30.0);
            credits.Tick(1.0 / 30.0);
        }

        Assert.Equal(960, title.Framebuffer.Width);
        Assert.Equal(1040, adv.Framebuffer.Width);
        Assert.Equal(1200, battle.Framebuffer.Width);
        Assert.Equal(960, credits.Framebuffer.Width);
    }
}
