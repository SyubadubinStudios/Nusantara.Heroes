using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using NusantaraHeroes.Audio;
using NusantaraHeroes.Core.Combat;
using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;
using NusantaraHeroes.Core.Systems;
using NusantaraHeroes.Engine;

namespace NusantaraHeroes.Desktop;

public sealed partial class MainWindow : Window, IDisposable
{
    private readonly AssetBank _engineAssets;
    private readonly UiAssetCache _uiAssets;
    private readonly GamelanAudioEngine _audio;
    private readonly GameController _controller;

    private readonly TitleDioramaGame _titleGame;
    private readonly AdventureMapGame _adventureGame;
    private readonly HexBattleGame _battleGame;
    private readonly CreditsWayangGame _creditsGame;

    private readonly DispatcherTimer _creditsTimer;
    private readonly TranslateTransform _creditsScrollTransform = new(0, 520);
    private double _creditsScrollY = 560;
    private bool _returnCodexToAdventure;

    private GameLanguage _lang = GameLanguage.Indonesian;
    private ExpansionId _setupExpansion = ExpansionId.RiseOfMajapahit;
    private FactionId _setupFaction = FactionId.Majapahit;
    private string _setupHeroId = "gajah_mada";

    private readonly string? _screenshotDir;
    private static readonly string SavePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SyubadubinStudios", "NusantaraHeroes", "expedition_save.json");

    public MainWindow() : this(null) { }

    public MainWindow(string? screenshotOutputDir)
    {
        _screenshotDir = screenshotOutputDir;
        InitializeComponent();

        _engineAssets = new AssetBank();
        _uiAssets = new UiAssetCache(_engineAssets.RootDirectory);
        _audio = new GamelanAudioEngine(headlessSilent: !string.IsNullOrEmpty(screenshotOutputDir));
        _controller = new GameController();

        _titleGame = new TitleDioramaGame(_engineAssets);
        _adventureGame = new AdventureMapGame(_controller, _engineAssets, _audio);
        _battleGame = new HexBattleGame(_engineAssets, _audio);
        _creditsGame = new CreditsWayangGame(_engineAssets);

        TitleBlitzView.Game = _titleGame;
        AdventureBlitzView.Game = _adventureGame;
        BattleBlitzView.Game = _battleGame;
        CreditsBlitzView.Game = _creditsGame;

        TitleGununganImg.Source = _uiAssets.GetIcon("gunungan_wayang");
        SuryaMedallionImg.Source = _uiAssets.GetIcon("surya_majapahit");
        CreditsScrollStack.RenderTransform = _creditsScrollTransform;

        MinimapControl.Controller = _controller;
        MinimapControl.TileClicked += coord => _adventureGame.FocusOnTile(coord);

        // Wire simulation & engine events
        _adventureGame.TileHovered += (_, desc) => Dispatcher.UIThread.Post(() => MapHoverText.Text = desc);
        _adventureGame.TownDoubleClicked += town => Dispatcher.UIThread.Post(() => OpenTownScreen(town));

        _battleGame.HoverStatusChanged += hint => Dispatcher.UIThread.Post(() => BattleHoverPreviewText.Text = hint);
        _battleGame.BattleStateUpdated += () => Dispatcher.UIThread.Post(RefreshBattleHud);

        _controller.StateChanged += () => Dispatcher.UIThread.Post(RefreshAdventureHud);
        _controller.BattleStarted += ctx => Dispatcher.UIThread.Post(() => OpenBattleScreen(ctx));
        _controller.MythologicalEventTriggered += evt => Dispatcher.UIThread.Post(() => ShowMythologicalEventModal(evt));
        _controller.NotificationRaised += msg => Dispatcher.UIThread.Post(() =>
        {
            ChronicleLatestText.Text = msg.Get(_lang);
        });

        _creditsTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnCreditsTick);

        Closed += (_, _) => Dispose();

        ApplyLocalizedStaticLabels();
        ShowScreen(ActiveScreen.Title);
        _audio.SetMood(MusicMood.ArchipelagoTitle);

        if (!string.IsNullOrEmpty(_screenshotDir))
        {
            Opened += async (_, _) => await RunAutomatedScreenshotCaptureAsync(_screenshotDir);
        }
    }

    private enum ActiveScreen : byte { Title, Setup, Adventure, Town, Battle, Codex, Credits }

    private void ShowScreen(ActiveScreen screen)
    {
        TitleView.IsVisible = screen == ActiveScreen.Title;
        SetupView.IsVisible = screen == ActiveScreen.Setup;
        AdventureView.IsVisible = screen == ActiveScreen.Adventure;
        TownView.IsVisible = screen == ActiveScreen.Town;
        BattleView.IsVisible = screen == ActiveScreen.Battle;
        CodexView.IsVisible = screen == ActiveScreen.Codex;
        CreditsView.IsVisible = screen == ActiveScreen.Credits;

        // Pause inactive BlitzViews so CPU & battery stay whisper-quiet!
        TitleBlitzView.IsRunning = screen == ActiveScreen.Title;
        AdventureBlitzView.IsRunning = screen == ActiveScreen.Adventure;
        BattleBlitzView.IsRunning = screen == ActiveScreen.Battle;
        CreditsBlitzView.IsRunning = screen == ActiveScreen.Credits;

        if (screen == ActiveScreen.Credits)
        {
            BuildCreditsContent();
            _creditsScrollY = 520;
            _creditsScrollTransform.Y = _creditsScrollY;
            _creditsTimer.Start();
        }
        else
        {
            _creditsTimer.Stop();
        }
    }

    private void ApplyLocalizedStaticLabels()
    {
        _adventureGame.Language = _lang;
        _battleGame.Language = _lang;

        TitleTaglineText.Text = UiText.Get("app.tagline", _lang);
        TitleCreditText.Text = UiText.Get("app.credit_short", _lang);

        BtnNewCampaign.Content = $"⚔  {UiText.Get("menu.new_campaign", _lang)}";
        BtnQuickSkirmish.Content = $"🛡  {UiText.Get("menu.quick_skirmish", _lang)}";
        BtnColossalBoss.Content = $"🔥  {UiText.Get("menu.colossal_boss", _lang)}";
        BtnContinue.Content = $"📜  {UiText.Get("menu.continue", _lang)}";
        BtnContinue.IsEnabled = File.Exists(SavePath);
        BtnCodex.Content = $"📖  {UiText.Get("menu.encyclopedia", _lang)}";
        BtnCredits.Content = $"🎭  {UiText.Get("menu.credits", _lang)}";
        BtnExit.Content = $"✕  {UiText.Get("menu.exit", _lang)}";

        string langLabel = _lang == GameLanguage.Indonesian ? "🌐 Bahasa: ID" : "🌐 Language: EN";
        string audioLabel = _audio.IsMuted ? "🔇 Audio: OFF" : "🎵 Gamelan: ON";
        BtnTitleLang.Content = langLabel;
        BtnTitleAudio.Content = audioLabel;
        BtnHudLang.Content = _lang == GameLanguage.Indonesian ? "ID" : "EN";
        BtnHudAudio.Content = _audio.IsMuted ? "🔇" : "🎵";

        SetupTitleText.Text = UiText.Get("menu.new_campaign", _lang);
        SetupSubText.Text = UiText.Get("app.subtitle", _lang);
        BtnSetupBack.Content = UiText.Get("menu.back", _lang);
        LblChooseExpansion.Text = UiText.Get("setup.choose_expansion", _lang);
        LblChooseFaction.Text = UiText.Get("setup.choose_faction", _lang);
        LblChooseHero.Text = UiText.Get("setup.choose_hero", _lang);
        BtnLaunchExpedition.Content = $"⛵  {UiText.Get("menu.start_game", _lang)}";

        BtnHudDecree.Content = $"👑 {UiText.Get("hud.decree", _lang)}";
        BtnHudDynasty.Content = $"🏛 {UiText.Get("hud.dynasty", _lang)}";
        BtnHudPusaka.Content = $"✨ {UiText.Get("hud.pusaka", _lang)}";
        BtnHudSave.Content = $"💾 {UiText.Get("hud.save", _lang)}";
        BtnHudMenu.Content = UiText.Get("hud.menu", _lang);
        BtnEnterTown.Content = $"🏯 {UiText.Get("hud.town", _lang)}";
        BtnFocusBoss.Content = _lang == GameLanguage.Indonesian ? "🌋 Pantau Merapi (Boss)" : "🌋 Locate Merapi (Boss)";
        BtnOpenCodexFromMap.Content = _lang == GameLanguage.Indonesian ? "📖 Lontar Nusantara" : "📖 Nusantara Codex";
        LblArmyStrip.Text = UiText.Get("town.garrison", _lang);
        EndTurnShortLabel.Text = _lang == GameLanguage.Indonesian ? "AKHIRI" : "END";

        BtnCloseTown.Content = UiText.Get("town.close", _lang);
        LblTownBuildings.Text = UiText.Get("town.buildings", _lang);
        LblTownCreatures.Text = UiText.Get("town.creatures", _lang);

        BtnBattleCast.Content = $"✨ {UiText.Get("battle.cast", _lang)}";
        BtnBattleWait.Content = $"⏳ {UiText.Get("battle.wait", _lang)}";
        BtnBattleDefend.Content = $"🛡 {UiText.Get("battle.defend", _lang)}";
        BtnBattleAuto.Content = $"⚙ {UiText.Get("battle.auto", _lang)}";
        BtnBattleRetreat.Content = $"🏳 {UiText.Get("battle.retreat", _lang)}";
        BtnBattleContinue.Content = UiText.Get("battle.continue", _lang);
        SpellDrawerTitle.Text = UiText.Get("hud.spells", _lang);

        CodexTitleText.Text = UiText.Get("menu.encyclopedia", _lang);
        CodexSubtitleText.Text = UiText.Get("app.credit_short", _lang);
        BtnCodexBack.Content = UiText.Get("menu.back", _lang);
        BtnCodexFactions.Content = _lang == GameLanguage.Indonesian ? "7 Faksi & 49 Makhluk" : "7 Factions & 49 Creatures";
        BtnCodexSpells.Content = _lang == GameLanguage.Indonesian ? "4 Mazhab Sihir" : "4 Magic Schools";
        BtnCodexPusaka.Content = _lang == GameLanguage.Indonesian ? "Tujuh Pusaka Langit" : "Seven Sky Relics";
        BtnCodexHeroes.Content = _lang == GameLanguage.Indonesian ? "4 Kelas Pahlawan" : "4 Hero Classes";

        BtnCreditsReplay.Content = UiText.Get("credits.replay", _lang);
        BtnCreditsBack.Content = UiText.Get("credits.back", _lang);
    }

    // ==================== NAVIGATION HANDLERS ====================

    private void OnToggleLanguageClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        _lang = _lang == GameLanguage.Indonesian ? GameLanguage.English : GameLanguage.Indonesian;
        ApplyLocalizedStaticLabels();
        if (SetupView.IsVisible) RefreshSetupScreen();
        if (AdventureView.IsVisible) RefreshAdventureHud();
        if (TownView.IsVisible && _controller.SelectedTown is { } t) RefreshTownScreen(t);
        if (BattleView.IsVisible) RefreshBattleHud();
        if (CreditsView.IsVisible) BuildCreditsContent();
    }

    private void OnToggleMuteClick(object? sender, RoutedEventArgs e)
    {
        _audio.IsMuted = !_audio.IsMuted;
        ApplyLocalizedStaticLabels();
    }

    private void OnOpenSetupClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        RefreshSetupScreen();
        ShowScreen(ActiveScreen.Setup);
    }

    private void OnLaunchExpeditionClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.GongTurnEnd, 0.7f);
        _controller.StartNewExpedition(_setupExpansion, _setupFaction, _setupHeroId);
        _adventureGame.FocusOnHero();
        RefreshAdventureHud();
        ShowScreen(ActiveScreen.Adventure);
        _audio.SetMood(MusicMood.KeratonExploration);
    }

    private void OnQuickSkirmishClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.GongTurnEnd, 0.7f);
        _controller.StartQuickTacticalSkirmish(FactionId.Majapahit);
    }

    private void OnQuickBossClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.BossRoar, 0.7f);
        _controller.StartQuickColossalBossEncounter(FactionId.Majapahit, "gajah_mada");
    }

    private void OnContinueClick(object? sender, RoutedEventArgs e)
    {
        if (!SaveGameSerializer.LoadFromFile(_controller, SavePath)) return;
        _audio.PlaySfx(GameSfx.GongTurnEnd, 0.65f);
        _adventureGame.FocusOnHero();
        RefreshAdventureHud();
        ShowScreen(ActiveScreen.Adventure);
        _audio.SetMood(MusicMood.KeratonExploration);
    }

    private void OnSaveGameClick(object? sender, RoutedEventArgs e)
    {
        SaveGameSerializer.SaveToFile(_controller, SavePath);
        _audio.PlaySfx(GameSfx.GoldClink, 0.7f);
        ChronicleLatestText.Text = _lang == GameLanguage.Indonesian
            ? "Ekspedisi berhasil disimpan ke memori lokal!"
            : "Expedition saved successfully!";
        BtnContinue.IsEnabled = true;
    }

    private void OnOpenCodexClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        _returnCodexToAdventure = AdventureView.IsVisible;
        PopulateCodexFactions();
        ShowScreen(ActiveScreen.Codex);
    }

    private void OnCloseCodexClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        ShowScreen(_returnCodexToAdventure ? ActiveScreen.Adventure : ActiveScreen.Title);
    }

    private void OnOpenCreditsClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.GongTurnEnd, 0.65f);
        ShowScreen(ActiveScreen.Credits);
        _audio.SetMood(MusicMood.ArchipelagoTitle);
    }

    private void OnBackToTitleClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        ModalOverlay.IsVisible = false;
        ShowScreen(ActiveScreen.Title);
        _audio.SetMood(MusicMood.ArchipelagoTitle);
    }

    private void OnExitClick(object? sender, RoutedEventArgs e) => Close();

    public void Dispose()
    {
        _creditsTimer.Stop();
        _titleGame.Dispose();
        _adventureGame.Dispose();
        _battleGame.Dispose();
        _creditsGame.Dispose();
        _audio.Dispose();
    }

    private void OnEndTurnClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.GongTurnEnd, 0.75f);
        _controller.EndTurn();
        RefreshAdventureHud();
    }

    private void OnEnterTownClick(object? sender, RoutedEventArgs e)
    {
        if (_controller.SelectedTown is { } town)
        {
            _audio.PlaySfx(GameSfx.UiClick);
            OpenTownScreen(town);
        }
    }

    private void OnCloseTownClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        RefreshAdventureHud();
        ShowScreen(ActiveScreen.Adventure);
    }

    private void OnFocusBossClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        _adventureGame.FocusOnTile(_controller.BossCoord);
    }

    // ==================== BATTLE CONTROLS ====================

    private void OpenBattleScreen(BattleContext ctx)
    {
        _battleGame.AttachBattle(ctx.Engine);
        BattleOutcomeOverlay.IsVisible = false;
        BattleSpellDrawer.IsVisible = false;
        RefreshBattleHud();
        ShowScreen(ActiveScreen.Battle);
        _audio.SetMood(ctx.Engine.IsColossalBossBattle ? MusicMood.ColossalBoss : MusicMood.TacticalBattle);
    }

    private void OnOpenSpellDrawerClick(object? sender, RoutedEventArgs e)
    {
        if (_battleGame.Engine == null) return;
        _audio.PlaySfx(GameSfx.UiClick);
        PopulateBattleSpellDrawer();
        BattleSpellDrawer.IsVisible = !BattleSpellDrawer.IsVisible;
    }

    private void OnCloseSpellDrawerClick(object? sender, RoutedEventArgs e) => BattleSpellDrawer.IsVisible = false;

    private void OnBattleWaitClick(object? sender, RoutedEventArgs e)
    {
        if (_battleGame.Engine?.WaitActiveUnit() == true)
        {
            _audio.PlaySfx(GameSfx.UiClick);
            _battleGame.RefreshReachable();
            RefreshBattleHud();
        }
    }

    private void OnBattleDefendClick(object? sender, RoutedEventArgs e)
    {
        if (_battleGame.Engine?.DefendActiveUnit() == true)
        {
            _audio.PlaySfx(GameSfx.UiClick);
            _battleGame.RefreshReachable();
            RefreshBattleHud();
        }
    }

    private void OnBattleAutoClick(object? sender, RoutedEventArgs e)
    {
        _battleGame.AutoCombatEnabled = !_battleGame.AutoCombatEnabled;
        _audio.PlaySfx(GameSfx.UiClick);
        BtnBattleAuto.Content = _battleGame.AutoCombatEnabled
            ? (_lang == GameLanguage.Indonesian ? "⏸ Stop Auto" : "⏸ Stop Auto")
            : $"⚙ {UiText.Get("battle.auto", _lang)}";
    }

    private void OnBattleRetreatClick(object? sender, RoutedEventArgs e)
    {
        _battleGame.Engine?.Retreat();
        RefreshBattleHud();
    }

    private void OnBattleContinueClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        _controller.CompleteActiveBattle();
        BattleOutcomeOverlay.IsVisible = false;
        _adventureGame.FocusOnHero();
        RefreshAdventureHud();
        ShowScreen(ActiveScreen.Adventure);
        _audio.SetMood(MusicMood.KeratonExploration);

        if (_controller.VictoryState is GameVictoryState.VictoryBySkyRelics or GameVictoryState.VictoryByBossDefeat)
        {
            ShowVictoryModal();
        }
    }

    private void OnCloseModalClick(object? sender, RoutedEventArgs e) => ModalOverlay.IsVisible = false;

    private void OnCreditsReplayClick(object? sender, RoutedEventArgs e)
    {
        _creditsScrollY = 520;
        _creditsScrollTransform.Y = _creditsScrollY;
    }

    private void OnCreditsTick(object? sender, EventArgs e)
    {
        _creditsScrollY -= 0.95;
        double limit = -(CreditsScrollStack.Bounds.Height + 60);
        if (limit < -100 && _creditsScrollY < limit)
            _creditsScrollY = 540;
        _creditsScrollTransform.Y = _creditsScrollY;
    }
}
