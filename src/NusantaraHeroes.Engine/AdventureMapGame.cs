using System.Numerics;
using System.Runtime.CompilerServices;
using Blitz.Net;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Input;
using Blitz.Net.Mathematics;
using Blitz.Net.Particles;
using NusantaraHeroes.Audio;
using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;
using NusantaraHeroes.Core.Systems;
using NusantaraHeroes.Core.World;

namespace NusantaraHeroes.Engine;

/// <summary>
/// HoMM3-HD-inspired painterly, richly animated Adventure Map renderer for Nusantara Heroes.
/// Pre-bakes seamless biome-blended terrain, coastal beaches, cobblestone roads, and winding rivers
/// into a single high-detail world canvas, then layers Y-sorted isometric nature props, fluttering flags,
/// flickering obor braziers, twinkling sparkles, drifting clouds, dynamic 2D lights, and smooth hero gliding.
/// </summary>
public sealed class AdventureMapGame : Game
{
    public const int TileSize = 56;

    private readonly GameController _controller;
    private readonly AssetBank _assets;
    private readonly GamelanAudioEngine _audio;
    private readonly LightingSystem _lighting = new();
    private readonly ParticleSystem2D _ambientParticles;
    private readonly Dictionary<string, Vector2> _heroVisualPos = new(StringComparer.Ordinal);

    private ArchipelagoMap? _bakedSourceMap;
    private Texture2D? _bakedTerrain;
    private float _elapsed;
    private bool _isDragging;
    private Vector2 _lastMouse;
    private TileCoord _hoveredTile = new(-1, -1);

    public GameLanguage Language { get; set; } = GameLanguage.Indonesian;
    public event Action<TileCoord, string>? TileHovered;
    public event Action<Town>? TownDoubleClicked;

    public AdventureMapGame(GameController controller, AssetBank assets, GamelanAudioEngine audio)
        : base(new GameSettings
        {
            Title = "Nusantara Archipelago Map",
            Width = 1040,
            Height = 640,
            ClearColor = new Color(10, 30, 44)
        })
    {
        _controller = controller;
        _assets = assets;
        _audio = audio;

        _lighting.Ambient = new Color(224, 216, 204);
        _lighting.Downscale = 2;

        var pSettings = new ParticleEmitterSettings
        {
            Rate = 24f,
            Shape = EmitterShape.Rectangle,
            ShapeSize = new Vector2(1040, 640),
            Direction = -MathF.PI / 2f,
            Spread = MathF.PI,
            Speed = new Vector2(8, 22),
            Lifetime = new Vector2(2.0f, 4.2f),
            StartSize = new Vector2(2.0f, 3.8f),
            EndSize = new Vector2(0.5f, 1.0f),
            StartColor = new Color(255, 228, 134, 185),
            StartColorAlt = new Color(130, 244, 216, 165),
            EndColor = new Color(255, 200, 100, 0),
            Blend = BlendMode.Additive,
            WorldSpace = false
        };
        _ambientParticles = new ParticleSystem2D(pSettings, capacity: 420, seed: 901)
        {
            Position = new Vector2(520, 320)
        };
    }

    public void FocusOnHero(Hero? hero = null)
    {
        hero ??= _controller.SelectedHero;
        if (hero == null) return;
        EnsureTerrainBaked();
        var center = TileCenter(hero.Position);
        _heroVisualPos[hero.Id] = center;
        Camera.Position = center;
        ClampCamera();
    }

    public void FocusOnTile(TileCoord coord)
    {
        EnsureTerrainBaked();
        Camera.Position = TileCenter(coord);
        ClampCamera();
    }

    protected override void Initialize()
    {
        Camera.Zoom = 1.05f;
        EnsureTerrainBaked();
        FocusOnHero();
        for (int i = 0; i < 36; i++) _ambientParticles.Simulate(0.05f);
    }

    protected override void Update(in GameTime time)
    {
        float dt = time.Delta;
        _elapsed += dt;
        EnsureTerrainBaked();

        // Smooth hero gliding toward logical tile coordinates
        for (int i = 0; i < _controller.Heroes.Count; i++)
        {
            var h = _controller.Heroes[i];
            var target = TileCenter(h.Position);
            if (!_heroVisualPos.TryGetValue(h.Id, out var cur) || Vector2.DistanceSquared(cur, target) > TileSize * TileSize * 25)
                _heroVisualPos[h.Id] = target;
            else
                _heroVisualPos[h.Id] = Vector2.Lerp(cur, target, MathF.Min(1f, dt * 11f));
        }

        // Keyboard WASD / Arrow camera pan
        float panSpeed = 440f / Math.Max(0.45f, Camera.Zoom);
        Vector2 pan = Vector2.Zero;
        if (Input.IsDown(Keys.W) || Input.IsDown(Keys.Up)) pan.Y -= 1f;
        if (Input.IsDown(Keys.S) || Input.IsDown(Keys.Down)) pan.Y += 1f;
        if (Input.IsDown(Keys.A) || Input.IsDown(Keys.Left)) pan.X -= 1f;
        if (Input.IsDown(Keys.D) || Input.IsDown(Keys.Right)) pan.X += 1f;
        if (pan != Vector2.Zero)
        {
            Camera.Position += Vector2.Normalize(pan) * panSpeed * dt;
            ClampCamera();
        }

        // Mouse wheel zoom
        if (MathF.Abs(Input.WheelDelta) > 0.01f)
        {
            Camera.Zoom = Math.Clamp(Camera.Zoom + Input.WheelDelta * 0.12f, 0.62f, 1.55f);
            ClampCamera();
        }

        // Right-mouse drag pan
        if (Input.IsDown(MouseButton.Right))
        {
            if (!_isDragging)
            {
                _isDragging = true;
                _lastMouse = Input.MousePosition;
            }
            else
            {
                var delta = Input.MousePosition - _lastMouse;
                _lastMouse = Input.MousePosition;
                Camera.Position -= delta / Camera.Zoom;
                ClampCamera();
            }
        }
        else
        {
            _isDragging = false;
        }

        // Track hovered tile
        var worldMouse = Camera.ScreenToWorld(Input.MousePosition);
        var hover = new TileCoord((int)MathF.Floor(worldMouse.X / TileSize), (int)MathF.Floor(worldMouse.Y / TileSize));
        if (_controller.Map.InBounds(hover) && hover != _hoveredTile)
        {
            _hoveredTile = hover;
            TileHovered?.Invoke(hover, DescribeTile(hover));
        }

        // Left-click interaction
        if (Input.IsPressed(MouseButton.Left) && _controller.Map.InBounds(hover))
        {
            HandleLeftClick(hover);
        }

        // Seasonal living-kingdom ambient tint
        _lighting.Ambient = _controller.Kingdom.Season switch
        {
            SeasonPhase.MusimKemarau => new Color(230, 220, 202),
            SeasonPhase.MusimHujan => new Color(184, 202, 214),
            SeasonPhase.PurnamaSuci => new Color(212, 212, 236),
            SeasonPhase.GerhanaKala => new Color(196, 146, 142),
            _ => new Color(224, 216, 204)
        };

        Camera.Update(dt);
        _ambientParticles.Simulate(dt);
    }

    private void HandleLeftClick(TileCoord tile)
    {
        var ownHero = _controller.Heroes.FirstOrDefault(h => h.OwnerPlayerId == 0 && h.Position == tile);
        if (ownHero != null && _controller.SelectedHeroId != ownHero.Id)
        {
            _controller.SelectedHeroId = ownHero.Id;
            _controller.ClearPlannedPath();
            _audio.PlaySfx(GameSfx.UiClick, 0.7f);
            return;
        }

        var obj = _controller.Map.TileAt(tile).Object;
        if (obj?.Kind == MapObjectKind.Town && obj.OwnerPlayerId == 0)
        {
            var town = _controller.Towns.FirstOrDefault(t => t.Id == obj.PayloadId);
            if (town != null)
            {
                _controller.SelectedTownId = town.Id;
                _audio.PlaySfx(GameSfx.UiClick);
                TownDoubleClicked?.Invoke(town);
                return;
            }
        }

        bool hadGoal = _controller.PlannedPath.Count > 0 && _controller.PlannedPath[^1].Coord == tile;
        if (_controller.TryInteractOrMoveTo(tile))
        {
            _audio.PlaySfx(GameSfx.UiClick, 0.65f, hadGoal ? 1.15f : 0.9f);
            if (hadGoal && _controller.SelectedHero != null)
                Camera.Follow(TileCenter(_controller.SelectedHero.Position), 0.25f, 8f);
        }
    }

    protected override void Draw(in GameTime time)
    {
        Framebuffer.Clear(Settings.ClearColor);
        EnsureTerrainBaked();

        var map = _controller.Map;
        var vis = Camera.VisibleBounds;
        int minX = Math.Max(0, (int)MathF.Floor(vis.X / TileSize) - 2);
        int maxX = Math.Min(map.Width - 1, (int)MathF.Ceiling((vis.X + vis.Width) / TileSize) + 2);
        int minY = Math.Max(0, (int)MathF.Floor(vis.Y / TileSize) - 2);
        int maxY = Math.Min(map.Height - 1, (int)MathF.Ceiling((vis.Y + vis.Height) / TileSize) + 2);

        _lighting.Lights.Clear();

        Batch.Begin(Framebuffer, Camera.GetViewMatrix());

        // 1. Single-blit seamless HoMM3-grade painted world terrain surface (ZERO grid seams!)
        if (_bakedTerrain != null)
        {
            int sx = Math.Clamp((int)MathF.Floor(vis.X) - 4, 0, _bakedTerrain.Width - 1);
            int sy = Math.Clamp((int)MathF.Floor(vis.Y) - 4, 0, _bakedTerrain.Height - 1);
            int sw = Math.Clamp((int)MathF.Ceiling(vis.Width) + 8, 1, _bakedTerrain.Width - sx);
            int sh = Math.Clamp((int)MathF.Ceiling(vis.Height) + 8, 1, _bakedTerrain.Height - sy);
            var region = new TextureRegion(_bakedTerrain, new RectI(sx, sy, sw, sh));
            Batch.Draw(region, new Vector2(sx, sy), Color.White);
        }

        // 2. Animated water waves, coastal surf foam, river sparkles & Sacred Ground fairy glints
        DrawAnimatedTerrainDetails(map, minX, maxX, minY, maxY);

        // 3. Subtle hover reticle (organic corner brackets instead of harsh square box)
        if (map.InBounds(_hoveredTile) && map.GetFog(_hoveredTile.X, _hoveredTile.Y) > 0)
        {
            var hc = TileCenter(_hoveredTile);
            Batch.DrawCircle(hc, 22f + MathF.Sin(_elapsed * 5f) * 1.5f, new Color(248, 214, 126, 175), 1.8f);
        }

        // 4. Planned A* movement path (golden horseman footprints / carved stepping gems)
        DrawPlannedPath();

        // 5. Y-Sorted Isometric World Layer: Mountains, Tropical Jungle Clusters, Props, Objects & Heroes!
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                byte fog = map.GetFog(x, y);
                if (fog == 0) continue;
                bool dimmed = fog == 1;
                ref readonly var tile = ref map.TileAt(x, y);

                // Layered nature foliage & mountains when tile has no interactive object
                if (tile.Object == null)
                {
                    DrawNatureProp(x, y, tile, dimmed);
                }
                else
                {
                    DrawMapObject(x, y, tile.Object, dimmed);
                }
            }

            // Draw heroes on this scanline row for accurate depth overlap behind castles/trees!
            for (int hIdx = 0; hIdx < _controller.Heroes.Count; hIdx++)
            {
                var hero = _controller.Heroes[hIdx];
                if (hero.Position.Y != y) continue;
                if (map.GetFog(hero.Position.X, hero.Position.Y) == 0 && hero.OwnerPlayerId != 0)
                    continue;
                DrawHero(hero, hero.Id == _controller.SelectedHeroId);
            }
        }

        // 6. Soft drifting archipelago cloud shadows (gives unmistakable living world depth!)
        DrawDriftingClouds(vis);

        // 7. Soft organic feathered Fog of War clouds over unexplored territory
        DrawOrganicFogOfWar(map, minX, maxX, minY, maxY);

        Batch.End();

        // 8. Dynamic 2D Lighting pass (citadel torches, obor braziers, glowing obelisks, Merapi magma)
        _lighting.Apply(Framebuffer, Camera);

        // 9. Screen-space golden fireflies / monsoon mist + warm gilded map frame inset
        Batch.Begin(Framebuffer);
        _ambientParticles.Draw(Batch);
        Batch.DrawRect(new Rect(1, 1, Width - 2, Height - 2), new Color(217, 164, 65, 190), 2f);
        Batch.DrawRect(new Rect(4, 4, Width - 8, Height - 8), new Color(94, 72, 49, 130), 1f);
        Batch.End();
    }

    // ==================== SEAMLESS WORLD TERRAIN COMPOSITOR ====================

    private void EnsureTerrainBaked()
    {
        if (ReferenceEquals(_bakedSourceMap, _controller.Map) && _bakedTerrain != null) return;
        _bakedSourceMap = _controller.Map;
        _bakedTerrain = BakeSeamlessWorldTerrain(_controller.Map);
    }

    private Texture2D BakeSeamlessWorldTerrain(ArchipelagoMap map)
    {
        int mapW = map.Width;
        int mapH = map.Height;
        int texW = mapW * TileSize;
        int texH = mapH * TileSize;
        var dst = new Texture2D(texW, texH) { Name = "BakedArchipelagoTerrain" };

        var tGrass = _assets.GetTerrainTexture("grass");
        var tRice = _assets.GetTerrainTexture("rice");
        var tOcean = _assets.GetTerrainTexture("ocean");
        var tShallow = _assets.GetTerrainTexture("shallow");
        var tSand = _assets.GetTerrainTexture("sand");
        var tVolcanic = _assets.GetTerrainTexture("volcanic");
        var tSacred = _assets.GetTerrainTexture("sacred");
        var tSwamp = _assets.GetTerrainTexture("swamp");

        Texture2D?[] terrainTex = new Texture2D?[10];
        terrainTex[(int)TerrainType.DeepOcean] = tOcean;
        terrainTex[(int)TerrainType.ShallowSea] = tShallow ?? tOcean;
        terrainTex[(int)TerrainType.CoastalSand] = tSand ?? tGrass;
        terrainTex[(int)TerrainType.EmeraldGrass] = tGrass;
        terrainTex[(int)TerrainType.RiceTerrace] = tRice ?? tGrass;
        terrainTex[(int)TerrainType.JungleForest] = tGrass;
        terrainTex[(int)TerrainType.HighlandRock] = tVolcanic ?? tGrass;
        terrainTex[(int)TerrainType.VolcanicAsh] = tVolcanic ?? tGrass;
        terrainTex[(int)TerrainType.SacredGround] = tSacred ?? tGrass;
        terrainTex[(int)TerrainType.Swamp] = tSwamp ?? tGrass;

        uint[] dstPx = dst.Pixels;
        const float invTile = 1f / TileSize;

        // Multithreaded scanline baking for instant (<40ms) smooth painterly world generation!
        Parallel.For(0, texH, py =>
        {
            int rowOff = py * texW;
            for (int px = 0; px < texW; px++)
            {
                // Organic smooth value-noise domain warping so coastlines & biomes curve organically!
                float n1 = SmoothNoise(px * 0.032f, py * 0.032f, 17);
                float n2 = SmoothNoise(px * 0.075f, py * 0.075f, 53);
                float warpX = (n1 - 0.5f) * 18f + (n2 - 0.5f) * 6f;
                float warpY = (SmoothNoise(px * 0.032f + 13.7f, py * 0.032f + 9.2f, 31) - 0.5f) * 18f + (n2 - 0.5f) * 6f;

                float fx = (px + warpX) * invTile - 0.5f;
                float fy = (py + warpY) * invTile - 0.5f;

                int x0 = Math.Clamp((int)MathF.Floor(fx), 0, mapW - 1);
                int y0 = Math.Clamp((int)MathF.Floor(fy), 0, mapH - 1);
                int x1 = Math.Min(mapW - 1, x0 + 1);
                int y1 = Math.Min(mapH - 1, y0 + 1);

                float tx = SmoothStep(Math.Clamp(fx - x0, 0f, 1f));
                float ty = SmoothStep(Math.Clamp(fy - y0, 0f, 1f));

                float w00 = (1f - tx) * (1f - ty);
                float w10 = tx * (1f - ty);
                float w01 = (1f - tx) * ty;
                float w11 = tx * ty;

                TerrainType tt00 = map.TileAt(x0, y0).Terrain;
                TerrainType tt10 = map.TileAt(x1, y0).Terrain;
                TerrainType tt01 = map.TileAt(x0, y1).Terrain;
                TerrainType tt11 = map.TileAt(x1, y1).Terrain;

                // Blend sampled pixels across the 4 nearest biomes seamlessly
                SampleTerrain(terrainTex[(int)tt00], tt00, px, py, out float r0, out float g0, out float b0);
                SampleTerrain(terrainTex[(int)tt10], tt10, px, py, out float r1, out float g1, out float b1);
                SampleTerrain(terrainTex[(int)tt01], tt01, px, py, out float r2, out float g2, out float b2);
                SampleTerrain(terrainTex[(int)tt11], tt11, px, py, out float r3, out float g3, out float b3);

                float r = r0 * w00 + r1 * w10 + r2 * w01 + r3 * w11;
                float g = g0 * w00 + g1 * w10 + g2 * w01 + g3 * w11;
                float b = b0 * w00 + b1 * w10 + b2 * w01 + b3 * w11;

                // Automatic HoMM3 golden-sand shoreline & foamy reef contour where land meets sea!
                float waterWeight =
                    (IsWaterTerrain(tt00) ? w00 : 0f) +
                    (IsWaterTerrain(tt10) ? w10 : 0f) +
                    (IsWaterTerrain(tt01) ? w01 : 0f) +
                    (IsWaterTerrain(tt11) ? w11 : 0f);

                if (waterWeight > 0.14f && waterWeight < 0.56f)
                {
                    // Warm coastal sand transition skirt
                    float sandMix = 1f - MathF.Abs(waterWeight - 0.34f) / 0.22f;
                    sandMix = Math.Clamp(sandMix * 0.72f, 0f, 0.72f);
                    SampleTerrain(tSand, TerrainType.CoastalSand, px, py, out float sr, out float sg, out float sb);
                    r = r * (1f - sandMix) + sr * sandMix;
                    g = g * (1f - sandMix) + sg * sandMix;
                    b = b * (1f - sandMix) + sb * sandMix;
                }
                if (waterWeight > 0.46f && waterWeight < 0.62f)
                {
                    // Delicate white-turquoise coastal surf line
                    float foam = 1f - MathF.Abs(waterWeight - 0.54f) / 0.08f;
                    foam = Math.Clamp(foam * 0.55f, 0f, 0.55f);
                    r = r * (1f - foam) + 215f * foam;
                    g = g * (1f - foam) + 242f * foam;
                    b = b * (1f - foam) + 236f * foam;
                }

                // Subtle darker shade beneath JungleForest canopy for lush depth
                float jungleWeight =
                    (tt00 == TerrainType.JungleForest ? w00 : 0f) +
                    (tt10 == TerrainType.JungleForest ? w10 : 0f) +
                    (tt01 == TerrainType.JungleForest ? w01 : 0f) +
                    (tt11 == TerrainType.JungleForest ? w11 : 0f);
                if (jungleWeight > 0.05f)
                {
                    float darken = 1f - jungleWeight * 0.22f;
                    r *= darken; g *= darken; b *= darken;
                }

                dstPx[rowOff + px] = new Color(
                    (byte)Math.Clamp((int)r, 0, 255),
                    (byte)Math.Clamp((int)g, 0, 255),
                    (byte)Math.Clamp((int)b, 0, 255),
                    (byte)255).Premultiplied();
            }
        });

        // Paint scenic winding turquoise rivers & HoMM3 cobblestone roads directly onto the baked canvas!
        PaintRiversOnSurface(map, dst);
        PaintCobblestoneRoadsOnSurface(map, dst);
        dst.MarkDirty();
        return dst;
    }

    private static void PaintRiversOnSurface(ArchipelagoMap map, Texture2D surface)
    {
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                if (!map.TileAt(x, y).HasRiver) continue;
                var c = TileCenter(new TileCoord(x, y));
                StampRiverBlob(surface, c, 12f);

                // Connect smoothly to adjacent river tiles
                if (x + 1 < map.Width && map.TileAt(x + 1, y).HasRiver)
                    StampRiverSegment(surface, c, TileCenter(new TileCoord(x + 1, y)), 10.5f);
                if (y + 1 < map.Height && map.TileAt(x, y + 1).HasRiver)
                    StampRiverSegment(surface, c, TileCenter(new TileCoord(x, y + 1)), 10.5f);
            }
        }
    }

    private static void PaintCobblestoneRoadsOnSurface(ArchipelagoMap map, Texture2D surface)
    {
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                if (!map.TileAt(x, y).HasRoad) continue;
                var c = TileCenter(new TileCoord(x, y));
                StampCobbleDisk(surface, c, 6.4f);

                // Clean 4-directional cardinal HoMM3 cobblestone road links (no harsh diagonal X-crosses!)
                if (x + 1 < map.Width && map.TileAt(x + 1, y).HasRoad)
                    StampRoadSegment(surface, c, TileCenter(new TileCoord(x + 1, y)));
                if (y + 1 < map.Height && map.TileAt(x, y + 1).HasRoad)
                    StampRoadSegment(surface, c, TileCenter(new TileCoord(x, y + 1)));
            }
        }
    }

    private static void StampRiverSegment(Texture2D surface, Vector2 a, Vector2 b, float radius)
    {
        const int steps = 16;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float bend = MathF.Sin(t * MathF.PI) * 7f;
            var p = Vector2.Lerp(a, b, t) + new Vector2(bend, bend * 0.4f);
            StampRiverBlob(surface, p, radius);
        }
    }

    private static void StampRiverBlob(Texture2D surface, Vector2 center, float radius)
    {
        int rOuter = (int)MathF.Ceiling(radius + 4f);
        int minX = Math.Max(0, (int)center.X - rOuter);
        int maxX = Math.Min(surface.Width - 1, (int)center.X + rOuter);
        int minY = Math.Max(0, (int)center.Y - rOuter);
        int maxY = Math.Min(surface.Height - 1, (int)center.Y + rOuter);
        uint[] px = surface.Pixels;

        for (int y = minY; y <= maxY; y++)
        {
            int rowOff = y * surface.Width;
            for (int x = minX; x <= maxX; x++)
            {
                float d = MathF.Sqrt((x - center.X) * (x - center.X) + (y - center.Y) * (y - center.Y));
                if (d > radius + 3.5f) continue;

                if (d < radius - 1.5f)
                {
                    // Rich turquoise-cobalt sparkling stream center
                    float centerT = 1f - d / radius;
                    byte rr = (byte)(36 + centerT * 30);
                    byte gg = (byte)(126 + centerT * 52);
                    byte bb = (byte)(162 + centerT * 45);
                    px[rowOff + x] = new Color(rr, gg, bb, (byte)255).Premultiplied();
                }
                else if (d < radius + 1.2f)
                {
                    // Soft sandy/mossy river bank edge
                    px[rowOff + x] = BlendRgb(px[rowOff + x], 136, 152, 108, 0.55f);
                }
                else
                {
                    // Lush dark mossy bank shadow
                    px[rowOff + x] = BlendRgb(px[rowOff + x], 38, 66, 36, 0.35f);
                }
            }
        }
    }

    private static void StampRoadSegment(Texture2D surface, Vector2 a, Vector2 b)
    {
        const int steps = 16;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float sway = MathF.Sin(t * MathF.PI) * 4.5f;
            var p = Vector2.Lerp(a, b, t) + new Vector2(sway, -sway * 0.4f);
            StampCobbleDisk(surface, p, 6.4f);
        }
    }

    private static void StampCobbleDisk(Texture2D surface, Vector2 center, float radius)
    {
        int rMax = (int)MathF.Ceiling(radius + 2.5f);
        int minX = Math.Max(0, (int)center.X - rMax);
        int maxX = Math.Min(surface.Width - 1, (int)center.X + rMax);
        int minY = Math.Max(0, (int)center.Y - rMax);
        int maxY = Math.Min(surface.Height - 1, (int)center.Y + rMax);
        uint[] px = surface.Pixels;

        for (int y = minY; y <= maxY; y++)
        {
            int rowOff = y * surface.Width;
            for (int x = minX; x <= maxX; x++)
            {
                float d = MathF.Sqrt((x - center.X) * (x - center.X) + (y - center.Y) * (y - center.Y));
                if (d > radius + 2.2f) continue;

                // Cobblestone pattern hash (crisp HoMM3 pale sandstone pavers + dark mortar joints!)
                int cx = x / 5;
                int cy = y / 4;
                bool joint = (x % 5 == 0) || (y % 4 == 0);
                int stoneVar = ((cx * 37 + cy * 73) & 31) - 16;

                if (d < radius - 0.8f)
                {
                    byte cr = (byte)Math.Clamp((joint ? 88 : 178) + stoneVar, 40, 228);
                    byte cg = (byte)Math.Clamp((joint ? 78 : 164) + stoneVar, 36, 214);
                    byte cb = (byte)Math.Clamp((joint ? 64 : 138) + stoneVar, 30, 188);
                    px[rowOff + x] = BlendRgb(px[rowOff + x], cr, cg, cb, joint ? 0.65f : 0.88f);
                }
                else
                {
                    // Dark mossy road border curb
                    px[rowOff + x] = BlendRgb(px[rowOff + x], 66, 56, 42, 0.6f);
                }
            }
        }
    }

    // ==================== ANIMATED WORLD LAYERS ====================

    private void DrawAnimatedTerrainDetails(ArchipelagoMap map, int minX, int maxX, int minY, int maxY)
    {
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                byte fog = map.GetFog(x, y);
                if (fog == 0) continue;
                bool dimmed = fog == 1;
                ref readonly var tile = ref map.TileAt(x, y);
                var center = TileCenter(new TileCoord(x, y));

                // Animated ocean wave crests & sun glints
                if (tile.IsWater)
                {
                    float phase = _elapsed * 2.3f + x * 0.9f + y * 0.6f;
                    float wx = center.X - 14 + MathF.Sin(phase) * 7f;
                    float wy = center.Y + ((tile.DecorationSeed & 15) - 8) + MathF.Cos(phase * 0.7f) * 2.5f;
                    byte alpha = dimmed ? (byte)32 : (byte)(75 + 45 * MathF.Sin(phase));
                    Batch.DrawLine(new Vector2(wx, wy), new Vector2(wx + 18, wy), new Color((byte)178, (byte)238, (byte)242, alpha), 1.5f);
                    if ((tile.DecorationSeed & 3) == 0 && !dimmed)
                    {
                        float glint = MathF.Max(0f, MathF.Sin(_elapsed * 3.8f + x * 2.1f + y));
                        if (glint > 0.65f)
                            Batch.FillCircle(new Vector2(wx + 9, wy - 3), 2f, new Color((byte)255, (byte)248, (byte)215, (byte)(glint * 210)));
                    }
                }

                // Animated sparkling river current glints
                if (tile.HasRiver && !dimmed)
                {
                    float flow = ((_elapsed * 22f + tile.DecorationSeed) % 34f) - 17f;
                    Batch.DrawLine(new Vector2(center.X - 4, center.Y + flow - 3), new Vector2(center.X + 4, center.Y + flow + 2),
                        new Color((byte)205, (byte)248, (byte)255, (byte)155), 1.6f);
                }

                // Shimmering HoMM3 fairy/spirit sparkles on Sacred Ground & Rice Terraces!
                if (!dimmed && tile.Terrain is TerrainType.SacredGround or TerrainType.RiceTerrace && (tile.DecorationSeed & 3) == 0)
                {
                    float tw = 0.5f + 0.5f * MathF.Sin(_elapsed * 4.2f + tile.DecorationSeed);
                    if (tw > 0.55f)
                    {
                        float sx = center.X + ((tile.DecorationSeed & 31) - 16);
                        float sy = center.Y + (((tile.DecorationSeed >> 3) & 31) - 16) - MathF.Sin(_elapsed * 2f + x) * 4f;
                        byte sa = (byte)(tw * 220);
                        var col = new Color((byte)255, (byte)242, (byte)164, sa);
                        Batch.DrawLine(new Vector2(sx - 4, sy), new Vector2(sx + 4, sy), col, 1.3f);
                        Batch.DrawLine(new Vector2(sx, sy - 4), new Vector2(sx, sy + 4), col, 1.3f);
                    }
                }
            }
        }
    }

    private void DrawNatureProp(int x, int y, in MapTile tile, bool dimmed)
    {
        var center = TileCenter(new TileCoord(x, y));
        var tint = dimmed ? new Color(135, 138, 132) : Color.White;

        if (tile.Terrain == TerrainType.JungleForest && !tile.HasRoad && !tile.HasRiver)
        {
            var tex = _assets.GetMapObject("jungle_cluster");
            if (tex != null)
            {
                // Gentle wind breeze sway!
                float sway = MathF.Sin(_elapsed * 1.8f + x * 0.8f + y * 0.5f) * 1.8f;
                float scale = 74f + (tile.DecorationSeed & 15);
                var dst = new Rect(center.X - scale * 0.5f + sway, center.Y - scale * 0.66f, scale, scale);
                Batch.FillCircle(center + new Vector2(2, 10), scale * 0.30f, new Color(8, 14, 8, 90));
                Batch.Draw(new TextureRegion(tex), dst, tint);
            }
        }
        else if (tile.Terrain == TerrainType.HighlandRock)
        {
            bool nearVolcano = x > _controller.Map.Width - 10 && y < 10;
            var tex = _assets.GetMapObject(nearVolcano ? "volcano_ridge" : "mountain_cluster");
            if (tex != null)
            {
                float size = 90f + (tile.DecorationSeed & 15);
                var dst = new Rect(center.X - size * 0.5f, center.Y - size * 0.72f, size, size);
                Batch.FillCircle(center + new Vector2(2, 12), size * 0.32f, new Color(10, 8, 6, 105));
                Batch.Draw(new TextureRegion(tex), dst, tint);
            }
        }
        else if (!dimmed && tile.HasRoad && (tile.DecorationSeed % 29 == 0))
        {
            // Scenic road-side flickering Obor brazier!
            var tex = _assets.GetMapObject("sacred_brazier");
            if (tex != null)
            {
                var pos = center + new Vector2(18, -14);
                Batch.Draw(new TextureRegion(tex), new Rect(pos.X - 19, pos.Y - 24, 38, 38), Color.White);
                // Animated flickering flame tongue
                float flk = MathF.Sin(_elapsed * 11f + x * 3f) * 2.2f;
                Batch.FillCircle(pos + new Vector2(0, -10 + flk * 0.4f), 4.2f + flk * 0.35f, new Color((byte)255, (byte)184, (byte)64, (byte)165));
                if (_lighting.Lights.Count < 18)
                {
                    _lighting.Lights.Add(new PointLight2D
                    {
                        Position = pos,
                        Radius = 92f,
                        Color = new Color(255, 168, 72),
                        Intensity = 0.65f + 0.16f * MathF.Sin(_elapsed * 9f + x),
                        CastShadows = false
                    });
                }
            }
        }
        else if (tile.Terrain == TerrainType.SacredGround && !tile.HasRoad && !tile.HasRiver && (tile.DecorationSeed % 17 == 0))
        {
            var tex = _assets.GetMapObject("gapura_arch");
            if (tex != null)
            {
                Batch.Draw(new TextureRegion(tex), new Rect(center.X - 30, center.Y - 40, 60, 60), tint);
            }
        }
    }

    private void DrawMapObject(int x, int y, MapObject obj, bool dimmed)
    {
        var center = TileCenter(new TileCoord(x, y));
        var tint = dimmed ? new Color(145, 145, 145) : Color.White;

        string? spriteKey = obj.Kind switch
        {
            MapObjectKind.Town => ResolveTownSprite(obj.PayloadId),
            MapObjectKind.ResourceChest => "treasure_chest",
            MapObjectKind.TimberMill => "timber_mill",
            MapObjectKind.SpiceMarket => "spice_bazaar",
            MapObjectKind.GoldMine or MapObjectKind.StoneQuarry or MapObjectKind.SulfurPit or MapObjectKind.CrystalShrine => "crystal_mine",
            MapObjectKind.CandiShrine => "candi_shrine",
            MapObjectKind.PusakaObelisk => "pusaka_obelisk",
            MapObjectKind.Harbor => "phinisi_ship",
            MapObjectKind.BanyanSanctuary => "waterfall_shrine",
            MapObjectKind.ColossalBossLair => "volcano_merapi",
            _ => null
        };

        float size = obj.Kind switch
        {
            MapObjectKind.Town => 96f,
            MapObjectKind.ColossalBossLair => 104f,
            MapObjectKind.Harbor => 76f,
            MapObjectKind.BanyanSanctuary => 78f,
            MapObjectKind.PusakaObelisk => 72f,
            MapObjectKind.ResourceChest => 54f,
            _ => 72f
        };

        // Ground shadow
        Batch.FillCircle(new Vector2(center.X, center.Y + 15), size * 0.30f, new Color(8, 6, 4, 115));

        if (obj.Kind == MapObjectKind.NeutralArmy && obj.GuardArmy is { Count: > 0 })
        {
            var lead = obj.GuardArmy[0].Definition;
            var tex = _assets.GetCreatureSprite(lead.SpriteKey);
            if (tex != null)
            {
                float bob = MathF.Sin(_elapsed * 3.4f + x) * 2.8f;
                var dst = new Rect(center.X - 31, center.Y - 40 + bob, 62, 62);
                Batch.Draw(new TextureRegion(tex), dst, tint);
            }
            // Subtle crimson hostility ring beneath neutral guard
            Batch.DrawCircle(center + new Vector2(0, 14), 17f, new Color(218, 62, 48, 175), 1.6f);
        }
        else if (spriteKey != null)
        {
            var tex = _assets.GetMapObject(spriteKey);
            if (tex != null)
            {
                float bob = obj.Kind switch
                {
                    MapObjectKind.PusakaObelisk => MathF.Sin(_elapsed * 2.8f + x) * 4f,
                    MapObjectKind.Harbor => MathF.Sin(_elapsed * 2.1f + x) * 2.6f,
                    _ => 0f
                };
                var dst = new Rect(center.X - size * 0.5f, center.Y - size * 0.66f + bob, size, size);
                Batch.Draw(new TextureRegion(tex), dst, tint);
            }
        }

        // Animated specialty accents per landmark!
        if (!dimmed)
        {
            if (obj.Kind == MapObjectKind.PusakaObelisk)
            {
                // Orbiting golden Wayang energy motes!
                for (int m = 0; m < 3; m++)
                {
                    float ang = _elapsed * 2.4f + m * (MathF.PI * 2f / 3f);
                    var mp = new Vector2(center.X + MathF.Cos(ang) * 22f, center.Y - 16f + MathF.Sin(ang) * 8f);
                    Batch.FillCircle(mp, 3.2f, new Color(255, 234, 134, 225));
                }
            }
            else if (obj.Kind == MapObjectKind.ColossalBossLair)
            {
                // Rising volcanic smoke puffs & molten glow!
                for (int s = 0; s < 3; s++)
                {
                    float cycle = (_elapsed * 0.55f + s * 0.33f) % 1f;
                    var sp = new Vector2(center.X + MathF.Sin(cycle * 5f + s) * 8f, center.Y - 42f - cycle * 32f);
                    byte a = (byte)((1f - cycle) * 115);
                    Batch.FillCircle(sp, 7f + cycle * 11f, new Color((byte)64, (byte)48, (byte)44, a));
                }
            }
            else if (obj.Kind == MapObjectKind.ResourceChest)
            {
                float gl = 0.5f + 0.5f * MathF.Sin(_elapsed * 5.2f + x);
                if (gl > 0.5f)
                {
                    var gp = center + new Vector2(-4, -10);
                    Batch.FillCircle(gp, 3f * gl, new Color((byte)255, (byte)244, (byte)176, (byte)(gl * 230)));
                }
            }
            else if (obj.Kind == MapObjectKind.BanyanSanctuary)
            {
                // Falling turquoise waterfall mist shimmer
                float drop = (_elapsed * 26f) % 16f;
                Batch.FillCircle(center + new Vector2(0, -10 + drop), 3f, new Color(165, 245, 245, 165));
            }
        }

        // Animated fluttering silk ownership flag!
        if (obj.OwnerPlayerId >= 0)
        {
            var flagBase = center + new Vector2(22, -32);
            var flagColor = obj.OwnerPlayerId == 0 ? new Color(236, 184, 68) : new Color(208, 54, 48);
            var flagEdge = obj.OwnerPlayerId == 0 ? new Color(184, 52, 42) : new Color(92, 20, 24);
            Batch.DrawLine(flagBase, flagBase + new Vector2(0, 22), new Color(238, 220, 185), 2f);
            float w1 = MathF.Sin(_elapsed * 6.5f + x) * 2.2f;
            float w2 = MathF.Sin(_elapsed * 6.5f + x - 1.1f) * 3.2f;
            Batch.FillQuad(
                flagBase,
                flagBase + new Vector2(8, w1),
                flagBase + new Vector2(8, 9 + w1),
                flagBase + new Vector2(0, 9),
                flagColor);
            Batch.FillQuad(
                flagBase + new Vector2(8, w1),
                flagBase + new Vector2(16, 1 + w2),
                flagBase + new Vector2(16, 8 + w2),
                flagBase + new Vector2(8, 9 + w1),
                flagEdge);
        }

        // Dynamic 2D Lights for towns, obelisks, shrines & Mount Merapi!
        if (!dimmed && _lighting.Lights.Count < 18)
        {
            if (obj.Kind == MapObjectKind.Town)
                _lighting.Lights.Add(new PointLight2D { Position = center, Radius = 170f, Color = new Color(255, 214, 130), Intensity = 0.78f, CastShadows = false });
            else if (obj.Kind == MapObjectKind.PusakaObelisk)
                _lighting.Lights.Add(new PointLight2D { Position = center, Radius = 130f, Color = new Color(255, 230, 122), Intensity = 0.88f + 0.16f * MathF.Sin(_elapsed * 4f), CastShadows = false });
            else if (obj.Kind == MapObjectKind.ColossalBossLair)
                _lighting.Lights.Add(new PointLight2D { Position = center, Radius = 195f, Color = new Color(255, 72, 40), Intensity = 1.05f + 0.22f * MathF.Sin(_elapsed * 3.2f), CastShadows = false });
            else if (obj.Kind is MapObjectKind.CandiShrine or MapObjectKind.BanyanSanctuary)
                _lighting.Lights.Add(new PointLight2D { Position = center, Radius = 115f, Color = new Color(110, 238, 206), Intensity = 0.70f, CastShadows = false });
        }
    }

    private void DrawHero(Hero hero, bool selected)
    {
        var center = _heroVisualPos.TryGetValue(hero.Id, out var vp) ? vp : TileCenter(hero.Position);
        float bob = MathF.Sin(_elapsed * 4.2f + hero.OwnerPlayerId) * 2.2f;

        if (selected)
        {
            float r = 24f + MathF.Sin(_elapsed * 5f) * 2.5f;
            Batch.DrawCircle(new Vector2(center.X, center.Y + 8), r, new Color(252, 212, 114, 240), 2.4f);
            Batch.DrawCircle(new Vector2(center.X, center.Y + 8), r + 4f, new Color(72, 216, 190, 140), 1.4f);
        }

        Batch.FillCircle(new Vector2(center.X, center.Y + 14), 19f, new Color(8, 6, 4, 130));

        var tex = _assets.GetMapObject(hero.IsOnShip ? "phinisi_ship" : "hero_rider");
        if (tex != null)
        {
            var dst = new Rect(center.X - 35, center.Y - 46 + bob, 70, 70);
            var tint = hero.OwnerPlayerId == 0 ? Color.White : new Color(238, 165, 175);
            Batch.Draw(new TextureRegion(tex), dst, tint);
        }

        string shortName = hero.Name.Length > 12 ? hero.Name[..12] : hero.Name;
        float pillW = shortName.Length * 7.2f + 12f;
        var tagBg = hero.OwnerPlayerId == 0 ? new Color(24, 18, 14, 234) : new Color(72, 18, 22, 238);
        var tagBorder = hero.OwnerPlayerId == 0 ? new Color(217, 164, 65) : new Color(214, 72, 62);
        var nameRect = new Rect(center.X - pillW * 0.5f, center.Y + 16, pillW, 15);
        Batch.FillRect(nameRect, tagBg);
        Batch.DrawRect(nameRect, tagBorder, 1.3f);
        Batch.DrawString(shortName, new Vector2(nameRect.X + 6, nameRect.Y + 4), new Color(248, 236, 212), 1f);

        if (selected && _lighting.Lights.Count < 20)
        {
            _lighting.Lights.Add(new PointLight2D { Position = center, Radius = 140f, Color = new Color(255, 222, 150), Intensity = 0.65f, CastShadows = false });
        }
    }

    private void DrawPlannedPath()
    {
        var selectedHero = _controller.SelectedHero;
        if (selectedHero == null || _controller.PlannedPath.Count == 0) return;

        for (int i = 0; i < _controller.PlannedPath.Count; i++)
        {
            var step = _controller.PlannedPath[i];
            bool reachableNow = step.CumulativeCost <= selectedHero.MovementPoints;
            var col = reachableNow ? new Color(84, 238, 192, 240) : new Color(245, 192, 88, 220);
            var center = TileCenter(step.Coord);

            if (i == _controller.PlannedPath.Count - 1)
            {
                float pulse = 15f + MathF.Sin(_elapsed * 6f) * 2.5f;
                Batch.DrawCircle(center, pulse, col, 2.5f);
                Batch.DrawCircle(center, 7f, col, 2f);
                Batch.DrawLine(center - new Vector2(9, 9), center + new Vector2(9, 9), col, 2f);
                Batch.DrawLine(center + new Vector2(-9, 9), center + new Vector2(9, -9), col, 2f);
            }
            else
            {
                Batch.FillCircle(center, 6f, col);
                Batch.DrawCircle(center, 8f, new Color(18, 14, 11, 215), 1.4f);
            }
        }
    }

    private void DrawDriftingClouds(Rect vis)
    {
        float mapW = _controller.Map.Width * TileSize;
        for (int i = 0; i < 6; i++)
        {
            float cx = ((_elapsed * (11f + i * 2.3f) + i * 310f) % (mapW + 320f)) - 160f;
            float cy = 120f + i * 185f + MathF.Sin(_elapsed * 0.25f + i) * 24f;
            if (cx + 150 < vis.X || cx - 150 > vis.X + vis.Width || cy + 90 < vis.Y || cy - 90 > vis.Y + vis.Height)
                continue;
            var cloudShadow = new Color(12, 16, 20, 26);
            Batch.FillCircle(new Vector2(cx, cy), 68f, cloudShadow);
            Batch.FillCircle(new Vector2(cx + 46, cy + 8), 52f, cloudShadow);
            Batch.FillCircle(new Vector2(cx - 42, cy + 12), 46f, cloudShadow);
        }
    }

    private void DrawOrganicFogOfWar(ArchipelagoMap map, int minX, int maxX, int minY, int maxY)
    {
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                byte fog = map.GetFog(x, y);
                if (fog == 2) continue;
                var center = TileCenter(new TileCoord(x, y));
                if (fog == 0)
                {
                    // Multi-ring silky feathered twilight mist clouds (zero harsh circular cutouts!)
                    Batch.FillCircle(center, TileSize * 1.05f, new Color(15, 13, 12, 65));
                    Batch.FillCircle(center, TileSize * 0.86f, new Color(14, 12, 11, 135));
                    Batch.FillCircle(center, TileSize * 0.68f, new Color(12, 10, 9, 230));
                }
                else
                {
                    Batch.FillCircle(center, TileSize * 0.85f, new Color(14, 12, 11, 55));
                }
            }
        }
    }

    // ==================== LOW-LEVEL PIXEL SAMPLING & NOISE HELPERS ====================

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SampleTerrain(Texture2D? tex, TerrainType fallback, int px, int py, out float r, out float g, out float b)
    {
        if (tex != null)
        {
            // Seamless mirror-repeat UV wrapping so zero tile seams appear at 256px boundaries!
            int w = tex.Width;
            int h = tex.Height;
            int u = ((px % (w * 2)) + (w * 2)) % (w * 2);
            if (u >= w) u = (w * 2 - 1) - u;
            int v = ((py % (h * 2)) + (h * 2)) % (h * 2);
            if (v >= h) v = (h * 2 - 1) - v;
            uint c = tex.Pixels[v * w + u];
            r = c & 0xFF;
            g = (c >> 8) & 0xFF;
            b = (c >> 16) & 0xFF;
            return;
        }

        switch (fallback)
        {
            case TerrainType.DeepOcean: r = 18; g = 62; b = 96; break;
            case TerrainType.ShallowSea: r = 38; g = 128; b = 132; break;
            case TerrainType.CoastalSand: r = 204; g = 180; b = 126; break;
            case TerrainType.VolcanicAsh: r = 64; g = 46; b = 42; break;
            default: r = 62; g = 114; b = 52; break;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsWaterTerrain(TerrainType t) => t is TerrainType.DeepOcean or TerrainType.ShallowSea;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SmoothStep(float t) => t * t * (3f - 2f * t);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SmoothNoise(float x, float y, int seed)
    {
        int ix = (int)MathF.Floor(x);
        int iy = (int)MathF.Floor(y);
        float fx = SmoothStep(x - ix);
        float fy = SmoothStep(y - iy);
        float a = Hash01(ix, iy, seed);
        float b = Hash01(ix + 1, iy, seed);
        float c = Hash01(ix, iy + 1, seed);
        float d = Hash01(ix + 1, iy + 1, seed);
        return (a + (b - a) * fx) * (1f - fy) + (c + (d - c) * fx) * fy;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Hash01(int x, int y, int seed)
    {
        int n = x * 374761393 + y * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFF) / 32767f;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint BlendRgb(uint dst, byte sr, byte sg, byte sb, float alpha)
    {
        float inv = 1f - alpha;
        byte dr = (byte)(dst & 0xFF);
        byte dg = (byte)((dst >> 8) & 0xFF);
        byte db = (byte)((dst >> 16) & 0xFF);
        return new Color(
            (byte)(dr * inv + sr * alpha),
            (byte)(dg * inv + sg * alpha),
            (byte)(db * inv + sb * alpha),
            (byte)255).Premultiplied();
    }

    private string ResolveTownSprite(string? townId)
    {
        var town = _controller.Towns.FirstOrDefault(t => t.Id == townId);
        return town != null ? FactionCatalog.GetFaction(town.Faction).MapCastleSprite : "castle_majapahit";
    }

    private string DescribeTile(TileCoord c)
    {
        if (_controller.Map.GetFog(c.X, c.Y) == 0)
            return Language == GameLanguage.English ? "Uncharted Archipelago Mist" : "Kabut Kepulauan Belum Terjamah";

        var hero = _controller.Heroes.FirstOrDefault(h => h.Position == c);
        if (hero != null)
            return $"{hero.Name} ({hero.HeroClass} Lv.{hero.Level})";

        ref readonly var tile = ref _controller.Map.TileAt(c);
        if (tile.Object != null)
            return tile.Object.Label.Get(Language);

        if (tile.HasRoad)
            return Language == GameLanguage.English ? $"Jalan Batu Candi ({tile.Terrain})" : $"Jalan Batu Candi ({tile.Terrain})";
        if (tile.HasRiver)
            return Language == GameLanguage.English ? "Nusantara Riverbank" : "Aliran Sungai Nusantara";

        return tile.Terrain.ToString();
    }

    private void ClampCamera()
    {
        float mapW = _controller.Map.Width * TileSize;
        float mapH = _controller.Map.Height * TileSize;
        float halfW = (Width * 0.5f) / Camera.Zoom;
        float halfH = (Height * 0.5f) / Camera.Zoom;
        float cx = mapW <= halfW * 2 ? mapW * 0.5f : Math.Clamp(Camera.Position.X, halfW - 40, mapW - halfW + 40);
        float cy = mapH <= halfH * 2 ? mapH * 0.5f : Math.Clamp(Camera.Position.Y, halfH - 40, mapH - halfH + 40);
        Camera.Position = new Vector2(cx, cy);
    }

    private static Vector2 TileCenter(TileCoord c) => new(c.X * TileSize + TileSize * 0.5f, c.Y * TileSize + TileSize * 0.5f);
}
