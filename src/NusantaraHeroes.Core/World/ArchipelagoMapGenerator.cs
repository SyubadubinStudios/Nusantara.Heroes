using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;

namespace NusantaraHeroes.Core.World;

/// <summary>
/// Generates an authentic multi-island Nusantara archipelago map tailored to each expansion scenario.
/// Features central heartland, volcanic caldera boss island, maritime straits with Phinisi harbors,
/// resource mines, sacred Candis, rival fortress, and guarded Tujuh Pusaka Langit obelisks.
/// </summary>
public static class ArchipelagoMapGenerator
{
    public sealed record GeneratedWorld(
        ArchipelagoMap Map,
        List<Town> Towns,
        List<Hero> Heroes,
        TileCoord BossCoord,
        List<TileCoord> SkyRelicCoords);

    public static GeneratedWorld Generate(
        ExpansionDefinition expansion,
        FactionId playerFaction,
        string playerHeroTemplateId,
        FactionId rivalFaction)
    {
        int w = expansion.MapWidth;
        int h = expansion.MapHeight;
        var map = new ArchipelagoMap(w, h);
        var rng = new Random(expansion.MapSeed);

        // 4 main Nusantara islands:
        // 1. West-South Main Island (Player Heartland - Java/Sumatra)
        // 2. North-Center Jungle Island (Borneo / Pajajaran)
        // 3. East Sacred Island (Rival Kingdom - Bali / Sulawesi)
        // 4. Far North-East Volcanic Caldera (Mount Merapi - Colossal Boss Lair)
        var islands = new (float cx, float cy, float rx, float ry, TerrainType core)[]
        {
            (w * 0.24f, h * 0.68f, w * 0.24f, h * 0.30f, TerrainType.EmeraldGrass),
            (w * 0.45f, h * 0.26f, w * 0.22f, h * 0.22f, TerrainType.JungleForest),
            (w * 0.77f, h * 0.65f, w * 0.21f, h * 0.27f, TerrainType.SacredGround),
            (w * 0.80f, h * 0.22f, w * 0.17f, h * 0.19f, TerrainType.VolcanicAsh)
        };

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float maxVal = 0f;
                TerrainType dominant = TerrainType.EmeraldGrass;
                for (int i = 0; i < islands.Length; i++)
                {
                    float dx = (x - islands[i].cx) / islands[i].rx;
                    float dy = (y - islands[i].cy) / islands[i].ry;
                    float noise = HashNoise(x, y, expansion.MapSeed + i * 97) * 0.28f;
                    float val = 1.0f - MathF.Sqrt(dx * dx + dy * dy) + noise;
                    if (val > maxVal)
                    {
                        maxVal = val;
                        dominant = islands[i].core;
                    }
                }

                // Land bridge stepping stones (shallow coral strait connecting main islands)
                float bridge1 = 1.0f - MathF.Abs((y - h * 0.46f) / 2.2f) - MathF.Abs((x - w * 0.35f) / 4.2f);
                float bridge2 = 1.0f - MathF.Abs((y - h * 0.56f) / 2.2f) - MathF.Abs((x - w * 0.54f) / 4.8f);
                float bridge3 = 1.0f - MathF.Abs((y - h * 0.42f) / 2.3f) - MathF.Abs((x - w * 0.74f) / 3.6f);
                float bridgeVal = MathF.Max(bridge1, MathF.Max(bridge2, bridge3));
                if (bridgeVal > 0.24f) maxVal = MathF.Max(maxVal, 0.38f);

                TerrainType terrain;
                if (maxVal < 0.08f) terrain = TerrainType.DeepOcean;
                else if (maxVal < 0.23f) terrain = TerrainType.ShallowSea;
                else if (maxVal < 0.33f) terrain = TerrainType.CoastalSand;
                else if (dominant == TerrainType.VolcanicAsh)
                    terrain = maxVal > 0.88f ? TerrainType.HighlandRock : TerrainType.VolcanicAsh;
                else if (dominant == TerrainType.JungleForest)
                    terrain = maxVal > 0.78f ? TerrainType.Swamp : (rng.Next(100) < 55 ? TerrainType.JungleForest : TerrainType.EmeraldGrass);
                else if (dominant == TerrainType.SacredGround)
                    terrain = rng.Next(100) < 48 ? TerrainType.SacredGround : TerrainType.RiceTerrace;
                else
                    terrain = rng.Next(100) < 35 ? TerrainType.RiceTerrace : (rng.Next(100) < 25 ? TerrainType.JungleForest : TerrainType.EmeraldGrass);

                ref var tile = ref map.TileAt(x, y);
                tile.Terrain = terrain;
                tile.Elevation = (byte)Math.Clamp((int)(maxVal * 100), 0, 100);
                tile.DecorationSeed = (byte)rng.Next(256);
            }
        }

        // Guarantee key strategic coordinates are clear walkable land
        var playerTownPos = new TileCoord(5, h - 6);
        var playerHeroPos = new TileCoord(6, h - 5);
        var secondHeroPos = new TileCoord(4, h - 5);
        var rivalTownPos = new TileCoord(w - 6, h - 7);
        var rivalHeroPos = new TileCoord(w - 7, h - 6);
        var bossPos = new TileCoord(w - 5, 4);

        FlattenArea(map, playerTownPos, 3, TerrainType.EmeraldGrass);
        FlattenArea(map, rivalTownPos, 3, TerrainType.SacredGround);
        FlattenArea(map, bossPos, 2, TerrainType.VolcanicAsh);

        // Carve clear coastal cobblestone roads between capital, shrines, mines, rival citadel & Mount Merapi!
        CarveRoad(map, playerTownPos, new TileCoord(playerTownPos.X + 3, playerTownPos.Y - 1));
        CarveRoad(map, playerTownPos, new TileCoord(playerTownPos.X + 5, playerTownPos.Y - 1));
        CarveRoad(map, playerTownPos, new TileCoord(10, h - 4));
        CarveRoad(map, playerTownPos, new TileCoord(w / 2 - 2, h / 2));
        CarveRoad(map, new TileCoord(w / 2 - 2, h / 2), new TileCoord(w / 2 + 2, 6));
        CarveRoad(map, new TileCoord(w / 2 - 2, h / 2), rivalTownPos);
        CarveRoad(map, rivalTownPos, bossPos);

        // Carve scenic winding turquoise rivers through the emerald islands (just like HoMM3!)
        CarveRiver(map, new TileCoord(playerTownPos.X + 4, playerTownPos.Y - 5), new TileCoord(playerTownPos.X + 7, playerTownPos.Y + 2));
        CarveRiver(map, new TileCoord(w / 2 - 1, 3), new TileCoord(w / 2 + 3, 10));

        // Add scenic mountain clusters along northern highland edges for dramatic HoMM3 framing
        PlaceScenicMountains(map, playerTownPos, bossPos, rivalTownPos);

        // Towns
        var playerFactionDef = FactionCatalog.GetFaction(playerFaction);
        var rivalFactionDef = FactionCatalog.GetFaction(rivalFaction);

        var playerTown = new Town
        {
            Id = "town_player_capital",
            Name = playerFactionDef.TownName,
            Faction = playerFaction,
            OwnerPlayerId = 0,
            Position = playerTownPos
        };
        playerTown.BuiltBuildings.Add(TownBuildingId.DwellingTier3);
        playerTown.AvailableCreaturesByTier[3] = 5;

        var rivalTown = new Town
        {
            Id = "town_rival_citadel",
            Name = rivalFactionDef.TownName,
            Faction = rivalFaction,
            OwnerPlayerId = 1,
            Position = rivalTownPos
        };
        rivalTown.BuiltBuildings.Add(TownBuildingId.DwellingTier3);
        rivalTown.BuiltBuildings.Add(TownBuildingId.DwellingTier4);
        rivalTown.AvailableCreaturesByTier[3] = 6;
        rivalTown.AvailableCreaturesByTier[4] = 3;

        var towns = new List<Town> { playerTown, rivalTown };

        PlaceObject(map, playerTownPos, new MapObject
        {
            Id = playerTown.Id,
            Kind = MapObjectKind.Town,
            Label = playerTown.Name,
            OwnerPlayerId = 0,
            PayloadId = playerTown.Id
        });

        PlaceObject(map, rivalTownPos, new MapObject
        {
            Id = rivalTown.Id,
            Kind = MapObjectKind.Town,
            Label = rivalTown.Name,
            OwnerPlayerId = 1,
            PayloadId = rivalTown.Id
        });

        // Heroes: 2 player heroes (so Hero Relationship System is immediately active!) + 1 rival hero
        var hero1 = CreateHeroFromTemplate("hero_p1_main", playerHeroTemplateId, playerFaction, 0, playerHeroPos, starterBoost: true);
        string companionTemplateId = playerHeroTemplateId == "mpu_tantular" ? "si_pitung" : "mpu_tantular";
        var hero2 = CreateHeroFromTemplate("hero_p1_companion", companionTemplateId, playerFaction, 0, secondHeroPos, starterBoost: false);
        var rivalHero = CreateHeroFromTemplate("hero_ai_1", "calon_arang", rivalFaction, 1, rivalHeroPos, starterBoost: false);

        var heroes = new List<Hero> { hero1, hero2, rivalHero };

        // Place starter resources & mines near player capital
        PlaceMine(map, new TileCoord(playerTownPos.X + 3, playerTownPos.Y - 1), MapObjectKind.GoldMine, new("Tambang Emas Wilwatikta", "Wilwatikta Gold Mine"), new(Gold: 1000));
        PlaceMine(map, new TileCoord(playerTownPos.X - 2, playerTownPos.Y - 2), MapObjectKind.TimberMill, new("Penggergajian Kayu Jati", "Teak Timber Mill"), new(Wood: 2));
        PlaceMine(map, new TileCoord(playerTownPos.X + 2, playerTownPos.Y + 2), MapObjectKind.StoneQuarry, new("Tambang Batu Candi", "Candi Stone Quarry"), new(Stone: 2));
        PlaceMine(map, new TileCoord(w / 2 - 4, h / 2 + 1), MapObjectKind.SpiceMarket, new("Kebun Rempah Nusantara", "Archipelago Spice Grove"), new(Spice: 2));
        PlaceMine(map, new TileCoord(w / 2 + 1, 7), MapObjectKind.CrystalShrine, new("Gua Kristal Pusaka", "Sacred Crystal Cavern"), new(Crystal: 2));
        PlaceMine(map, new TileCoord(w - 9, 6), MapObjectKind.SulfurPit, new("Kawah Belerang Merapi", "Merapi Sulfur Crater"), new(Sulfur: 2));

        // Resource chests & sacred shrines
        PlaceChest(map, new TileCoord(playerHeroPos.X + 2, playerHeroPos.Y), new(Gold: 1500, Wood: 3, Stone: 2));
        PlaceChest(map, new TileCoord(playerHeroPos.X + 1, playerHeroPos.Y - 3), new(Gold: 1200, Crystal: 2, Spice: 2));
        PlaceChest(map, new TileCoord(w / 2, h / 2 - 2), new(Gold: 2200, Sulfur: 2, Crystal: 2));

        PlaceShrine(map, new TileCoord(playerTownPos.X + 4, playerTownPos.Y - 3), "cahaya_surya", new("Candi Cahaya Surya", "Sunburst Candi Shrine"));
        PlaceShrine(map, new TileCoord(w / 2 - 1, 5), "sumpah_palapa", new("Candi Sumpah Palapa", "Palapa Oath Candi"));
        PlaceShrine(map, new TileCoord(w - 10, h - 5), "bangkitkan_leluhur", new("Pura Kebangkitan Leluhur", "Ancestral Awakening Shrine"));

        // Phinisi Harbors on coastal edges
        PlaceHarbor(map, new TileCoord(10, h - 4), new("Pelabuhan Phinisi Selatan", "Southern Phinisi Harbor"));
        PlaceHarbor(map, new TileCoord(w - 11, h - 8), new("Pelabuhan Timur", "Eastern Strait Harbor"));

        // Banyan Sanctuaries (+Morale & +Movement)
        PlaceObject(map, new TileCoord(playerTownPos.X + 1, playerTownPos.Y + 3), new MapObject
        {
            Id = "banyan_1",
            Kind = MapObjectKind.BanyanSanctuary,
            Label = new("Beringin Keramat (+Gerak & Moral)", "Sacred Banyan Grove (+Move & Morale)")
        });

        // Place 5 guarded Tujuh Pusaka Langit Obelisks across the archipelago (plus 2 more from boss/rival!)
        var relicSpots = new TileCoord[]
        {
            new(playerTownPos.X + 5, playerTownPos.Y - 1), // Reachable early!
            new(w / 2 - 2, 7),
            new(w / 2 + 2, h / 2 + 2),
            new(w - 10, 8),
            new(w - 8, h - 3)
        };
        var skyRelicCoords = new List<TileCoord>();
        for (int i = 0; i < relicSpots.Length && i < GameCatalogs.Artifacts.Count; i++)
        {
            var coord = relicSpots[i];
            FlattenArea(map, coord, 1, TerrainType.SacredGround);
            var artifact = GameCatalogs.Artifacts[i];
            var guardFaction = (FactionId)((i + 1) % 7);
            var guardUnit = FactionCatalog.GetTierCreature(guardFaction, Math.Min(2 + i, 6));
            var guardLow = FactionCatalog.GetTierCreature(guardFaction, Math.Min(1 + i, 4));
            PlaceObject(map, coord, new MapObject
            {
                Id = $"pusaka_{artifact.Id}",
                Kind = MapObjectKind.PusakaObelisk,
                Label = artifact.Name,
                PayloadId = artifact.Id,
                GuardArmy =
                [
                    new CreatureStack { CreatureId = guardLow.Id, Count = 6 + i * 3 },
                    new CreatureStack { CreatureId = guardUnit.Id, Count = 2 + i }
                ]
            });
            skyRelicCoords.Add(coord);
        }

        // Neutral wandering guard stacks (great early tactical battles!)
        PlaceNeutralArmy(map, new TileCoord(playerHeroPos.X + 3, playerHeroPos.Y + 1), FactionId.AlamGaib, tier: 1, count: 9, tier2: 2, count2: 4);
        PlaceNeutralArmy(map, new TileCoord(w / 2 - 3, h / 2 - 1), FactionId.DayakBorneo, tier: 2, count: 8, tier2: 4, count2: 3);
        PlaceNeutralArmy(map, new TileCoord(w / 2 + 3, h / 2), FactionId.BaliRaya, tier: 3, count: 7, tier2: 5, count2: 2);
        PlaceNeutralArmy(map, new TileCoord(w - 8, 5), FactionId.AlamGaib, tier: 4, count: 6, tier2: 5, count2: 3);

        // Colossal Boss Lair at Mount Merapi!
        var bossDef = FactionCatalog.GetCreature(expansion.ColossalBossId);
        PlaceObject(map, bossPos, new MapObject
        {
            Id = $"boss_lair_{bossDef.Id}",
            Kind = MapObjectKind.ColossalBossLair,
            Label = bossDef.Name,
            PayloadId = bossDef.Id,
            GuardArmy =
            [
                new CreatureStack { CreatureId = bossDef.Id, Count = 1 },
                new CreatureStack { CreatureId = "gai_banaspati", Count = 4 },
                new CreatureStack { CreatureId = "gai_kuntilanak", Count = 8 }
            ]
        });

        // Reveal initial Fog of War around player capital & heroes
        map.RevealAround(playerTownPos, 6);
        map.RevealAround(playerHeroPos, 6);
        map.RevealAround(bossPos, 2); // Let player see the glowing Mount Merapi Boss Volcano on the horizon!

        return new GeneratedWorld(map, towns, heroes, bossPos, skyRelicCoords);
    }

    public static Hero CreateHeroFromTemplate(
        string id,
        string templateId,
        FactionId faction,
        int ownerPlayerId,
        TileCoord pos,
        bool starterBoost)
    {
        var tpl = GameCatalogs.GetHero(templateId);
        var hero = new Hero
        {
            Id = id,
            TemplateId = tpl.Id,
            Name = tpl.Name,
            HeroClass = tpl.HeroClass,
            Faction = faction,
            OwnerPlayerId = ownerPlayerId,
            PortraitKey = tpl.PortraitKey,
            Position = pos,
            Attack = tpl.BaseAttack,
            Defense = tpl.BaseDefense,
            SpellPower = tpl.BaseSpellPower,
            Knowledge = tpl.BaseKnowledge,
            MovementPoints = 1700,
            MaxMovementPoints = 1700,
            Mana = Math.Max(20, tpl.BaseKnowledge * 10)
        };

        hero.LearnedSpells.Add(tpl.StartingSpellId);
        if (!hero.LearnedSpells.Contains("halilintar_indra")) hero.LearnedSpells.Add("halilintar_indra");
        if (!hero.LearnedSpells.Contains("embun_penyembuh")) hero.LearnedSpells.Add("embun_penyembuh");
        if (starterBoost)
        {
            if (!hero.LearnedSpells.Contains("sumpah_palapa")) hero.LearnedSpells.Add("sumpah_palapa");
            if (!hero.LearnedSpells.Contains("perisai_dewata")) hero.LearnedSpells.Add("perisai_dewata");
        }

        // Balanced starting Nusantara army showcasing pose-to-pose animated units right away!
        var roster = FactionCatalog.GetFactionRoster(faction);
        if (starterBoost)
        {
            hero.Army.Add(new CreatureStack { CreatureId = roster[0].Id, Count = 16 });
            hero.Army.Add(new CreatureStack { CreatureId = roster[1].Id, Count = 10 });
            hero.Army.Add(new CreatureStack { CreatureId = roster[3].Id, Count = 6 });
            hero.Army.Add(new CreatureStack { CreatureId = roster[5].Id, Count = 2 });
            hero.Army.Add(new CreatureStack { CreatureId = roster[6].Id, Count = 1 });
        }
        else
        {
            hero.Army.Add(new CreatureStack { CreatureId = roster[0].Id, Count = 12 });
            hero.Army.Add(new CreatureStack { CreatureId = roster[1].Id, Count = 7 });
            hero.Army.Add(new CreatureStack { CreatureId = roster[2].Id, Count = 5 });
        }

        return hero;
    }

    private static void FlattenArea(ArchipelagoMap map, TileCoord center, int radius, TerrainType terrain)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int x = center.X + dx;
                int y = center.Y + dy;
                if (!map.InBounds(x, y)) continue;
                ref var tile = ref map.TileAt(x, y);
                tile.Terrain = terrain;
            }
        }
    }

    private static void CarveRoad(ArchipelagoMap map, TileCoord a, TileCoord b)
    {
        int x = a.X;
        int y = a.Y;
        while (true)
        {
            if (map.InBounds(x, y))
            {
                ref var tile = ref map.TileAt(x, y);
                if (!tile.IsPassableOnLand) tile.Terrain = TerrainType.EmeraldGrass;
                tile.HasRoad = true;
            }
            if (x == b.X && y == b.Y) break;
            if (x < b.X) x++;
            else if (x > b.X) x--;
            else if (y < b.Y) y++;
            else if (y > b.Y) y--;
        }
    }

    private static void CarveRiver(ArchipelagoMap map, TileCoord a, TileCoord b)
    {
        int x = a.X;
        int y = a.Y;
        int guard = 0;
        while (guard++ < 64)
        {
            if (map.InBounds(x, y))
            {
                ref var tile = ref map.TileAt(x, y);
                if (tile.IsPassableOnLand && tile.Object == null)
                    tile.HasRiver = true;
            }
            if (x == b.X && y == b.Y) break;
            if ((guard & 1) == 0 && x != b.X) x += Math.Sign(b.X - x);
            else if (y != b.Y) y += Math.Sign(b.Y - y);
            else x += Math.Sign(b.X - x);
        }
    }

    private static void PlaceScenicMountains(ArchipelagoMap map, TileCoord pTown, TileCoord boss, TileCoord rTown)
    {
        TileCoord[] peaks =
        [
            new(pTown.X - 3, pTown.Y - 4), new(pTown.X - 2, pTown.Y - 4),
            new(pTown.X + 1, pTown.Y - 5), new(pTown.X + 2, pTown.Y - 5),
            new(pTown.X - 3, pTown.Y + 2),
            new(boss.X - 2, boss.Y - 1), new(boss.X - 1, boss.Y - 2), new(boss.X + 1, boss.Y - 1),
            new(rTown.X + 2, rTown.Y - 3), new(rTown.X + 3, rTown.Y - 2)
        ];
        foreach (var p in peaks)
        {
            if (!map.InBounds(p)) continue;
            ref var tile = ref map.TileAt(p);
            if (!tile.HasRoad && tile.Object == null && tile.IsPassableOnLand)
                tile.Terrain = TerrainType.HighlandRock;
        }
    }

    private static void PlaceObject(ArchipelagoMap map, TileCoord coord, MapObject obj)
    {
        if (!map.InBounds(coord)) return;
        ref var tile = ref map.TileAt(coord);
        if (!tile.IsPassableOnLand && obj.Kind != MapObjectKind.Harbor)
            tile.Terrain = TerrainType.EmeraldGrass;
        tile.Object = obj;
    }

    private static void PlaceMine(ArchipelagoMap map, TileCoord coord, MapObjectKind kind, LocalizedText label, ResourceBundle daily)
    {
        PlaceObject(map, coord, new MapObject
        {
            Id = $"mine_{coord.X}_{coord.Y}",
            Kind = kind,
            Label = label,
            RewardResources = daily
        });
    }

    private static void PlaceChest(ArchipelagoMap map, TileCoord coord, ResourceBundle reward)
    {
        PlaceObject(map, coord, new MapObject
        {
            Id = $"chest_{coord.X}_{coord.Y}",
            Kind = MapObjectKind.ResourceChest,
            Label = new("Peti Harta Nusantara", "Nusantara Treasure Chest"),
            RewardResources = reward
        });
    }

    private static void PlaceShrine(ArchipelagoMap map, TileCoord coord, string spellId, LocalizedText label)
    {
        PlaceObject(map, coord, new MapObject
        {
            Id = $"shrine_{spellId}",
            Kind = MapObjectKind.CandiShrine,
            Label = label,
            PayloadId = spellId
        });
    }

    private static void PlaceHarbor(ArchipelagoMap map, TileCoord coord, LocalizedText label)
    {
        if (!map.InBounds(coord)) return;
        map.TileAt(coord).Terrain = TerrainType.CoastalSand;
        map.TileAt(coord).Object = new MapObject
        {
            Id = $"harbor_{coord.X}_{coord.Y}",
            Kind = MapObjectKind.Harbor,
            Label = label
        };
    }

    private static void PlaceNeutralArmy(ArchipelagoMap map, TileCoord coord, FactionId faction, int tier, int count, int tier2, int count2)
    {
        var c1 = FactionCatalog.GetTierCreature(faction, tier);
        var c2 = FactionCatalog.GetTierCreature(faction, tier2);
        PlaceObject(map, coord, new MapObject
        {
            Id = $"neutral_{coord.X}_{coord.Y}",
            Kind = MapObjectKind.NeutralArmy,
            Label = c1.Name,
            PayloadId = c1.Id,
            GuardArmy =
            [
                new CreatureStack { CreatureId = c1.Id, Count = count },
                new CreatureStack { CreatureId = c2.Id, Count = count2 }
            ]
        });
    }

    private static float HashNoise(int x, int y, int seed)
    {
        int n = x * 374761393 + y * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
    }
}
