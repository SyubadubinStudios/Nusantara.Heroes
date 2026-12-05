using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using NusantaraHeroes.Audio;
using NusantaraHeroes.Core.Combat;
using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;
using NusantaraHeroes.Core.Systems;

namespace NusantaraHeroes.Desktop;

public partial class MainWindow
{
    // ==================== EXPEDITION SETUP ====================

    private void RefreshSetupScreen()
    {
        SetupExpansionList.Children.Clear();
        foreach (var exp in GameCatalogs.Expansions)
        {
            bool selected = exp.Id == _setupExpansion;
            var btn = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(12, 10),
                Background = Solid(selected ? "#3D2B18" : "#221B15"),
                BorderBrush = Solid(selected ? "#F2C97D" : "#55412C"),
                BorderThickness = new Thickness(selected ? 2 : 1),
                Content = new StackPanel
                {
                    Spacing = 3,
                    Children =
                    {
                        new TextBlock { Text = exp.Name.Get(_lang), FontWeight = FontWeight.Bold, FontSize = 14, Foreground = Solid("#F4CC7F") },
                        new TextBlock { Text = exp.Subtitle.Get(_lang), FontSize = 11.5, Foreground = Solid("#5BE0C8") },
                        new TextBlock { Text = exp.StoryIntro.Get(_lang), FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#C9B99F") }
                    }
                }
            };
            var captured = exp;
            btn.Click += (_, _) =>
            {
                _audio.PlaySfx(GameSfx.UiClick);
                _setupExpansion = captured.Id;
                _setupFaction = captured.RecommendedFaction;
                _setupHeroId = captured.RecommendedHeroId;
                RefreshSetupScreen();
            };
            SetupExpansionList.Children.Add(btn);
        }

        SetupFactionList.Children.Clear();
        foreach (var f in FactionCatalog.Factions)
        {
            bool selected = f.Id == _setupFaction;
            var swatch = Color.FromRgb((byte)(f.PrimaryColorRgb >> 16), (byte)((f.PrimaryColorRgb >> 8) & 0xFF), (byte)(f.PrimaryColorRgb & 0xFF));
            var btn = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 8),
                Background = Solid(selected ? "#3B2918" : "#221B15"),
                BorderBrush = selected ? new SolidColorBrush(swatch) : Solid("#523F2B"),
                BorderThickness = new Thickness(selected ? 2 : 1),
                Content = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("10,*"),
                    ColumnSpacing = 10,
                    Children =
                    {
                        new Border { Background = new SolidColorBrush(swatch), CornerRadius = new CornerRadius(2), Width = 6, VerticalAlignment = VerticalAlignment.Stretch },
                        new StackPanel
                        {
                            [Grid.ColumnProperty] = 1,
                            Spacing = 2,
                            Children =
                            {
                                new TextBlock { Text = $"{f.Name.Get(_lang)} — {f.Title.Get(_lang)}", FontWeight = FontWeight.Bold, FontSize = 12.5, Foreground = Solid("#F4CC7F") },
                                new TextBlock { Text = f.Description.Get(_lang), FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#CFC0A8") }
                            }
                        }
                    }
                }
            };
            var captured = f;
            btn.Click += (_, _) =>
            {
                _audio.PlaySfx(GameSfx.UiClick);
                _setupFaction = captured.Id;
                RefreshSetupScreen();
            };
            SetupFactionList.Children.Add(btn);
        }

        // 7-Tier Roster Preview for selected faction
        var facDef = FactionCatalog.GetFaction(_setupFaction);
        SetupFactionRosterTitle.Text = $"{facDef.Name.Get(_lang)} — 7 Tier Roster";
        SetupFactionRosterPreview.Children.Clear();
        foreach (var c in FactionCatalog.GetFactionRoster(_setupFaction))
        {
            SetupFactionRosterPreview.Children.Add(new Border
            {
                Background = Solid("#292119"),
                BorderBrush = Solid("#5E4831"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(7, 3),
                Margin = new Thickness(0, 0, 5, 5),
                Child = new TextBlock { Text = $"T{c.Tier} {c.Name.Get(_lang)}", FontSize = 11, Foreground = Solid("#E8DBC5") }
            });
        }

        // Heroes list
        SetupHeroList.Children.Clear();
        foreach (var h in GameCatalogs.Heroes)
        {
            bool selected = h.Id == _setupHeroId;
            var btn = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 7),
                Background = Solid(selected ? "#3B2918" : "#221B15"),
                BorderBrush = Solid(selected ? "#F2C97D" : "#523F2B"),
                BorderThickness = new Thickness(selected ? 1.8 : 1),
                Content = new StackPanel
                {
                    Spacing = 1,
                    Children =
                    {
                        new TextBlock { Text = $"{h.Name}  [{h.HeroClass}]", FontWeight = FontWeight.Bold, FontSize = 12.5, Foreground = Solid("#F4CC7F") },
                        new TextBlock { Text = h.Title.Get(_lang), FontSize = 11, Foreground = Solid("#A8967E") }
                    }
                }
            };
            var captured = h;
            btn.Click += (_, _) =>
            {
                _audio.PlaySfx(GameSfx.UiClick);
                _setupHeroId = captured.Id;
                RefreshSetupScreen();
            };
            SetupHeroList.Children.Add(btn);
        }

        var chosenHero = GameCatalogs.GetHero(_setupHeroId);
        SetupHeroPortrait.Source = _uiAssets.GetPortrait(chosenHero.PortraitKey);
        SetupHeroName.Text = $"{chosenHero.Name} ({chosenHero.HeroClass})";
        SetupHeroStats.Text = $"ATK {chosenHero.BaseAttack}  DEF {chosenHero.BaseDefense}  SP {chosenHero.BaseSpellPower}  KNW {chosenHero.BaseKnowledge}";
        SetupHeroSpecialty.Text = chosenHero.Specialty.Get(_lang);
        SetupHeroBio.Text = chosenHero.Bio.Get(_lang);

        var chosenExp = GameCatalogs.GetExpansion(_setupExpansion);
        SetupObjectiveSummary.Text = $"{chosenExp.Name.Get(_lang)} — {chosenExp.Objective.Get(_lang)}";
    }

    // ==================== ADVENTURE HUD ====================

    private void RefreshAdventureHud()
    {
        if (_controller.Players.Count == 0) return;

        var r = _controller.HumanPlayer.Resources;
        ResGoldText.Text = $"🪙 {r.Gold:N0}";
        ResWoodText.Text = $"🪵 {r.Wood}";
        ResStoneText.Text = $"🪨 {r.Stone}";
        ResSpiceText.Text = $"🌶 {r.Spice}";
        ResSulfurText.Text = $"🌋 {r.Sulfur}";
        ResCrystalText.Text = $"💎 {r.Crystal}";

        var k = _controller.Kingdom;
        CalendarText.Text = $"B{k.Month} • P{k.Week} • H{k.Day}";
        SeasonBadgeText.Text = k.Season switch
        {
            SeasonPhase.MusimKemarau => _lang == GameLanguage.Indonesian ? "☀ Kemarau" : "☀ Dry",
            SeasonPhase.MusimHujan => _lang == GameLanguage.Indonesian ? "🌧 Musim Hujan" : "🌧 Monsoon",
            SeasonPhase.PurnamaSuci => _lang == GameLanguage.Indonesian ? "🌕 Purnama Suci" : "🌕 Sacred Moon",
            _ => _lang == GameLanguage.Indonesian ? "🌑 Gerhana Kala" : "🌑 Kala Eclipse"
        };
        SkyRelicBadgeText.Text = $"✨ {_controller.HumanPlayer.CollectedSkyRelics.Count}/7  🌑 {k.EclipseThreat}%";

        // Hero switcher buttons
        HeroSelectorTabs.Children.Clear();
        foreach (var h in _controller.Heroes.Where(h => h.OwnerPlayerId == 0))
        {
            bool active = h.Id == _controller.SelectedHeroId;
            var btn = new Button
            {
                Content = h.Name.Split(' ')[0],
                Padding = new Thickness(9, 4),
                FontSize = 11,
                Background = Solid(active ? "#4A331C" : "#241D16"),
                BorderBrush = Solid(active ? "#F4CC7F" : "#5E4831"),
                Foreground = Solid(active ? "#F4CC7F" : "#CFC0A8")
            };
            var captured = h;
            btn.Click += (_, _) =>
            {
                _controller.SelectedHeroId = captured.Id;
                _controller.ClearPlannedPath();
                _adventureGame.FocusOnHero(captured);
                RefreshAdventureHud();
            };
            HeroSelectorTabs.Children.Add(btn);
        }

        if (_controller.SelectedHero is { } hero)
        {
            HudHeroPortrait.Source = _uiAssets.GetPortrait(hero.PortraitKey);
            HudHeroName.Text = hero.Name;
            HudHeroClassLevel.Text = $"{hero.HeroClass}  •  {UiText.Get("hud.level", _lang)} {hero.Level}  (XP {hero.Experience}/{hero.XpForNextLevel})";
            HudHeroPrimaryStats.Text = $"ATK {hero.EffectiveAttack}  DEF {hero.EffectiveDefense}  SP {hero.EffectiveSpellPower}  KNW {hero.EffectiveKnowledge}";
            HudHeroMoveMana.Text = $"{UiText.Get("hud.movement", _lang)} {hero.MovementPoints}/{hero.EffectiveMaxMovement}  •  {UiText.Get("hud.mana", _lang)} {hero.Mana}/{hero.MaxMana}";
            HudMoveBar.Maximum = Math.Max(1, hero.EffectiveMaxMovement);
            HudMoveBar.Value = Math.Clamp(hero.MovementPoints, 0, hero.EffectiveMaxMovement);

            HudArmyStrip.Children.Clear();
            foreach (var stack in hero.Army)
            {
                var def = stack.Definition;
                HudArmyStrip.Children.Add(new Border
                {
                    Width = 80,
                    Margin = new Thickness(0, 0, 6, 6),
                    Padding = new Thickness(5),
                    Background = Solid("#292018"),
                    BorderBrush = Solid(def.Tier >= 6 ? "#D9A441" : "#5A442E"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Child = new StackPanel
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Spacing = 2,
                        Children =
                        {
                            new Image { Source = _uiAssets.GetCreature(def.SpriteKey), Width = 44, Height = 44, Stretch = Stretch.Uniform },
                            new TextBlock { Text = def.Name.Get(_lang), FontSize = 9.5, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Solid("#E6D9C2") },
                            new Border
                            {
                                Background = Solid("#1A423B"),
                                CornerRadius = new CornerRadius(2),
                                Padding = new Thickness(5, 1),
                                HorizontalAlignment = HorizontalAlignment.Center,
                                Child = new TextBlock { Text = $"x{stack.Count}", FontSize = 10.5, FontWeight = FontWeight.Bold, Foreground = Solid("#F4CC7F") }
                            }
                        }
                    }
                });
            }
        }

        if (_controller.Chronicle.Count > 0)
            ChronicleLatestText.Text = _controller.Chronicle[^1].Message.Get(_lang);

        MinimapControl.InvalidateVisual();
    }

    // ==================== TOWN / KERATON SCREEN ====================

    private void OpenTownScreen(Town town)
    {
        RefreshTownScreen(town);
        ShowScreen(ActiveScreen.Town);
    }

    private void RefreshTownScreen(Town town)
    {
        var fac = FactionCatalog.GetFaction(town.Faction);
        TownBackdropImage.Source = _uiAssets.GetArt(fac.TownBackdropAsset);
        TownTitleText.Text = town.Name.Get(_lang);
        TownSubtitleText.Text = $"{fac.Name.Get(_lang)}  •  {fac.Title.Get(_lang)}  •  Prosperity {town.Prosperity}%";
        var inc = town.DailyIncome();
        TownIncomeText.Text = $"{UiText.Get("town.daily_income", _lang)}: +{inc.Gold} Gold  +{inc.Spice} Spice";

        var r = _controller.HumanPlayer.Resources;
        TownResourcesRibbon.Text = $"🪙 {r.Gold:N0}   🪵 {r.Wood}   🪨 {r.Stone}   🌶 {r.Spice}   🌋 {r.Sulfur}   💎 {r.Crystal}   |   {(town.BuiltToday ? (_lang == GameLanguage.Indonesian ? "Sudah membangun hari ini" : "Built today") : (_lang == GameLanguage.Indonesian ? "Siap membangun 1 struktur" : "Ready to construct 1 structure"))}";

        TownBuildingsList.Children.Clear();
        foreach (var b in GameCatalogs.Buildings)
        {
            bool built = town.BuiltBuildings.Contains(b.Id);
            bool canAfford = !built && !town.BuiltToday && r.CanAfford(b.Cost);
            string displayName = b.DwellingTier > 0
                ? $"{b.Name.Get(_lang)} ({FactionCatalog.GetTierCreature(town.Faction, b.DwellingTier).Name.Get(_lang)})"
                : b.Name.Get(_lang);

            var actionBtn = new Button
            {
                Content = built ? $"✓ {UiText.Get("town.built", _lang)}" : UiText.Get("town.build", _lang),
                IsEnabled = canAfford,
                Padding = new Thickness(12, 6),
                Background = Solid(built ? "#1C423B" : (canAfford ? "#46311B" : "#251E18")),
                BorderBrush = Solid(built ? "#4DC9B2" : (canAfford ? "#D9A441" : "#443424")),
                Foreground = Solid(built ? "#A8FFF0" : "#F4CC7F")
            };
            var capturedId = b.Id;
            actionBtn.Click += (_, _) =>
            {
                if (_controller.TryConstructBuilding(town, capturedId))
                {
                    _audio.PlaySfx(GameSfx.GoldClink);
                    RefreshTownScreen(town);
                }
            };

            TownBuildingsList.Children.Add(new Border
            {
                Background = Solid(built ? "#1F2A26" : "#261E18"),
                BorderBrush = Solid(built ? "#3A6E63" : "#55412C"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 8),
                Child = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                    ColumnSpacing = 10,
                    Children =
                    {
                        new StackPanel
                        {
                            Spacing = 2,
                            Children =
                            {
                                new TextBlock { Text = displayName, FontWeight = FontWeight.Bold, FontSize = 12.5, Foreground = Solid("#F4CC7F") },
                                new TextBlock { Text = b.EffectSummary.Get(_lang), FontSize = 11, Foreground = Solid("#CFC0A8") },
                                new TextBlock { Text = FormatCost(b.Cost), FontSize = 10.5, Foreground = Solid("#A8967E") }
                            }
                        },
                        PlaceCol(actionBtn, 1)
                    }
                }
            });
        }

        // 7-Tier Recruitment list
        TownRecruitmentList.Children.Clear();
        var roster = FactionCatalog.GetFactionRoster(town.Faction);
        for (int tier = 1; tier <= 7; tier++)
        {
            var creature = roster[tier - 1];
            int avail = town.AvailableCreaturesByTier.GetValueOrDefault(tier);
            bool dwellingBuilt = town.BuiltBuildings.Contains((TownBuildingId)((int)TownBuildingId.DwellingTier1 + tier - 1));
            bool canRecruit1 = dwellingBuilt && avail > 0 && r.CanAfford(creature.Cost);

            var recruitOne = new Button
            {
                Content = "+1",
                IsEnabled = canRecruit1,
                Padding = new Thickness(10, 5),
                Background = Solid(canRecruit1 ? "#1D4D44" : "#241D18"),
                BorderBrush = Solid(canRecruit1 ? "#4DC9B2" : "#443424"),
                Foreground = Solid("#E6FFF8")
            };
            int capturedTier = tier;
            recruitOne.Click += (_, _) =>
            {
                if (_controller.TryRecruitCreature(town, capturedTier, 1))
                {
                    _audio.PlaySfx(GameSfx.GoldClink);
                    RefreshTownScreen(town);
                }
            };

            var recruitAll = new Button
            {
                Content = $"{UiText.Get("town.recruit", _lang)} ({avail})",
                IsEnabled = canRecruit1,
                Padding = new Thickness(10, 5),
                Background = Solid(canRecruit1 ? "#47311A" : "#241D18"),
                BorderBrush = Solid(canRecruit1 ? "#D9A441" : "#443424"),
                Foreground = Solid("#F4CC7F")
            };
            recruitAll.Click += (_, _) =>
            {
                int maxAffordable = creature.Cost.Gold > 0 ? Math.Min(avail, _controller.HumanPlayer.Resources.Gold / creature.Cost.Gold) : avail;
                if (maxAffordable > 0 && _controller.TryRecruitCreature(town, capturedTier, maxAffordable))
                {
                    _audio.PlaySfx(GameSfx.GoldClink);
                    RefreshTownScreen(town);
                }
            };

            TownRecruitmentList.Children.Add(new Border
            {
                Background = Solid("#261E18"),
                BorderBrush = Solid(dwellingBuilt ? "#705638" : "#3E3022"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 7),
                Child = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("54,*,Auto"),
                    ColumnSpacing = 10,
                    Children =
                    {
                        new Image { Source = _uiAssets.GetCreature(creature.SpriteKey), Width = 48, Height = 48, Stretch = Stretch.Uniform },
                        new StackPanel
                        {
                            [Grid.ColumnProperty] = 1,
                            Spacing = 2,
                            Children =
                            {
                                new TextBlock { Text = $"Tier {tier} • {creature.Name.Get(_lang)}", FontWeight = FontWeight.Bold, FontSize = 13, Foreground = Solid("#F4CC7F") },
                                new TextBlock { Text = $"ATK {creature.Attack}  DEF {creature.Defense}  DMG {creature.MinDamage}-{creature.MaxDamage}  HP {creature.MaxHp}  SPD {creature.Speed}", FontSize = 10.5, Foreground = Solid("#5BE0C8") },
                                new TextBlock { Text = $"{FormatCost(creature.Cost)}  •  {(dwellingBuilt ? $"Tersedia: {avail}" : "Bangun dwelling terlebih dahulu")}", FontSize = 10.5, Foreground = Solid("#C8B89F") }
                            }
                        },
                        new StackPanel
                        {
                            [Grid.ColumnProperty] = 2,
                            Orientation = Orientation.Horizontal,
                            Spacing = 6,
                            VerticalAlignment = VerticalAlignment.Center,
                            Children = { recruitOne, recruitAll }
                        }
                    }
                }
            });
        }
    }

    // ==================== TACTICAL HEX BATTLE HUD ====================

    private void RefreshBattleHud()
    {
        var eng = _battleGame.Engine;
        if (eng == null) return;

        var hero = eng.AttackerHero;
        BattleAttackerPortrait.Source = _uiAssets.GetPortrait(hero.PortraitKey);
        BattleAttackerName.Text = $"{hero.Name} ({hero.HeroClass} Lv.{hero.Level})";
        BattleAttackerStats.Text = $"ATK {hero.EffectiveAttack}  DEF {hero.EffectiveDefense}  SP {hero.EffectiveSpellPower}  |  {UiText.Get("hud.mana", _lang)} {hero.Mana}/{hero.MaxMana}";
        BattleRoundText.Text = $"{UiText.Get("battle.round", _lang)} {eng.Round}";

        if (eng.ColossalBoss is { } boss)
        {
            BattleHeaderTitle.Text = $"⚔ {boss.Definition.Name.Get(_lang)} ⚔";
            BossHpBarContainer.IsVisible = true;
            BossHpBarLabel.Text = $"{UiText.Get("battle.boss_phase", _lang)} {boss.BossPhase}/3  •  HP {boss.TotalHpRemaining:N0} / {boss.MaxTotalHp:N0}";
            BossHpBar.Maximum = boss.MaxTotalHp;
            BossHpBar.Value = boss.TotalHpRemaining;
        }
        else
        {
            BattleHeaderTitle.Text = UiText.Get("battle.title", _lang);
            BossHpBarContainer.IsVisible = false;
        }

        if (eng.CombatLog.Count > 0)
            BattleLogLatestText.Text = eng.CombatLog[^1].Get(_lang);

        // Initiative Order Ribbon
        BattleInitiativeBar.Children.Clear();
        for (int i = 0; i < eng.TurnOrder.Count; i++)
        {
            var u = eng.TurnOrder[i];
            bool isNow = i == 0;
            BattleInitiativeBar.Children.Add(new Border
            {
                Background = Solid(u.Side == 0 ? (isNow ? "#28665B" : "#1C3B36") : (isNow ? "#7A251F" : "#441A18")),
                BorderBrush = Solid(isNow ? "#FFE18B" : "#6D5337"),
                BorderThickness = new Thickness(isNow ? 2 : 1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 4),
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Children =
                    {
                        new Image { Source = _uiAssets.GetCreature(u.Definition.SpriteKey), Width = 28, Height = 28, Stretch = Stretch.Uniform },
                        new StackPanel
                        {
                            VerticalAlignment = VerticalAlignment.Center,
                            Children =
                            {
                                new TextBlock { Text = u.Definition.Name.Get(_lang), FontSize = 10.5, FontWeight = FontWeight.SemiBold, Foreground = Solid("#F5EBD6") },
                                new TextBlock { Text = u.IsColossal ? $"BOSS • SPD {u.EffectiveSpeed}" : $"x{u.Count} • SPD {u.EffectiveSpeed}", FontSize = 9.5, Foreground = Solid("#F4CC7F") }
                            }
                        }
                    }
                }
            });
        }

        // Victory / Defeat banner
        if (eng.Outcome != BattleOutcome.InProgress)
        {
            BattleOutcomeOverlay.IsVisible = true;
            bool won = eng.Outcome == BattleOutcome.AttackerVictory;
            BattleOutcomeTitle.Text = won ? UiText.Get("battle.victory", _lang) : UiText.Get("battle.defeat", _lang);
            BattleOutcomeTitle.Foreground = Solid(won ? "#F4CC7F" : "#E05844");
            BattleOutcomeDetail.Text = won
                ? (_lang == GameLanguage.Indonesian
                    ? $"Pasukan {hero.Name} meraih kemenangan dalam {eng.Round} ronde dan memperoleh +{eng.TotalXpEarned} XP!"
                    : $"{hero.Name}'s army triumphed in {eng.Round} rounds and earned +{eng.TotalXpEarned} XP!")
                : (_lang == GameLanguage.Indonesian
                    ? "Pasukan mundur ke Keraton untuk memulihkan kekuatan."
                    : "Your forces withdraw to the Keraton to regroup.");
            if (won) _audio.PlaySfx(GameSfx.VictoryFanfare, 0.8f);
        }
    }

    private void PopulateBattleSpellDrawer()
    {
        BattleSpellList.Children.Clear();
        var eng = _battleGame.Engine;
        if (eng == null) return;

        foreach (var spellId in eng.AttackerHero.LearnedSpells)
        {
            var sp = GameCatalogs.GetSpell(spellId);
            bool canCast = !eng.SpellCastThisRoundByAttacker && eng.AttackerHero.Mana >= sp.ManaCost;
            var btn = new Button
            {
                Width = 278,
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(10, 8),
                IsEnabled = canCast,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = Solid(canCast ? "#2B2118" : "#1C1713"),
                BorderBrush = Solid(canCast ? "#D9A441" : "#443424"),
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock { Text = $"{sp.Name.Get(_lang)}  ({sp.ManaCost} MP)", FontWeight = FontWeight.Bold, FontSize = 12.5, Foreground = Solid("#F4CC7F") },
                        new TextBlock { Text = $"{sp.School} • Tier {sp.Tier}", FontSize = 10.5, Foreground = Solid("#5BE0C8") },
                        new TextBlock { Text = sp.Description.Get(_lang), FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#D6C8B0") }
                    }
                }
            };

            var captured = sp;
            btn.Click += (_, _) =>
            {
                BattleSpellDrawer.IsVisible = false;
                if (captured.TargetKind is SpellTargetKind.EnemyAll or SpellTargetKind.FriendlyAll or SpellTargetKind.Summon)
                {
                    if (eng.CastSpell(captured.Id))
                    {
                        _audio.PlaySfx(GameSfx.SpellChime);
                        _battleGame.RefreshReachable();
                        RefreshBattleHud();
                    }
                }
                else
                {
                    _battleGame.PendingSpellId = captured.Id;
                    BattleHoverPreviewText.Text = _lang == GameLanguage.Indonesian
                        ? $"Klik target di medan perang untuk merapal {captured.Name.Id}!"
                        : $"Click a battlefield target to cast {captured.Name.En}!";
                }
            };
            BattleSpellList.Children.Add(btn);
        }
    }

    // ==================== MODALS (EVENTS, DECREES, DYNASTY, PUSAKA) ====================

    private void ShowMythologicalEventModal(MythologicalEventDefinition evt)
    {
        ModalTitleText.Text = $"🌙 {evt.Title.Get(_lang)}";
        BtnModalClose.IsVisible = false;
        ModalContentHost.Children.Clear();
        ModalContentHost.Children.Add(new TextBlock
        {
            Text = evt.Narrative.Get(_lang),
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13.5,
            LineHeight = 20,
            Foreground = Solid("#EDE2CC")
        });

        foreach (var ch in evt.Choices)
        {
            var btn = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(14, 10),
                Background = Solid("#332417"),
                BorderBrush = Solid("#D9A441"),
                BorderThickness = new Thickness(1.5),
                Content = new TextBlock { Text = $"▸  {ch.Label.Get(_lang)}", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold, Foreground = Solid("#F4CC7F") }
            };
            var captured = ch;
            btn.Click += (_, _) =>
            {
                _audio.PlaySfx(GameSfx.SpellChime, 0.7f);
                _controller.ResolveMythologicalEvent(captured.Id);
                ModalOverlay.IsVisible = false;
                BtnModalClose.IsVisible = true;
                RefreshAdventureHud();
            };
            ModalContentHost.Children.Add(btn);
        }

        ModalOverlay.IsVisible = true;
    }

    private void OnOpenDecreeModalClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        ModalTitleText.Text = $"👑 {UiText.Get("hud.decree", _lang)} — Sumpah Palapa";
        BtnModalClose.IsVisible = true;
        ModalContentHost.Children.Clear();

        ModalContentHost.Children.Add(new TextBlock
        {
            Text = _controller.Kingdom.ActiveDecree == CouncilDecreeId.None
                ? (_lang == GameLanguage.Indonesian ? "Pilih titah mingguan untuk memperkuat kerajaan:" : "Issue a weekly royal edict to empower your realm:")
                : $"Active: {_controller.Kingdom.ActiveDecree} ({_controller.Kingdom.DecreeDaysRemaining}d)",
            Foreground = Solid("#5BE0C8"),
            FontWeight = FontWeight.SemiBold
        });

        foreach (var d in GameCatalogs.Decrees)
        {
            bool canAfford = _controller.HumanPlayer.Resources.CanAfford(d.ActivationCost);
            var btn = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                IsEnabled = canAfford,
                Padding = new Thickness(12, 9),
                Background = Solid("#281F17"),
                BorderBrush = Solid(canAfford ? "#D9A441" : "#4A3A29"),
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock { Text = $"{d.Name.Get(_lang)}  ({FormatCost(d.ActivationCost)})", FontWeight = FontWeight.Bold, Foreground = Solid("#F4CC7F") },
                        new TextBlock { Text = d.Description.Get(_lang), FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#D6C7B0") }
                    }
                }
            };
            var captured = d.Id;
            btn.Click += (_, _) =>
            {
                if (_controller.TryIssueCouncilDecree(captured))
                {
                    _audio.PlaySfx(GameSfx.GongTurnEnd, 0.7f);
                    ModalOverlay.IsVisible = false;
                    RefreshAdventureHud();
                }
            };
            ModalContentHost.Children.Add(btn);
        }

        ModalOverlay.IsVisible = true;
    }

    private void OnOpenDynastyModalClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        ModalTitleText.Text = _lang == GameLanguage.Indonesian ? "🏛 Trahing Dinasti & Relasi Pahlawan" : "🏛 Royal Dynasty & Hero Bonds";
        BtnModalClose.IsVisible = true;
        ModalContentHost.Children.Clear();

        var d = _controller.Dynasty;
        ModalContentHost.Children.Add(new Border
        {
            Background = Solid("#261D15"),
            BorderBrush = Solid("#D9A441"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(14),
            Child = new StackPanel
            {
                Spacing = 5,
                Children =
                {
                    new TextBlock { Text = $"{d.LineageName} — Rank {d.Rank} (Gen {d.Generation})", FontSize = 15, FontWeight = FontWeight.Bold, Foreground = Solid("#F4CC7F") },
                    new TextBlock { Text = $"Legacy: {d.LegacyPoints}/{d.LegacyForNextRank}  •  Battles Won: {d.BattlesWon}  •  Colossal Bosses: {d.BossesDefeated}", Foreground = Solid("#5BE0C8") },
                    new TextBlock { Text = string.Join("\n• ", d.UnlockedPerks.Prepend("Unlocked Perks:")), TextWrapping = TextWrapping.Wrap, Foreground = Solid("#E5D8C0"), FontSize = 12 }
                }
            }
        });

        ModalContentHost.Children.Add(new TextBlock { Text = _lang == GameLanguage.Indonesian ? "Relasi Pahlawan (Hero Relationship System)" : "Hero Relationships", FontWeight = FontWeight.Bold, FontSize = 14, Foreground = Solid("#F4CC7F"), Margin = new Thickness(0, 8, 0, 0) });

        foreach (var rel in _controller.Relationships)
        {
            ModalContentHost.Children.Add(new Border
            {
                Background = Solid("#221B15"),
                BorderBrush = Solid("#5E4831"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 8),
                Child = new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new TextBlock { Text = $"{rel.HeroAName}  ❤  {rel.HeroBName}  —  {rel.Bond} ({rel.Affinity}/100)", FontWeight = FontWeight.SemiBold, Foreground = Solid("#F4CC7F") },
                        new ProgressBar { Minimum = 0, Maximum = 100, Value = rel.Affinity, Height = 8, Foreground = Solid("#4DC9B2"), Background = Solid("#14100D") },
                        new TextBlock { Text = rel.GetBonusSummary(_lang), FontSize = 11.5, Foreground = Solid("#CFE5DD") }
                    }
                }
            });
        }

        ModalOverlay.IsVisible = true;
    }

    private void OnOpenPusakaModalClick(object? sender, RoutedEventArgs e)
    {
        _audio.PlaySfx(GameSfx.UiClick);
        ModalTitleText.Text = $"✨ {UiText.Get("hud.pusaka_progress", _lang)} ({_controller.HumanPlayer.CollectedSkyRelics.Count}/7)";
        BtnModalClose.IsVisible = true;
        ModalContentHost.Children.Clear();

        foreach (var art in GameCatalogs.Artifacts)
        {
            bool owned = _controller.HumanPlayer.CollectedSkyRelics.Contains(art.Id);
            ModalContentHost.Children.Add(new Border
            {
                Background = Solid(owned ? "#2C2418" : "#1C1713"),
                BorderBrush = Solid(owned ? "#F4CC7F" : "#4A3A29"),
                BorderThickness = new Thickness(owned ? 1.5 : 1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 8),
                Child = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("52,*"),
                    ColumnSpacing = 12,
                    Children =
                    {
                        new Image { Source = _uiAssets.GetIcon(art.IconKey), Width = 46, Height = 46, Opacity = owned ? 1.0 : 0.45 },
                        new StackPanel
                        {
                            [Grid.ColumnProperty] = 1,
                            Spacing = 2,
                            Children =
                            {
                                new TextBlock { Text = $"{art.Name.Get(_lang)}  {(owned ? "✓ DIMILIKI" : "🔒 BELUM DITEMUKAN")}", FontWeight = FontWeight.Bold, Foreground = Solid(owned ? "#F4CC7F" : "#9E8D75") },
                                new TextBlock { Text = $"+{art.AttackBonus} ATK  +{art.DefenseBonus} DEF  +{art.SpellPowerBonus} SP  +{art.KnowledgeBonus} KNW  +{art.MoraleBonus} Morale  +{art.LuckBonus} Luck", FontSize = 11, Foreground = Solid("#5BE0C8") },
                                new TextBlock { Text = art.Lore.Get(_lang), FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#D6C7B0") }
                            }
                        }
                    }
                }
            });
        }

        ModalOverlay.IsVisible = true;
    }

    private void ShowVictoryModal()
    {
        ModalTitleText.Text = _lang == GameLanguage.Indonesian ? "🏆 KEJAYAAN DWIPANTARA!" : "🏆 GLORY OF THE ARCHIPELAGO!";
        BtnModalClose.IsVisible = true;
        ModalContentHost.Children.Clear();
        ModalContentHost.Children.Add(new TextBlock
        {
            Text = _lang == GameLanguage.Indonesian
                ? "Selamat! Tujuh Pusaka Langit telah bersinar kembali dan kegelapan Batara Kala telah ditaklukkan. Kepulauan Nusantara kini bersatu di bawah panji keemasanmu!"
                : "Congratulations! The Sky Relics shine once more and Batara Kala's eclipse has been vanquished. The Archipelago stands united beneath your golden banner!",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 14,
            Foreground = Solid("#F4CC7F")
        });
        ModalOverlay.IsVisible = true;
    }

    // ==================== CODEX (LONTAR NUSANTARA) ====================

    private void OnCodexTabFactions(object? sender, RoutedEventArgs e) => PopulateCodexFactions();
    private void OnCodexTabSpells(object? sender, RoutedEventArgs e) => PopulateCodexSpells();
    private void OnCodexTabPusaka(object? sender, RoutedEventArgs e) => PopulateCodexPusaka();
    private void OnCodexTabHeroes(object? sender, RoutedEventArgs e) => PopulateCodexHeroes();

    private void SetCodexTabActive(Button activeBtn)
    {
        Button[] tabs = [BtnCodexFactions, BtnCodexSpells, BtnCodexPusaka, BtnCodexHeroes];
        foreach (var b in tabs)
        {
            b.Classes.Clear();
            b.Classes.Add(b == activeBtn ? "royalPrimary" : "royalSecondary");
        }
    }

    private void PopulateCodexFactions()
    {
        SetCodexTabActive(BtnCodexFactions);
        CodexContentHost.Children.Clear();
        foreach (var fac in FactionCatalog.Factions)
        {
            var grid = new WrapPanel();
            foreach (var c in FactionCatalog.GetFactionRoster(fac.Id))
            {
                grid.Children.Add(new Border
                {
                    Width = 285,
                    Margin = new Thickness(0, 0, 8, 8),
                    Padding = new Thickness(8),
                    Background = Solid("#251D17"),
                    BorderBrush = Solid("#5A452F"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Child = new Grid
                    {
                        ColumnDefinitions = new ColumnDefinitions("50,*"),
                        ColumnSpacing = 8,
                        Children =
                        {
                            new Image { Source = _uiAssets.GetCreature(c.SpriteKey), Width = 46, Height = 46, Stretch = Stretch.Uniform },
                            new StackPanel
                            {
                                [Grid.ColumnProperty] = 1,
                                Spacing = 1,
                                Children =
                                {
                                    new TextBlock { Text = $"T{c.Tier} {c.Name.Get(_lang)}", FontWeight = FontWeight.Bold, FontSize = 12, Foreground = Solid("#F4CC7F") },
                                    new TextBlock { Text = $"ATK {c.Attack} DEF {c.Defense} DMG {c.MinDamage}-{c.MaxDamage} HP {c.MaxHp} SPD {c.Speed}", FontSize = 10, Foreground = Solid("#5BE0C8") },
                                    new TextBlock { Text = c.Lore.Get(_lang), FontSize = 10, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#C8B89F") }
                                }
                            }
                        }
                    }
                });
            }

            CodexContentHost.Children.Add(new Border
            {
                Background = Solid("#1D1611"),
                BorderBrush = Solid("#D9A441"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(14),
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock { Text = $"{fac.Name.Get(_lang)}  —  {fac.Title.Get(_lang)}", FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Solid("#F4CC7F") },
                        new TextBlock { Text = fac.Description.Get(_lang), FontSize = 12, Foreground = Solid("#D8C9B0"), TextWrapping = TextWrapping.Wrap },
                        grid
                    }
                }
            });
        }
    }

    private void PopulateCodexSpells()
    {
        SetCodexTabActive(BtnCodexSpells);
        CodexContentHost.Children.Clear();
        foreach (var school in Enum.GetValues<MagicSchool>())
        {
            var wrap = new WrapPanel();
            foreach (var sp in GameCatalogs.Spells.Where(s => s.School == school))
            {
                wrap.Children.Add(new Border
                {
                    Width = 290,
                    Margin = new Thickness(0, 0, 8, 8),
                    Padding = new Thickness(10),
                    Background = Solid("#251D17"),
                    BorderBrush = Solid("#5A452F"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Child = new StackPanel
                    {
                        Spacing = 3,
                        Children =
                        {
                            new TextBlock { Text = $"{sp.Name.Get(_lang)} ({sp.ManaCost} MP • T{sp.Tier})", FontWeight = FontWeight.Bold, Foreground = Solid("#F4CC7F") },
                            new TextBlock { Text = sp.Description.Get(_lang), FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#D6C7B0") }
                        }
                    }
                });
            }
            CodexContentHost.Children.Add(new Border
            {
                Background = Solid("#1D1611"),
                BorderBrush = Solid("#D9A441"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(14),
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock { Text = school.ToString(), FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Solid("#5BE0C8") },
                        wrap
                    }
                }
            });
        }
    }

    private void PopulateCodexPusaka()
    {
        SetCodexTabActive(BtnCodexPusaka);
        CodexContentHost.Children.Clear();
        var wrap = new WrapPanel();
        foreach (var art in GameCatalogs.Artifacts)
        {
            wrap.Children.Add(new Border
            {
                Width = 410,
                Margin = new Thickness(0, 0, 10, 10),
                Padding = new Thickness(12),
                Background = Solid("#241C16"),
                BorderBrush = Solid("#D9A441"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(5),
                Child = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("64,*"),
                    ColumnSpacing = 12,
                    Children =
                    {
                        new Image { Source = _uiAssets.GetIcon(art.IconKey), Width = 58, Height = 58 },
                        new StackPanel
                        {
                            [Grid.ColumnProperty] = 1,
                            Spacing = 3,
                            Children =
                            {
                                new TextBlock { Text = art.Name.Get(_lang), FontWeight = FontWeight.Bold, FontSize = 14, Foreground = Solid("#F4CC7F") },
                                new TextBlock { Text = $"+{art.AttackBonus} ATK  +{art.DefenseBonus} DEF  +{art.SpellPowerBonus} SP  +{art.KnowledgeBonus} KNW", FontSize = 11, Foreground = Solid("#5BE0C8") },
                                new TextBlock { Text = art.Lore.Get(_lang), FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Foreground = Solid("#E0D2BA") }
                            }
                        }
                    }
                }
            });
        }
        CodexContentHost.Children.Add(wrap);
    }

    private void PopulateCodexHeroes()
    {
        SetCodexTabActive(BtnCodexHeroes);
        CodexContentHost.Children.Clear();
        var wrap = new WrapPanel();
        foreach (var h in GameCatalogs.Heroes)
        {
            wrap.Children.Add(new Border
            {
                Width = 410,
                Margin = new Thickness(0, 0, 10, 10),
                Padding = new Thickness(12),
                Background = Solid("#241C16"),
                BorderBrush = Solid("#6B5134"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Child = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("70,*"),
                    ColumnSpacing = 12,
                    Children =
                    {
                        new Border { BorderBrush = Solid("#D9A441"), BorderThickness = new Thickness(1.2), CornerRadius = new CornerRadius(4), Width = 68, Height = 68, ClipToBounds = true, Child = new Image { Source = _uiAssets.GetPortrait(h.PortraitKey), Stretch = Stretch.UniformToFill } },
                        new StackPanel
                        {
                            [Grid.ColumnProperty] = 1,
                            Spacing = 2,
                            Children =
                            {
                                new TextBlock { Text = $"{h.Name} — {h.HeroClass}", FontWeight = FontWeight.Bold, FontSize = 14, Foreground = Solid("#F4CC7F") },
                                new TextBlock { Text = h.Title.Get(_lang), FontSize = 11.5, Foreground = Solid("#A8967E") },
                                new TextBlock { Text = h.Specialty.Get(_lang), FontSize = 11, Foreground = Solid("#5BE0C8"), TextWrapping = TextWrapping.Wrap },
                                new TextBlock { Text = h.Bio.Get(_lang), FontSize = 11, Foreground = Solid("#D6C7B0"), TextWrapping = TextWrapping.Wrap }
                            }
                        }
                    }
                }
            });
        }
        CodexContentHost.Children.Add(wrap);
    }

    // ==================== SCROLLING WAYANG CREDITS ====================

    private void BuildCreditsContent()
    {
        CreditsScrollStack.Children.Clear();

        void AddSection(string role, string primary, string? secondary = null)
        {
            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Spacing = 4, Margin = new Thickness(0, 12) };
            sp.Children.Add(new TextBlock { Text = role.ToUpperInvariant(), FontSize = 12, LetterSpacing = 2.4, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Solid("#D9A441"), FontWeight = FontWeight.Bold });
            sp.Children.Add(new TextBlock { Text = primary, FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Solid("#FFF2D4"), FontWeight = FontWeight.Bold, TextAlignment = TextAlignment.Center });
            if (!string.IsNullOrEmpty(secondary))
                sp.Children.Add(new TextBlock { Text = secondary, FontSize = 13.5, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Solid("#D5C4A6"), TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap });
            CreditsScrollStack.Children.Add(sp);
        }

        CreditsScrollStack.Children.Add(new Image
        {
            Source = _uiAssets.GetIcon("surya_majapahit"),
            Width = 104,
            Height = 104,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 10, 0, 8)
        });

        AddSection(
            _lang == GameLanguage.Indonesian ? "PERSEMBAHAN KARYA" : "A GRAND ARCHIPELAGO TALE",
            "NUSANTARA HEROES: RISE OF THE ARCHIPELAGO",
            UiText.Get("app.subtitle", _lang));

        AddSection(
            _lang == GameLanguage.Indonesian ? "DIBUAT OLEH" : "CREATED BY",
            "Ariana Mischa Fadhila",
            "Syubadubin Studios");

        AddSection(
            _lang == GameLanguage.Indonesian ? "DESAIN GAME & DUNIA DWIPANTARA" : "GAME DESIGN & WORLDBUILDING",
            "Ariana Mischa Fadhila",
            _lang == GameLanguage.Indonesian
                ? "7 Faksi Nusantara • 49 Makhluk Mitologi • Tujuh Pusaka Langit • 4 Ekspansi"
                : "7 Nusantara Factions • 49 Mythological Creatures • Seven Sky Relics • 4 Expansions");

        AddSection(
            _lang == GameLanguage.Indonesian ? "TEKNOLOGI & ENGINE" : "TECHNOLOGY & ENGINE",
            ".NET 10  •  Avalonia UI  •  Blitz.Net",
            "Multithreaded 2D Software Rasterizer, Dynamic 2D LightingSystem, ParticleSystem2D & OpenAL Gamelan DSP");

        AddSection(
            _lang == GameLanguage.Indonesian ? "SENI 2D & ANIMASI POSE-TO-POSE" : "2D ART & POSE-TO-POSE ANIMATION",
            "Syubadubin Studios Art Pipeline",
            "Rodin MCP (GPT Image 2.5 Flare) • Custom Sprite Slicing & Wayang Lighting");

        AddSection(
            _lang == GameLanguage.Indonesian ? "MUSIK GAMELAN PROSEDURAL" : "PROCEDURAL GAMELAN SOUNDTRACK",
            "Pelog & Slendro Bronze DSP Synthesizer",
            "Saron • Gender • Bonang • Kendang • Gong Ageng via Blitz.Net.Audio");

        AddSection(
            _lang == GameLanguage.Indonesian ? "INSPIRASI BUDAYA NUSANTARA" : "INDONESIAN CULTURAL HERITAGE",
            "Majapahit • Pajajaran • Bali Raya • Dayak Borneo • Sriwijaya • Bone Sulawesi",
            UiText.Get("app.tagline", _lang));

        AddSection(
            "TERIMA KASIH • THANK YOU FOR PLAYING",
            "Syubadubin Studios — 2026",
            "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios");
    }

    // ==================== AUTOMATED SCREENSHOT CAPTURE HARNESS ====================

    private async Task RunAutomatedScreenshotCaptureAsync(string outDir)
    {
        Directory.CreateDirectory(outDir);
        await Task.Delay(300);

        async Task CaptureAsync(string filename, Blitz.Net.Game? tickGame = null, int ticks = 24)
        {
            if (tickGame != null)
            {
                for (int i = 0; i < ticks; i++) tickGame.Tick(1.0 / 30.0);
            }
            TitleBlitzView.InvalidateVisual();
            AdventureBlitzView.InvalidateVisual();
            BattleBlitzView.InvalidateVisual();
            CreditsBlitzView.InvalidateVisual();
            MinimapControl.InvalidateVisual();
            await Task.Delay(250);

            var pixelSize = new PixelSize((int)Math.Max(1, Bounds.Width), (int)Math.Max(1, Bounds.Height));
            using var rtb = new RenderTargetBitmap(pixelSize, new Vector(96, 96));
            rtb.Render(RootHost);
            rtb.Save(Path.Combine(outDir, filename));
        }

        // 1. Title Screen
        ShowScreen(ActiveScreen.Title);
        await CaptureAsync("01_title_screen.png", _titleGame, 30);

        // 2. Expedition Setup Screen
        RefreshSetupScreen();
        ShowScreen(ActiveScreen.Setup);
        await CaptureAsync("02_expedition_setup.png");

        // 3. Adventure Map HUD (with planned A* path preview!)
        _controller.StartNewExpedition(ExpansionId.RiseOfMajapahit, FactionId.Majapahit, "gajah_mada");
        _controller.Map.RevealAround(new TileCoord(12, 13), 8);
        _controller.PlanPathTo(new TileCoord(10, 15));
        _adventureGame.FocusOnHero();
        RefreshAdventureHud();
        ShowScreen(ActiveScreen.Adventure);
        await CaptureAsync("03_adventure_map.png", _adventureGame, 28);

        // 4. Keraton Town Screen
        if (_controller.SelectedTown is { } town)
        {
            OpenTownScreen(town);
            await CaptureAsync("04_keraton_town.png");
        }

        // 5. Tactical Hex Battle Screen (with active spell/combat motion!)
        var skirmishCtx = _controller.StartQuickTacticalSkirmish(FactionId.Majapahit);
        OpenBattleScreen(skirmishCtx);
        await CaptureAsync("05_tactical_hex_battle.png", _battleGame, 24);

        // 6. Colossal Boss Battle (Avatar Batara Kala at Mount Merapi!)
        var bossCtx = _controller.StartQuickColossalBossEncounter(FactionId.Majapahit, "gajah_mada");
        OpenBattleScreen(bossCtx);
        await CaptureAsync("06_colossal_boss_battle.png", _battleGame, 28);

        // 7. Nusantara Codex (Lontar)
        PopulateCodexPusaka();
        ShowScreen(ActiveScreen.Codex);
        await CaptureAsync("07_nusantara_codex.png");

        // 8. Scrolling Wayang Credits (framed dead-center on Ariana Mischa Fadhila / Syubadubin Studios!)
        ShowScreen(ActiveScreen.Credits);
        _creditsScrollY = 12;
        _creditsScrollTransform.Y = _creditsScrollY;
        await CaptureAsync("08_scrolling_credits.png", _creditsGame, 30);

        Close();
    }

    // ==================== HELPERS ====================

    private static SolidColorBrush Solid(string hex) => new(Color.Parse(hex));

    private static Control PlaceCol(Control c, int col)
    {
        Grid.SetColumn(c, col);
        c.VerticalAlignment = VerticalAlignment.Center;
        return c;
    }

    private static string FormatCost(in ResourceBundle c)
    {
        var parts = new List<string>(6);
        if (c.Gold > 0) parts.Add($"{c.Gold.ToString("N0", CultureInfo.InvariantCulture)} Mas");
        if (c.Wood > 0) parts.Add($"{c.Wood} Kayu");
        if (c.Stone > 0) parts.Add($"{c.Stone} Batu");
        if (c.Spice > 0) parts.Add($"{c.Spice} Rempah");
        if (c.Sulfur > 0) parts.Add($"{c.Sulfur} Belerang");
        if (c.Crystal > 0) parts.Add($"{c.Crystal} Kristal");
        return parts.Count == 0 ? "Gratis" : string.Join(" • ", parts);
    }
}
