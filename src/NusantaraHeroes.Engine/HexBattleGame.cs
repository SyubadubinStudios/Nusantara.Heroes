using System.Numerics;
using Blitz.Net;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Input;
using Blitz.Net.Mathematics;
using Blitz.Net.Particles;
using NusantaraHeroes.Audio;
using NusantaraHeroes.Core.Combat;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;

namespace NusantaraHeroes.Engine;

/// <summary>
/// Interactive Blitz.Net 15x11 staggered hex tactical battlefield renderer.
/// Drives pose-to-pose creature animations, 2D dynamic spell/wayang lighting,
/// particle bursts, floating damage indicators, and HoMM3 hover attack previews.
/// </summary>
public sealed class HexBattleGame : Game
{
    private const float HexRadius = 31f;
    private static readonly float HexWidth = MathF.Sqrt(3f) * HexRadius; // ~53.7f
    private const float HexVertStep = HexRadius * 1.48f;                 // ~45.9f
    private const float GridOriginX = 210f;
    private const float GridOriginY = 178f;

    private readonly AssetBank _assets;
    private readonly GamelanAudioEngine _audio;
    private readonly LightingSystem _lighting = new();
    private readonly ParticleSystem2D _fxParticles;
    private readonly HashSet<HexCoord> _reachableHexes = [];
    private readonly Dictionary<string, UnitAnimState> _animStates = new(StringComparer.Ordinal);
    private readonly List<FloatingPopup> _popups = [];
    private readonly List<ProjectileFx> _projectiles = [];

    private HexBattleEngine? _engine;
    private Texture2D? _backdrop;
    private HexCoord _hoveredHex = new(-1, -1);
    private float _elapsed;
    private float _aiCooldown;
    private float _spellFlashTimer;
    private Vector2 _spellFlashPos;
    private Color _spellFlashColor = new(255, 212, 110);

    public bool AutoCombatEnabled { get; set; }
    public string? PendingSpellId { get; set; }
    public GameLanguage Language { get; set; } = GameLanguage.Indonesian;

    public event Action<string>? HoverStatusChanged;
    public event Action? BattleStateUpdated;

    public HexBattleGame(AssetBank assets, GamelanAudioEngine audio)
        : base(new GameSettings
        {
            Title = "Nusantara Tactical Hex Battle",
            Width = 1200,
            Height = 620,
            ClearColor = new Color(20, 16, 14)
        })
    {
        _assets = assets;
        _audio = audio;

        _lighting.Ambient = new Color(224, 214, 198);
        _lighting.Downscale = 2;

        var pSettings = new ParticleEmitterSettings
        {
            Rate = 0f,
            Shape = EmitterShape.Circle,
            ShapeSize = new Vector2(12, 12),
            Direction = -MathF.PI / 2f,
            Spread = MathF.PI,
            Speed = new Vector2(35, 130),
            Lifetime = new Vector2(0.35f, 0.85f),
            StartSize = new Vector2(4f, 8f),
            EndSize = new Vector2(0.5f, 1.5f),
            StartColor = new Color(255, 214, 115, 245),
            StartColorAlt = new Color(245, 92, 54, 235),
            EndColor = new Color(255, 160, 60, 0),
            Blend = BlendMode.Additive,
            WorldSpace = true
        };
        _fxParticles = new ParticleSystem2D(pSettings, capacity: 1024, seed: 777) { Emitting = false };
    }

    public HexBattleEngine? Engine => _engine;

    public void AttachBattle(HexBattleEngine engine)
    {
        _engine = engine;
        _backdrop = _assets.GetTexture(engine.BackdropAsset);
        _animStates.Clear();
        _popups.Clear();
        _projectiles.Clear();
        AutoCombatEnabled = false;
        PendingSpellId = null;
        _aiCooldown = 0.4f;
        RefreshReachable();
    }

    public void RefreshReachable()
    {
        _reachableHexes.Clear();
        if (_engine?.ActiveUnit is { Side: 0 } unit && _engine.Outcome == BattleOutcome.InProgress)
        {
            _engine.FillReachableHexes(unit, _reachableHexes);
        }
    }

    protected override void Update(in GameTime time)
    {
        float dt = time.Delta;
        _elapsed += dt;
        if (_engine == null) return;

        // Drain simulation visual events into pose animations, particles, popups & audio!
        while (_engine.TryDequeueVisualEvent(out var evt))
        {
            ConsumeVisualEvent(evt);
        }

        // Update pose-to-pose anim timers
        foreach (var st in _animStates.Values)
        {
            if (st.ActionTimer > 0f)
            {
                st.ActionTimer = MathF.Max(0f, st.ActionTimer - dt);
                if (st.ActionTimer <= 0f) st.Pose = UnitPose.Idle;
            }
            if (st.HitFlash > 0f) st.HitFlash = MathF.Max(0f, st.HitFlash - dt);
        }

        // Update floating damage/heal popups
        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            var p = _popups[i];
            p.Age += dt;
            p.Pos = new Vector2(p.Pos.X, p.Pos.Y - 28f * dt);
            if (p.Age >= p.Lifetime) _popups.RemoveAt(i);
            else _popups[i] = p;
        }

        // Update ranged/spell projectiles
        for (int i = _projectiles.Count - 1; i >= 0; i--)
        {
            var pr = _projectiles[i];
            pr.Progress += dt * 3.6f;
            if (pr.Progress >= 1f) _projectiles.RemoveAt(i);
            else _projectiles[i] = pr;
        }

        if (_spellFlashTimer > 0f) _spellFlashTimer = MathF.Max(0f, _spellFlashTimer - dt);

        // AI & Auto-Combat pacing
        if (_engine.Outcome == BattleOutcome.InProgress && _engine.ActiveUnit is { } active)
        {
            bool aiControlled = active.Side == 1 || AutoCombatEnabled;
            if (aiControlled)
            {
                _aiCooldown -= dt;
                if (_aiCooldown <= 0f)
                {
                    _engine.ExecuteAiTurn();
                    RefreshReachable();
                    BattleStateUpdated?.Invoke();
                    _aiCooldown = 0.55f;
                }
            }
        }

        // Mouse hex picking & player interaction
        var mouseHex = PixelToHex(Input.MousePosition);
        if (mouseHex != _hoveredHex)
        {
            _hoveredHex = mouseHex;
            HoverStatusChanged?.Invoke(BuildHoverHint(mouseHex));
        }

        if (Input.IsPressed(MouseButton.Left) &&
            _engine.Outcome == BattleOutcome.InProgress &&
            mouseHex.IsInBounds())
        {
            HandleHexClick(mouseHex);
        }

        Camera.Update(dt);
        _fxParticles.Simulate(dt);
    }

    private void HandleHexClick(HexCoord hex)
    {
        if (_engine == null) return;

        // Pending spell target selection
        if (PendingSpellId != null)
        {
            var clickedUnit = _engine.GetUnitAt(hex);
            if (_engine.CastSpell(PendingSpellId, clickedUnit))
            {
                PendingSpellId = null;
                _audio.PlaySfx(GameSfx.SpellChime);
                RefreshReachable();
                BattleStateUpdated?.Invoke();
            }
            return;
        }

        var active = _engine.ActiveUnit;
        if (active == null || active.Side != 0 || AutoCombatEnabled) return;

        var occupant = _engine.GetUnitAt(hex);
        if (occupant != null && occupant.Side == 1)
        {
            if (_engine.AttackTarget(occupant))
            {
                RefreshReachable();
                BattleStateUpdated?.Invoke();
            }
            return;
        }

        if (_reachableHexes.Contains(hex))
        {
            if (_engine.MoveActiveUnit(hex))
            {
                _audio.PlaySfx(GameSfx.UiClick, 0.55f, 0.85f);
                RefreshReachable();
                BattleStateUpdated?.Invoke();
            }
        }
    }

    private void ConsumeVisualEvent(BattleVisualEvent evt)
    {
        var toPx = HexCenter(evt.ToHex);
        var fromPx = HexCenter(evt.FromHex);

        switch (evt.Kind)
        {
            case BattleVisualEventKind.MeleeAttack:
                TriggerPose(evt.SourceUnitId, UnitPose.Attack, 0.52f);
                _audio.PlaySfx(GameSfx.KerisSlash, 0.8f);
                _fxParticles.Settings.StartColor = new Color(255, 214, 118, 245);
                _fxParticles.Settings.StartColorAlt = new Color(240, 88, 52, 230);
                _fxParticles.Burst(24, toPx);
                Camera.Shake(5.5f, 0.18f);
                break;

            case BattleVisualEventKind.RangedShot:
                TriggerPose(evt.SourceUnitId, UnitPose.Attack, 0.45f);
                _audio.PlaySfx(GameSfx.ArrowShot, 0.7f);
                _projectiles.Add(new ProjectileFx(fromPx, toPx, new Color(255, 224, 130)));
                _fxParticles.Burst(16, toPx);
                break;

            case BattleVisualEventKind.SpellCast:
                TriggerPose(evt.SourceUnitId, UnitPose.RoarOrCast, 0.65f);
                _audio.PlaySfx(evt.Tag == "eclipse_wave" ? GameSfx.BossRoar : GameSfx.SpellChime, 0.9f);
                _spellFlashTimer = 0.65f;
                _spellFlashPos = toPx;
                _spellFlashColor = evt.Tag == "eclipse_wave" ? new Color(245, 58, 48) : new Color(255, 215, 110);
                _fxParticles.Settings.StartColor = _spellFlashColor;
                _fxParticles.Settings.StartColorAlt = new Color(95, 232, 210, 235);
                _fxParticles.Burst(48, toPx);
                Camera.Shake(8f, 0.25f);
                break;

            case BattleVisualEventKind.DamagePopup:
                if (_animStates.TryGetValue(evt.SourceUnitId, out var st)) st.HitFlash = 0.25f;
                string txt = string.IsNullOrEmpty(evt.Tag) ? $"-{evt.Amount}" : $"-{evt.Amount} ({evt.Tag})";
                _popups.Add(new FloatingPopup(txt, toPx + new Vector2(0, -34), new Color(255, 112, 88), 1.25f));
                break;

            case BattleVisualEventKind.HealPopup:
                _popups.Add(new FloatingPopup($"+{evt.Amount} HP", toPx + new Vector2(0, -34), new Color(108, 240, 178), 1.2f));
                _fxParticles.Settings.StartColor = new Color(105, 242, 182, 240);
                _fxParticles.Burst(22, toPx);
                break;

            case BattleVisualEventKind.BossPhaseShift:
                TriggerPose(evt.SourceUnitId, UnitPose.RoarOrCast, 0.9f);
                _audio.PlaySfx(GameSfx.BossRoar, 1f);
                _popups.Add(new FloatingPopup(evt.Tag, toPx + new Vector2(0, -64), new Color(255, 86, 62), 1.8f));
                _spellFlashTimer = 0.9f;
                _spellFlashPos = toPx;
                _spellFlashColor = new Color(255, 52, 42);
                Camera.Shake(12f, 0.35f);
                _fxParticles.Burst(64, toPx);
                break;

            case BattleVisualEventKind.MoraleSurge:
                _popups.Add(new FloatingPopup("MORALE!", toPx + new Vector2(0, -48), new Color(255, 224, 108), 1.3f));
                break;

            case BattleVisualEventKind.LuckyStrike:
                _popups.Add(new FloatingPopup("LUCK x2!", toPx + new Vector2(0, -52), new Color(110, 245, 220), 1.3f));
                break;
        }
    }

    private void TriggerPose(string unitId, UnitPose pose, float duration)
    {
        if (!_animStates.TryGetValue(unitId, out var st))
        {
            st = new UnitAnimState();
            _animStates[unitId] = st;
        }
        st.Pose = pose;
        st.ActionTimer = duration;
        st.ActionDuration = duration;
    }

    protected override void Draw(in GameTime time)
    {
        Framebuffer.Clear(Settings.ClearColor);
        if (_engine == null) return;

        Batch.Begin(Framebuffer, Camera.GetViewMatrix());

        // 1. Painted Nusantara Battlefield Backdrop
        if (_backdrop != null)
        {
            Batch.Draw(new TextureRegion(_backdrop), new Rect(0, 0, Width, Height), Color.White);
        }

        // Subtle dark atmospheric veil on bottom playfield so hex outlines pop crisply
        Batch.FillRect(new Rect(0, 145, Width, Height - 145), new Color(14, 12, 10, 42));

        // 2. Staggered 15x11 Hex Grid
        var active = _engine.ActiveUnit;
        for (int r = 0; r < HexBattleEngine.Rows; r++)
        {
            for (int c = 0; c < HexBattleEngine.Cols; c++)
            {
                var hex = new HexCoord(c, r);
                var center = HexCenter(hex);
                bool isObs = _engine.IsObstacle(hex);
                bool isReach = _reachableHexes.Contains(hex);
                bool isActive = active != null && active.Occupies(hex);
                bool isHover = hex == _hoveredHex;

                if (isReach)
                {
                    FillHex(center, HexRadius - 1.5f, new Color(45, 168, 146, 78));
                }
                if (isActive)
                {
                    byte pulse = (byte)(100 + 45 * MathF.Sin(_elapsed * 5f));
                    FillHex(center, HexRadius - 1f, new Color((byte)242, (byte)198, (byte)92, pulse));
                }
                if (isHover && !isObs)
                {
                    var occ = _engine.GetUnitAt(hex);
                    var hCol = (occ != null && occ.Side == 1)
                        ? new Color(224, 68, 54, 130)
                        : new Color(246, 214, 128, 92);
                    FillHex(center, HexRadius - 1f, hCol);
                }

                // Hex outline
                var lineCol = isActive
                    ? new Color(255, 224, 120, 235)
                    : isReach
                        ? new Color(96, 224, 196, 170)
                        : new Color(230, 206, 162, 58);
                DrawHexOutline(center, HexRadius, lineCol, isActive ? 2.2f : 1.1f);

                // Tactical Obstacle (mossy Candi stone boulder / banyan root)
                if (isObs)
                {
                    Batch.FillCircle(center + new Vector2(0, 5), 18f, new Color(16, 13, 10, 120));
                    Batch.FillCircle(center, 15f, _engine.IsColossalBossBattle ? new Color(64, 48, 46) : new Color(92, 86, 72));
                    Batch.FillCircle(center - new Vector2(3, 4), 9f, _engine.IsColossalBossBattle ? new Color(115, 58, 42) : new Color(116, 124, 82));
                    Batch.DrawCircle(center, 15f, new Color(34, 28, 22), 1.5f);
                }
            }
        }

        // 3. Draw Units sorted top-to-bottom by row for clean overlap depth
        var sortedUnits = _engine.Units.Where(u => u.IsAlive).OrderBy(u => u.Position.Row).ThenBy(u => u.Position.Col);
        foreach (var unit in sortedUnits)
        {
            DrawBattleUnit(unit, unit == active);
        }

        // 4. Ranged / Spell projectiles
        for (int i = 0; i < _projectiles.Count; i++)
        {
            var pr = _projectiles[i];
            var p = Vector2.Lerp(pr.From, pr.To, pr.Progress);
            Batch.FillCircle(p, 5.5f, pr.Color);
            Batch.DrawLine(Vector2.Lerp(pr.From, pr.To, MathF.Max(0, pr.Progress - 0.16f)), p, pr.Color, 2.5f);
        }

        // 5. Particles & Floating Damage/Heal Popups
        _fxParticles.Draw(Batch);
        for (int i = 0; i < _popups.Count; i++)
        {
            var pop = _popups[i];
            Batch.DrawString(pop.Text, pop.Pos - new Vector2(pop.Text.Length * 4f, 0), pop.Color, 1.35f);
        }

        Batch.End();

        // 6. Dynamic 2D Lighting (Wayang spotlight on active unit + volcanic boss glow + spell flashes)
        _lighting.Lights.Clear();
        _lighting.Ambient = _engine.IsColossalBossBattle ? new Color(196, 174, 168) : new Color(224, 218, 206);
        if (active != null && active.IsAlive)
        {
            _lighting.Lights.Add(new PointLight2D
            {
                Position = HexCenter(active.Position),
                Radius = 155f,
                Color = new Color(255, 224, 148),
                Intensity = 0.65f,
                CastShadows = false
            });
        }
        if (_engine.ColossalBoss is { IsAlive: true } boss)
        {
            _lighting.Lights.Add(new PointLight2D
            {
                Position = HexCenter(boss.Position),
                Radius = 210f,
                Color = new Color(255, 76, 46),
                Intensity = 0.72f + 0.18f * MathF.Sin(_elapsed * 4f),
                CastShadows = false
            });
        }
        if (_spellFlashTimer > 0f)
        {
            _lighting.Lights.Add(new PointLight2D
            {
                Position = _spellFlashPos,
                Radius = 260f,
                Color = _spellFlashColor,
                Intensity = _spellFlashTimer * 1.8f,
                CastShadows = false
            });
        }
        _lighting.Apply(Framebuffer, Camera);
    }

    private void DrawBattleUnit(BattleUnit unit, bool isActive)
    {
        var center = HexCenter(unit.Position);
        if (unit.Definition.FootprintHexes > 1)
        {
            var tailCenter = HexCenter(new HexCoord(unit.Position.Col + (unit.Side == 1 ? 1 : -1), unit.Position.Row));
            center = (center + tailCenter) * 0.5f;
        }

        _animStates.TryGetValue(unit.Id, out var anim);
        float phaseSeed = unit.Position.Row * 1.1f + unit.Position.Col * 0.7f;
        float bob = MathF.Sin(_elapsed * 3.2f + phaseSeed) * (unit.Definition.IsFlying ? 5.5f : 1.6f);

        // Determine pose frame (0=Idle, 1=Anticipation, 2=Attack Strike, 3=Roar/Defend)
        int poseFrame = 0;
        float lungeX = 0f;
        if (anim != null && anim.Pose == UnitPose.Attack && anim.ActionDuration > 0f)
        {
            float t = 1f - anim.ActionTimer / anim.ActionDuration;
            poseFrame = t < 0.25f ? 1 : (t < 0.75f ? 2 : 3);
            lungeX = MathF.Sin(t * MathF.PI) * (unit.Side == 0 ? 22f : -22f);
        }
        else if (anim != null && anim.Pose == UnitPose.RoarOrCast)
        {
            poseFrame = 3;
        }
        else
        {
            // Subtle pose-to-pose breathing idle between Frame 0 and Frame 1
            poseFrame = ((int)((_elapsed * 1.6f + phaseSeed) % 2f) == 1) ? 1 : 0;
        }

        float spriteSize = unit.IsColossal ? 196f : (unit.Definition.Tier >= 6 ? 98f : 82f);

        // Ground shadow + crimson eclipse halo for Colossal Bosses
        Batch.FillCircle(center + new Vector2(0, 15), spriteSize * 0.28f, new Color(8, 6, 5, 130));
        if (unit.IsColossal)
        {
            Batch.DrawCircle(center + new Vector2(0, 12), 56f, new Color(245, 86, 52, 185), 2.5f);
            Batch.DrawCircle(center + new Vector2(0, 12), 46f, new Color(255, 206, 110, 130), 1.5f);
        }

        // Status aura rings
        if (unit.ShieldRounds > 0)
            Batch.DrawCircle(center + new Vector2(0, 8), 26f, new Color(255, 215, 110, 210), 2f);
        if (unit.HasteRounds > 0)
            Batch.DrawCircle(center + new Vector2(0, 8), 29f, new Color(86, 232, 194, 190), 1.8f);
        if (unit.CurseRounds > 0 || unit.SlowRounds > 0)
            Batch.DrawCircle(center + new Vector2(0, 8), 27f, new Color(186, 86, 235, 190), 1.8f);

        // Flip logic: regular sprites face RIGHT by default (so Side 1 flips X);
        // batara_kala_boss strip natively faces LEFT (so Side 0 flips X)!
        bool nativeFacesLeft = string.Equals(unit.Definition.SpriteKey, "batara_kala_boss", StringComparison.Ordinal);
        bool flipX = nativeFacesLeft ? (unit.Side == 0) : (unit.Side == 1);

        var tint = (anim != null && anim.HitFlash > 0f)
            ? new Color(255, 145, 130)
            : (isActive ? new Color(255, 252, 238) : Color.White);

        var dest = new Rect(
            center.X - spriteSize * 0.5f + lungeX,
            center.Y - spriteSize * 0.78f + bob,
            spriteSize,
            spriteSize);

        if (unit.Definition.AnimStripKey != null)
        {
            var frameRegion = _assets.GetPoseFrame(unit.Definition.AnimStripKey, poseFrame, flipX);
            if (frameRegion.HasValue)
            {
                Batch.Draw(frameRegion.Value, dest, tint);
            }
        }
        else
        {
            var tex = _assets.GetCreatureSprite(unit.Definition.SpriteKey, flipX);
            if (tex != null)
            {
                Batch.Draw(new TextureRegion(tex), dest, tint);
            }
        }

        // HoMM3-style crisp Stack Count Plaque (or Colossal Boss HP Plaque)
        string badgeText = unit.IsColossal
            ? $"{unit.TotalHpRemaining}/{unit.MaxTotalHp}"
            : unit.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);

        float badgeW = Math.Max(30f, badgeText.Length * 7.5f + 10f);
        var badgeRect = new Rect(center.X - badgeW * 0.5f, center.Y + 11f, badgeW, 16f);
        var badgeBg = unit.IsColossal
            ? new Color(76, 18, 16, 238)
            : (unit.Side == 0 ? new Color(22, 68, 62, 235) : new Color(118, 28, 28, 235));
        var badgeBorder = isActive ? new Color(255, 224, 120) : new Color(217, 164, 65);

        Batch.FillRect(badgeRect, badgeBg);
        Batch.DrawRect(badgeRect, badgeBorder, 1.3f);
        Batch.DrawString(badgeText, new Vector2(badgeRect.X + 5, badgeRect.Y + 4), new Color(248, 240, 222), 1f);
    }

    private string BuildHoverHint(HexCoord hex)
    {
        if (_engine == null || !hex.IsInBounds()) return "";
        var active = _engine.ActiveUnit;
        var unit = _engine.GetUnitAt(hex);
        if (unit != null && active != null && unit.Side == 1 && active.Side == 0)
        {
            bool canShoot = _engine.CanShoot(active) && active.DistanceTo(unit) > 1;
            var prev = _engine.PreviewAttack(active, unit, canShoot);
            string retal = prev.WillRetaliate
                ? (Language == GameLanguage.English ? "Retaliation: Yes" : "Serangan Balik: Ya")
                : (Language == GameLanguage.English ? "No Retaliation" : "Tanpa Balas");
            string mode = canShoot
                ? (Language == GameLanguage.English ? "Shoot" : "Tembak")
                : (Language == GameLanguage.English ? "Attack" : "Serang");
            return $"{mode} {unit.Definition.Name.Get(Language)} ({unit.Count}) | {prev.MinDamage}-{prev.MaxDamage} dmg (~{prev.MinKills}-{prev.MaxKills}) | {retal}";
        }
        if (unit != null)
        {
            return $"{unit.Definition.Name.Get(Language)} x{unit.Count} | HP {unit.CurrentUnitHp}/{unit.Definition.MaxHp} | SPD {unit.EffectiveSpeed}";
        }
        if (_reachableHexes.Contains(hex))
            return Language == GameLanguage.English ? $"Move to {hex}" : $"Bergerak ke {hex}";
        return "";
    }

    private static Vector2 HexCenter(HexCoord hex)
    {
        float x = GridOriginX + hex.Col * HexWidth + ((hex.Row & 1) != 0 ? HexWidth * 0.5f : 0f);
        float y = GridOriginY + hex.Row * HexVertStep;
        return new Vector2(x, y);
    }

    private static HexCoord PixelToHex(Vector2 pt)
    {
        int bestCol = -1, bestRow = -1;
        float bestDistSq = HexRadius * HexRadius * 1.15f;
        for (int r = 0; r < HexBattleEngine.Rows; r++)
        {
            for (int c = 0; c < HexBattleEngine.Cols; c++)
            {
                var center = HexCenter(new HexCoord(c, r));
                float dSq = Vector2.DistanceSquared(pt, center);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestCol = c;
                    bestRow = r;
                }
            }
        }
        return new HexCoord(bestCol, bestRow);
    }

    private void FillHex(Vector2 center, float radius, Color color)
    {
        Span<Vector2> pts = stackalloc Vector2[6];
        for (int i = 0; i < 6; i++)
        {
            float ang = MathF.PI / 180f * (60f * i - 30f);
            pts[i] = new Vector2(center.X + radius * MathF.Cos(ang), center.Y + radius * MathF.Sin(ang));
        }
        for (int i = 0; i < 6; i++)
        {
            Batch.FillTriangle(center, pts[i], pts[(i + 1) % 6], color);
        }
    }

    private void DrawHexOutline(Vector2 center, float radius, Color color, float thickness)
    {
        Span<Vector2> pts = stackalloc Vector2[6];
        for (int i = 0; i < 6; i++)
        {
            float ang = MathF.PI / 180f * (60f * i - 30f);
            pts[i] = new Vector2(center.X + radius * MathF.Cos(ang), center.Y + radius * MathF.Sin(ang));
        }
        for (int i = 0; i < 6; i++)
        {
            Batch.DrawLine(pts[i], pts[(i + 1) % 6], color, thickness);
        }
    }

    private enum UnitPose : byte { Idle, Attack, RoarOrCast }

    private sealed class UnitAnimState
    {
        public UnitPose Pose;
        public float ActionTimer;
        public float ActionDuration;
        public float HitFlash;
    }

    private struct FloatingPopup(string text, Vector2 pos, Color color, float lifetime)
    {
        public string Text = text;
        public Vector2 Pos = pos;
        public Color Color = color;
        public float Lifetime = lifetime;
        public float Age;
    }

    private struct ProjectileFx(Vector2 from, Vector2 to, Color color)
    {
        public Vector2 From = from;
        public Vector2 To = to;
        public Color Color = color;
        public float Progress;
    }
}
