using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using NusantaraHeroes.Core.Model;
using NusantaraHeroes.Core.Systems;

namespace NusantaraHeroes.Desktop.Controls;

/// <summary>
/// Interactive Nusantara Archipelago minimap displaying terrain, Fog of War,
/// Towns, Pusaka Obelisks, Mount Merapi Boss Lair, and Hero locations.
/// </summary>
public sealed class ArchipelagoMinimapControl : Control
{
    private static readonly IBrush FogBrush = new SolidColorBrush(Color.Parse("#110E0C"));
    private static readonly IBrush OceanBrush = new SolidColorBrush(Color.Parse("#113E59"));
    private static readonly IBrush ShallowBrush = new SolidColorBrush(Color.Parse("#237474"));
    private static readonly IBrush SandBrush = new SolidColorBrush(Color.Parse("#C5AC78"));
    private static readonly IBrush GrassBrush = new SolidColorBrush(Color.Parse("#407943"));
    private static readonly IBrush RiceBrush = new SolidColorBrush(Color.Parse("#5F8B3E"));
    private static readonly IBrush JungleBrush = new SolidColorBrush(Color.Parse("#235432"));
    private static readonly IBrush RockBrush = new SolidColorBrush(Color.Parse("#58524D"));
    private static readonly IBrush VolcanoBrush = new SolidColorBrush(Color.Parse("#4B312E"));
    private static readonly IBrush SacredBrush = new SolidColorBrush(Color.Parse("#747E52"));
    private static readonly IBrush SwampBrush = new SolidColorBrush(Color.Parse("#355546"));
    private static readonly IBrush GoldPin = new SolidColorBrush(Color.Parse("#F5CE72"));
    private static readonly IBrush JadePin = new SolidColorBrush(Color.Parse("#5CE6C8"));
    private static readonly IBrush RedPin = new SolidColorBrush(Color.Parse("#E84B3C"));
    private static readonly IPen FramePen = new Pen(new SolidColorBrush(Color.Parse("#D9A441")), 1.5);

    public GameController? Controller { get; set; }
    public event Action<TileCoord>? TileClicked;

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var rect = new Rect(0, 0, Bounds.Width, Bounds.Height);
        context.FillRectangle(FogBrush, rect);
        if (Controller == null) return;

        var map = Controller.Map;
        double cw = Bounds.Width / map.Width;
        double ch = Bounds.Height / map.Height;

        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                if (map.GetFog(x, y) == 0) continue;
                ref readonly var tile = ref map.TileAt(x, y);
                var brush = tile.Terrain switch
                {
                    TerrainType.DeepOcean => OceanBrush,
                    TerrainType.ShallowSea => ShallowBrush,
                    TerrainType.CoastalSand => SandBrush,
                    TerrainType.EmeraldGrass => GrassBrush,
                    TerrainType.RiceTerrace => RiceBrush,
                    TerrainType.JungleForest => JungleBrush,
                    TerrainType.HighlandRock => RockBrush,
                    TerrainType.VolcanicAsh => VolcanoBrush,
                    TerrainType.SacredGround => SacredBrush,
                    TerrainType.Swamp => SwampBrush,
                    _ => GrassBrush
                };

                var cell = new Rect(x * cw, y * ch, cw + 0.6, ch + 0.6);
                context.FillRectangle(brush, cell);

                if (tile.Object != null)
                {
                    if (tile.Object.Kind == MapObjectKind.Town)
                        context.FillRectangle(tile.Object.OwnerPlayerId == 0 ? GoldPin : RedPin, new Rect(x * cw - 1, y * ch - 1, cw + 3, ch + 3));
                    else if (tile.Object.Kind == MapObjectKind.PusakaObelisk)
                        context.FillRectangle(GoldPin, new Rect(x * cw, y * ch, cw + 1.5, ch + 1.5));
                    else if (tile.Object.Kind == MapObjectKind.ColossalBossLair)
                        context.FillRectangle(RedPin, new Rect(x * cw - 1.5, y * ch - 1.5, cw + 3.5, ch + 3.5));
                }
            }
        }

        // Hero markers
        foreach (var h in Controller.Heroes)
        {
            if (h.OwnerPlayerId != 0 && map.GetFog(h.Position.X, h.Position.Y) == 0) continue;
            var center = new Point((h.Position.X + 0.5) * cw, (h.Position.Y + 0.5) * ch);
            context.DrawEllipse(h.OwnerPlayerId == 0 ? JadePin : RedPin, null, center, 4, 4);
        }

        context.DrawRectangle(null, FramePen, rect.Deflate(0.75));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (Controller == null || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var pos = e.GetPosition(this);
        int x = Math.Clamp((int)(pos.X / Bounds.Width * Controller.Map.Width), 0, Controller.Map.Width - 1);
        int y = Math.Clamp((int)(pos.Y / Bounds.Height * Controller.Map.Height), 0, Controller.Map.Height - 1);
        TileClicked?.Invoke(new TileCoord(x, y));
    }
}
