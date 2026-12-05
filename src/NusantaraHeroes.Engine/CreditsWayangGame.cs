using System.Numerics;
using Blitz.Net;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Mathematics;
using Blitz.Net.Particles;

namespace NusantaraHeroes.Engine;

/// <summary>
/// Atmospheric Wayang Kulit shadow-theater backdrop for the Scrolling Credits screen:
/// warm flickering Blencong oil-lamp light cone, gilded Gunungan &amp; Surya Majapahit emblems,
/// and rising golden incense embers.
/// </summary>
public sealed class CreditsWayangGame : Game
{
    private readonly AssetBank _assets;
    private readonly LightingSystem _lighting = new();
    private readonly ParticleSystem2D _embers;
    private readonly PointLight2D _blencongLight;
    private Texture2D? _gunungan;
    private Texture2D? _surya;
    private float _elapsed;

    public CreditsWayangGame(AssetBank assets)
        : base(new GameSettings
        {
            Title = "Nusantara Heroes Credits Stage",
            Width = 960,
            Height = 600,
            ClearColor = new Color(16, 12, 10)
        })
    {
        _assets = assets;
        _lighting.Ambient = new Color(75, 58, 42);
        _lighting.Downscale = 2;

        _blencongLight = new PointLight2D
        {
            Position = new Vector2(480, 120),
            Radius = 560f,
            Color = new Color(255, 198, 108),
            Intensity = 1.35f,
            CastShadows = false
        };
        _lighting.Lights.Add(_blencongLight);

        var pSettings = new ParticleEmitterSettings
        {
            Rate = 24f,
            Shape = EmitterShape.Line,
            ShapeSize = new Vector2(820, 4),
            Direction = -MathF.PI / 2f,
            Spread = 0.35f,
            Speed = new Vector2(18, 44),
            Lifetime = new Vector2(2.6f, 5.4f),
            StartSize = new Vector2(2f, 4.5f),
            EndSize = new Vector2(0.5f, 1f),
            StartColor = new Color(255, 214, 120, 215),
            StartColorAlt = new Color(240, 142, 68, 185),
            EndColor = new Color(255, 170, 60, 0),
            Blend = BlendMode.Additive,
            WorldSpace = true
        };
        _embers = new ParticleSystem2D(pSettings, capacity: 400, seed: 888)
        {
            Position = new Vector2(480, 605)
        };
    }

    protected override void Initialize()
    {
        _gunungan = _assets.GetIcon("gunungan_wayang");
        _surya = _assets.GetIcon("surya_majapahit");
        for (int i = 0; i < 60; i++) _embers.Simulate(0.05f);
    }

    protected override void Update(in GameTime time)
    {
        _elapsed += time.Delta;
        _blencongLight.Intensity = 1.25f + 0.16f * MathF.Sin(_elapsed * 3.1f) + 0.08f * MathF.Sin(_elapsed * 7.3f);
        _embers.Simulate(time.Delta);
    }

    protected override void Draw(in GameTime time)
    {
        Framebuffer.Clear(Settings.ClearColor);

        Batch.Begin(Framebuffer);

        // Warm backlit Wayang kelir cloth screen glow
        Batch.FillRect(new Rect(70, 28, Width - 140, Height - 56), new Color(46, 34, 24));
        Batch.DrawRect(new Rect(70, 28, Width - 140, Height - 56), new Color(217, 164, 65, 180), 2.5f);
        Batch.DrawRect(new Rect(78, 36, Width - 156, Height - 72), new Color(152, 112, 48, 120), 1.2f);

        // Twin flanking Gunungan Wayang emblems
        if (_gunungan != null)
        {
            float sway = MathF.Sin(_elapsed * 1.1f) * 6f;
            Batch.Draw(new TextureRegion(_gunungan), new Rect(88, 220 + sway, 145, 210), new Color(245, 210, 140, 210));
            Batch.Draw(new TextureRegion(_gunungan), new Rect(Width - 233, 220 - sway, 145, 210), new Color(245, 210, 140, 210));
        }

        // Subtle Surya Majapahit halo behind upper stage
        if (_surya != null)
        {
            Batch.Draw(new TextureRegion(_surya), new Rect(Width * 0.5f - 88, 48, 176, 176), new Color(245, 198, 98, 70));
        }

        _embers.Draw(Batch);
        Batch.End();

        Camera.Position = new Vector2(Width * 0.5f, Height * 0.5f);
        _lighting.Apply(Framebuffer, Camera);
    }
}
