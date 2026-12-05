using System.Numerics;
using Blitz.Net;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Mathematics;
using Blitz.Net.Particles;

namespace NusantaraHeroes.Engine;

/// <summary>
/// Live Blitz.Net diorama rendered behind the Title Screen:
/// panoramic Nusantara key art with gentle camera sway, 2D volcanic/golden torchlight,
/// and rising gilded Wayang Kulit embers.
/// </summary>
public sealed class TitleDioramaGame : Game
{
    private readonly AssetBank _assets;
    private readonly LightingSystem _lighting = new();
    private readonly ParticleSystem2D _embers;
    private readonly PointLight2D _garudaGlow;
    private readonly PointLight2D _eclipseGlow;
    private Texture2D? _keyArt;
    private float _elapsed;

    public TitleDioramaGame(AssetBank assets)
        : base(new GameSettings
        {
            Title = "Nusantara Heroes Title Diorama",
            Width = 960,
            Height = 540,
            ClearColor = new Color(18, 15, 13)
        })
    {
        _assets = assets;
        _lighting.Ambient = new Color(210, 195, 178);
        _lighting.Downscale = 2;

        _garudaGlow = new PointLight2D
        {
            Position = new Vector2(490, 165),
            Radius = 310f,
            Color = new Color(255, 205, 115),
            Intensity = 0.85f,
            CastShadows = false
        };
        _eclipseGlow = new PointLight2D
        {
            Position = new Vector2(780, 130),
            Radius = 240f,
            Color = new Color(240, 82, 52),
            Intensity = 0.7f,
            CastShadows = false
        };
        _lighting.Lights.Add(_garudaGlow);
        _lighting.Lights.Add(_eclipseGlow);

        var pSettings = new ParticleEmitterSettings
        {
            Rate = 28f,
            Shape = EmitterShape.Line,
            ShapeSize = new Vector2(960, 4),
            Direction = -MathF.PI / 2f,
            Spread = 0.45f,
            Speed = new Vector2(14, 38),
            Lifetime = new Vector2(2.4f, 5.2f),
            StartSize = new Vector2(2.2f, 4.5f),
            EndSize = new Vector2(0.5f, 1.0f),
            StartColor = new Color(255, 212, 118, 220),
            StartColorAlt = new Color(245, 132, 66, 200),
            EndColor = new Color(255, 180, 70, 0),
            Blend = BlendMode.Additive,
            WorldSpace = true
        };
        _embers = new ParticleSystem2D(pSettings, capacity: 512, seed: 2026)
        {
            Position = new Vector2(480, 545)
        };
    }

    protected override void Initialize()
    {
        _keyArt = _assets.GetTexture("assets/art/title_key_art.png");
        // Pre-warm embers so frame 1 already has atmospheric golden sparks!
        for (int i = 0; i < 60; i++) _embers.Simulate(0.05f);
    }

    protected override void Update(in GameTime time)
    {
        float dt = time.Delta;
        _elapsed += dt;
        _garudaGlow.Intensity = 0.72f + 0.18f * MathF.Sin(_elapsed * 1.9f);
        _eclipseGlow.Intensity = 0.55f + 0.22f * MathF.Sin(_elapsed * 1.3f + 1.2f);
        _embers.Simulate(dt);
    }

    protected override void Draw(in GameTime time)
    {
        Framebuffer.Clear(Settings.ClearColor);

        Batch.Begin(Framebuffer);
        if (_keyArt != null)
        {
            float swayX = MathF.Sin(_elapsed * 0.25f) * 14f;
            float swayY = MathF.Cos(_elapsed * 0.20f) * 8f;
            var dest = new Rect(-20 + swayX, -42 + swayY, Width + 44, Height + 92);
            Batch.Draw(new TextureRegion(_keyArt), dest, Color.White);
        }

        // Subtle left teak vignette gradient bands so asymmetric title menu reads effortlessly
        for (int i = 0; i < 16; i++)
        {
            float t = 1f - i / 16f;
            byte a = (byte)(t * t * 195);
            Batch.FillRect(new Rect(i * 34, 0, 35, Height), new Color((byte)16, (byte)13, (byte)11, a));
        }

        _embers.Draw(Batch);
        Batch.End();

        Camera.Position = new Vector2(Width * 0.5f, Height * 0.5f);
        _lighting.Apply(Framebuffer, Camera);
    }
}
