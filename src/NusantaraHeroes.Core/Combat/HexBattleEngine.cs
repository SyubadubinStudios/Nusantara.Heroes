using NusantaraHeroes.Core.Data;
using NusantaraHeroes.Core.Localization;
using NusantaraHeroes.Core.Model;

namespace NusantaraHeroes.Core.Combat;

public enum BattleVisualEventKind : byte
{
    Move = 0,
    MeleeAttack = 1,
    RangedShot = 2,
    SpellCast = 3,
    DamagePopup = 4,
    HealPopup = 5,
    BossPhaseShift = 6,
    MoraleSurge = 7,
    LuckyStrike = 8
}

public readonly record struct BattleVisualEvent(
    BattleVisualEventKind Kind,
    string SourceUnitId,
    HexCoord FromHex,
    HexCoord ToHex,
    int Amount,
    string Tag);

public sealed class BattleUnit
{
    public required string Id { get; init; }
    public required CreatureDefinition Definition { get; init; }
    public int Side { get; init; } // 0 = Attacker (Player), 1 = Defender (Enemy / Boss)
    public HexCoord Position { get; set; }
    public int InitialCount { get; init; }
    public int Count { get; set; }
    public int CurrentUnitHp { get; set; }
    public int ShotsLeft { get; set; }
    public bool RetaliationAvailable { get; set; } = true;
    public bool HasActedThisRound { get; set; }
    public bool HasWaited { get; set; }
    public bool IsDefending { get; set; }

    // Timed status effects (rounds remaining)
    public int ShieldRounds { get; set; }
    public int BlessRounds { get; set; }
    public int HasteRounds { get; set; }
    public int SlowRounds { get; set; }
    public int CurseRounds { get; set; }
    public int BlindRounds { get; set; }

    // Colossal Boss phase tracking (1, 2, 3)
    public int BossPhase { get; set; } = 1;

    public bool IsAlive => Count > 0;
    public bool IsColossal => (Definition.Abilities & CreatureAbility.Colossal) != 0;
    public int EffectiveSpeed => Math.Max(1, Definition.Speed + (HasteRounds > 0 ? 3 : 0) - (SlowRounds > 0 ? 3 : 0));
    public int TotalHpRemaining => Count <= 0 ? 0 : (Count - 1) * Definition.MaxHp + CurrentUnitHp;
    public int MaxTotalHp => InitialCount * Definition.MaxHp;

    /// <summary>Colossal bosses occupy 2 adjacent hexes horizontally.</summary>
    public bool Occupies(HexCoord hex)
    {
        if (Position == hex) return true;
        if (Definition.FootprintHexes > 1)
        {
            var tail = new HexCoord(Position.Col + (Side == 1 ? 1 : -1), Position.Row);
            return tail == hex;
        }
        return false;
    }

    public int DistanceTo(BattleUnit other)
    {
        int best = Position.DistanceTo(other.Position);
        if (Definition.FootprintHexes > 1)
        {
            var myTail = new HexCoord(Position.Col + (Side == 1 ? 1 : -1), Position.Row);
            best = Math.Min(best, myTail.DistanceTo(other.Position));
        }
        if (other.Definition.FootprintHexes > 1)
        {
            var oTail = new HexCoord(other.Position.Col + (other.Side == 1 ? 1 : -1), other.Position.Row);
            best = Math.Min(best, Position.DistanceTo(oTail));
        }
        return best;
    }
}

public readonly record struct DamagePreview(
    int MinDamage,
    int MaxDamage,
    int MinKills,
    int MaxKills,
    bool WillRetaliate,
    bool IsRanged);

public enum BattleOutcome : byte
{
    InProgress = 0,
    AttackerVictory = 1,
    DefenderVictory = 2,
    Retreated = 3
}

/// <summary>
/// Full 15x11 staggered hex tactical battle engine faithful to Heroes of Might &amp; Magic III,
/// extended with Nusantara Magic Schools, Hero Relationship bonuses, and multi-hex Colossal Boss phases.
/// </summary>
public sealed class HexBattleEngine
{
    public const int Cols = HexCoord.GridCols;
    public const int Rows = HexCoord.GridRows;

    private readonly Random _rng;
    private readonly bool[] _obstacles = new bool[Cols * Rows];
    private readonly List<BattleUnit> _units = new(16);
    private readonly List<BattleUnit> _turnQueue = new(16);
    private readonly Queue<BattleVisualEvent> _visualEvents = new();
    private readonly List<LocalizedText> _combatLog = [];

    // Zero-alloc reusable BFS buffers
    private readonly int[] _bfsDist = new int[Cols * Rows];
    private readonly HexCoord[] _bfsQueue = new HexCoord[Cols * Rows];

    public Hero AttackerHero { get; }
    public Hero? DefenderHero { get; }
    public bool IsColossalBossBattle { get; }
    public string BackdropAsset { get; }
    public int Round { get; private set; } = 1;
    public bool SpellCastThisRoundByAttacker { get; private set; }
    public BattleOutcome Outcome { get; private set; } = BattleOutcome.InProgress;
    public int RelationshipAttackBonus { get; }
    public int DynastyStatBonus { get; }
    public int TotalXpEarned { get; private set; }

    public IReadOnlyList<BattleUnit> Units => _units;
    public IReadOnlyList<BattleUnit> TurnOrder => _turnQueue;
    public IReadOnlyList<LocalizedText> CombatLog => _combatLog;
    public BattleUnit? ActiveUnit => _turnQueue.Count > 0 && Outcome == BattleOutcome.InProgress ? _turnQueue[0] : null;
    public BattleUnit? ColossalBoss => _units.FirstOrDefault(u => u.IsColossal && u.IsAlive);

    public HexBattleEngine(
        Hero attacker,
        IReadOnlyList<CreatureStack> defenderStacks,
        Hero? defenderHero = null,
        int relationshipAttackBonus = 0,
        int dynastyStatBonus = 0,
        bool volcanicBackdrop = false,
        int seed = 1337)
    {
        AttackerHero = attacker;
        DefenderHero = defenderHero;
        RelationshipAttackBonus = relationshipAttackBonus;
        DynastyStatBonus = dynastyStatBonus;
        _rng = new Random(seed);

        IsColossalBossBattle = defenderStacks.Any(s => (s.Definition.Abilities & CreatureAbility.Colossal) != 0);
        BackdropAsset = (volcanicBackdrop || IsColossalBossBattle)
            ? "assets/art/battle_volcano.png"
            : "assets/art/battle_archipelago.png";

        PlaceObstacles();
        SpawnArmy(attacker.Army, side: 0);
        SpawnArmy(defenderStacks, side: 1);

        RebuildTurnQueue();
        Log(IsColossalBossBattle
            ? new("Pertempuran Kolosal dimulai! Tanah bergetar menghadapi kekuatan purba Nusantara!",
                  "Colossal Battle begins! The earth trembles before an ancient Nusantara titan!")
            : new($"Pertempuran dimulai — {attacker.Name} memimpin pasukan ke medan laga!",
                  $"Battle begins — {attacker.Name} leads the army onto the field!"));
    }

    public bool IsObstacle(HexCoord hex) => hex.IsInBounds() && _obstacles[hex.Row * Cols + hex.Col];

    public bool TryDequeueVisualEvent(out BattleVisualEvent evt) => _visualEvents.TryDequeue(out evt);

    public BattleUnit? GetUnitAt(HexCoord hex)
    {
        for (int i = 0; i < _units.Count; i++)
        {
            if (_units[i].IsAlive && _units[i].Occupies(hex)) return _units[i];
        }
        return null;
    }

    /// <summary>Computes all hexes the specified unit can move to this turn.</summary>
    public void FillReachableHexes(BattleUnit unit, HashSet<HexCoord> reachable)
    {
        reachable.Clear();
        if (!unit.IsAlive) return;

        int speed = unit.EffectiveSpeed;
        if (unit.Definition.IsFlying)
        {
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    var h = new HexCoord(c, r);
                    if (h != unit.Position && unit.Position.DistanceTo(h) <= speed && CanOccupy(unit, h))
                        reachable.Add(h);
                }
            }
            return;
        }

        Array.Fill(_bfsDist, -1);
        int head = 0, tail = 0;
        _bfsQueue[tail++] = unit.Position;
        _bfsDist[unit.Position.Row * Cols + unit.Position.Col] = 0;
        Span<HexCoord> neighbors = stackalloc HexCoord[6];

        while (head < tail)
        {
            var cur = _bfsQueue[head++];
            int curDist = _bfsDist[cur.Row * Cols + cur.Col];
            if (curDist >= speed) continue;

            int nCount = cur.FillNeighbors(neighbors);
            for (int i = 0; i < nCount; i++)
            {
                var n = neighbors[i];
                int idx = n.Row * Cols + n.Col;
                if (_bfsDist[idx] != -1) continue;
                if (!CanOccupy(unit, n)) continue;

                _bfsDist[idx] = curDist + 1;
                reachable.Add(n);
                _bfsQueue[tail++] = n;
            }
        }
    }

    public bool CanShoot(BattleUnit unit)
    {
        if (!unit.Definition.IsRanged || unit.ShotsLeft <= 0) return false;
        if ((unit.Definition.Abilities & CreatureAbility.RangedNoMeleePenalty) != 0) return true;
        // Blocked from shooting if an enemy stands directly adjacent
        for (int i = 0; i < _units.Count; i++)
        {
            var other = _units[i];
            if (other.IsAlive && other.Side != unit.Side && unit.DistanceTo(other) <= 1)
                return false;
        }
        return true;
    }

    public DamagePreview PreviewAttack(BattleUnit attacker, BattleUnit defender, bool isRanged)
    {
        var (minDmg, maxDmg) = CalculateDamageRange(attacker, defender, isRanged, chargeHexes: 0);
        int minKills = EstimateKills(defender, minDmg);
        int maxKills = EstimateKills(defender, maxDmg);
        bool willRetaliate = !isRanged
            && defender.RetaliationAvailable
            && (attacker.Definition.Abilities & CreatureAbility.NoRetaliation) == 0
            && maxKills < defender.Count;
        return new DamagePreview(minDmg, maxDmg, minKills, maxKills, willRetaliate, isRanged);
    }

    public bool MoveActiveUnit(HexCoord targetHex)
    {
        var unit = ActiveUnit;
        if (unit == null) return false;
        var reachable = new HashSet<HexCoord>();
        FillReachableHexes(unit, reachable);
        if (!reachable.Contains(targetHex)) return false;

        var from = unit.Position;
        unit.Position = targetHex;
        _visualEvents.Enqueue(new(BattleVisualEventKind.Move, unit.Id, from, targetHex, 0, ""));
        Log(new($"{unit.Definition.Name.Id} bergerak ke {targetHex}.", $"{unit.Definition.Name.En} moves to {targetHex}."));
        FinishUnitTurn(unit);
        return true;
    }

    public bool AttackTarget(BattleUnit target, HexCoord? approachHex = null)
    {
        var unit = ActiveUnit;
        if (unit == null || !target.IsAlive || target.Side == unit.Side) return false;

        bool ranged = CanShoot(unit) && unit.DistanceTo(target) > 1;
        int chargeHexes = 0;

        if (!ranged)
        {
            if (unit.DistanceTo(target) > 1)
            {
                var moveSpot = approachHex ?? FindBestAdjacentAttackHex(unit, target);
                if (moveSpot == null) return false;
                chargeHexes = unit.Position.DistanceTo(moveSpot.Value);
                var prev = unit.Position;
                unit.Position = moveSpot.Value;
                _visualEvents.Enqueue(new(BattleVisualEventKind.Move, unit.Id, prev, moveSpot.Value, 0, ""));
            }
        }
        else
        {
            unit.ShotsLeft--;
        }

        ExecuteStrike(unit, target, ranged, chargeHexes, isRetaliation: false);

        // Double strike ability!
        if (unit.IsAlive && target.IsAlive && !ranged && (unit.Definition.Abilities & CreatureAbility.DoubleStrike) != 0)
        {
            ExecuteStrike(unit, target, ranged: false, chargeHexes: 0, isRetaliation: false);
        }

        // Retaliation
        if (!ranged && unit.IsAlive && target.IsAlive && target.RetaliationAvailable &&
            (unit.Definition.Abilities & CreatureAbility.NoRetaliation) == 0 && target.BlindRounds <= 0)
        {
            target.RetaliationAvailable = false;
            ExecuteStrike(target, unit, ranged: false, chargeHexes: 0, isRetaliation: true);
        }

        CheckOutcome();
        if (Outcome == BattleOutcome.InProgress)
        {
            // High Morale extra turn chance (HoMM3 signature!)
            int morale = unit.Side == 0 ? AttackerHero.EffectiveMorale + DynastyStatBonus : (DefenderHero?.EffectiveMorale ?? 0);
            if ((unit.Definition.Abilities & CreatureAbility.SacredAura) != 0) morale++;
            if (morale > 0 && unit.IsAlive && _rng.Next(100) < Math.Min(25, morale * 7) && !unit.HasWaited)
            {
                _visualEvents.Enqueue(new(BattleVisualEventKind.MoraleSurge, unit.Id, unit.Position, unit.Position, 0, "MORALE"));
                Log(new($"Moral Agung! {unit.Definition.Name.Id} mendapat giliran tambahan!",
                        $"High Morale! {unit.Definition.Name.En} acts again!"));
                return true;
            }
            FinishUnitTurn(unit);
        }
        return true;
    }

    public bool WaitActiveUnit()
    {
        var unit = ActiveUnit;
        if (unit == null || unit.HasWaited) return false;
        unit.HasWaited = true;
        _turnQueue.RemoveAt(0);
        _turnQueue.Add(unit); // Act at end of round
        Log(new($"{unit.Definition.Name.Id} menunggu momentum.", $"{unit.Definition.Name.En} waits for an opening."));
        return true;
    }

    public bool DefendActiveUnit()
    {
        var unit = ActiveUnit;
        if (unit == null) return false;
        unit.IsDefending = true;
        Log(new($"{unit.Definition.Name.Id} bertahan (+25% Pertahanan).", $"{unit.Definition.Name.En} defends (+25% Defense)."));
        FinishUnitTurn(unit);
        return true;
    }

    public bool CastSpell(string spellId, BattleUnit? target = null)
    {
        if (Outcome != BattleOutcome.InProgress || SpellCastThisRoundByAttacker) return false;
        var spell = GameCatalogs.GetSpell(spellId);
        int cost = spell.ManaCost;
        if (AttackerHero.HeroClass == HeroClass.DukunSakti && spell.School == MagicSchool.IlmuRoh)
            cost = Math.Max(1, cost - 2);

        if (AttackerHero.Mana < cost) return false;
        AttackerHero.Mana -= cost;
        SpellCastThisRoundByAttacker = true;

        int sp = AttackerHero.EffectiveSpellPower + DynastyStatBonus;
        float classMult = (AttackerHero.HeroClass == HeroClass.Resi && spell.School is MagicSchool.IlmuLangit or MagicSchool.IlmuPusaka) ? 1.25f : 1.0f;
        int power = (int)((spell.BasePower + spell.PowerPerSpellPower * sp) * classMult);

        switch (spell.EffectTag)
        {
            case "Damage":
            case "DamageCurse":
                if (target != null && target.IsAlive)
                {
                    ApplySpellDamage(target, power, spell);
                    if (spell.EffectTag == "DamageCurse") target.CurseRounds = 3;
                }
                break;

            case "DamageAll":
            case "DamageSlowAll":
            case "CurseAll":
                foreach (var enemy in _units.Where(u => u.Side == 1 && u.IsAlive).ToList())
                {
                    ApplySpellDamage(enemy, power, spell);
                    if (spell.EffectTag == "DamageSlowAll") enemy.SlowRounds = 3;
                    if (spell.EffectTag == "CurseAll") enemy.CurseRounds = 3;
                }
                break;

            case "Slow":
                if (target != null && target.IsAlive)
                {
                    ApplySpellDamage(target, power, spell);
                    target.SlowRounds = 3;
                }
                break;

            case "Blind":
                if (target != null && target.IsAlive)
                {
                    target.BlindRounds = 2;
                    _visualEvents.Enqueue(new(BattleVisualEventKind.SpellCast, "hero", target.Position, target.Position, 0, spell.Id));
                    Log(new($"{target.Definition.Name.Id} terselimuti {spell.Name.Id}!", $"{target.Definition.Name.En} is blinded by {spell.Name.En}!"));
                }
                break;

            case "Shield":
                if (target != null && target.IsAlive)
                {
                    target.ShieldRounds = 3;
                    _visualEvents.Enqueue(new(BattleVisualEventKind.SpellCast, "hero", target.Position, target.Position, 0, spell.Id));
                    Log(new($"{target.Definition.Name.Id} dilindungi {spell.Name.Id}!", $"{target.Definition.Name.En} gains {spell.Name.En}!"));
                }
                break;

            case "Bless":
                if (target != null && target.IsAlive)
                {
                    target.BlessRounds = 3;
                    _visualEvents.Enqueue(new(BattleVisualEventKind.SpellCast, "hero", target.Position, target.Position, 0, spell.Id));
                    Log(new($"{target.Definition.Name.Id} diberkahi {spell.Name.Id}!", $"{target.Definition.Name.En} receives {spell.Name.En}!"));
                }
                break;

            case "Heal":
            case "HealShield":
                if (target != null && target.IsAlive)
                {
                    HealUnit(target, power);
                    if (spell.EffectTag == "HealShield") target.ShieldRounds = 3;
                }
                break;

            case "HealAll":
                foreach (var ally in _units.Where(u => u.Side == 0 && u.IsAlive))
                    HealUnit(ally, power);
                break;

            case "HasteAll":
                foreach (var ally in _units.Where(u => u.Side == 0 && u.IsAlive))
                {
                    ally.HasteRounds = 3;
                    ally.BlessRounds = Math.Max(ally.BlessRounds, 2);
                    _visualEvents.Enqueue(new(BattleVisualEventKind.SpellCast, "hero", ally.Position, ally.Position, 0, spell.Id));
                }
                Log(new($"{AttackerHero.Name} merapal {spell.Name.Id} — seluruh pasukan melesat!",
                        $"{AttackerHero.Name} casts {spell.Name.En} — all allies surge forward!"));
                break;

            case "SummonSpirit":
                var spawnHex = FindOpenSpawnHex(side: 0);
                if (spawnHex != null)
                {
                    var def = FactionCatalog.GetCreature("day_roh_hutan");
                    int count = Math.Max(3, spell.BasePower + sp * 2);
                    var summoned = new BattleUnit
                    {
                        Id = $"summon_{Round}_{_units.Count}",
                        Definition = def,
                        Side = 0,
                        Position = spawnHex.Value,
                        InitialCount = count,
                        Count = count,
                        CurrentUnitHp = def.MaxHp
                    };
                    _units.Add(summoned);
                    _turnQueue.Add(summoned);
                    _visualEvents.Enqueue(new(BattleVisualEventKind.SpellCast, "hero", spawnHex.Value, spawnHex.Value, count, spell.Id));
                    Log(new($"{count} {def.Name.Id} bangkit memenuhi panggilan!", $"{count} {def.Name.En} heed the ancestral call!"));
                }
                break;
        }

        CheckOutcome();
        return true;
    }

    public void Retreat()
    {
        Outcome = BattleOutcome.Retreated;
        Log(new($"{AttackerHero.Name} menarik pasukan dengan tertib.", $"{AttackerHero.Name} executes an orderly retreat."));
    }

    /// <summary>Executes one tactical AI turn for either side (supports enemy AI &amp; Auto-Combat).</summary>
    public void ExecuteAiTurn()
    {
        var unit = ActiveUnit;
        if (unit == null || Outcome != BattleOutcome.InProgress) return;

        if (unit.BlindRounds > 0)
        {
            unit.BlindRounds--;
            Log(new($"{unit.Definition.Name.Id} terbutakan kabut gaib!", $"{unit.Definition.Name.En} is blinded and loses its turn!"));
            FinishUnitTurn(unit);
            return;
        }

        // Special Colossal Boss AoE Pulse every 2nd round!
        if (unit.IsColossal && Round % 2 == 0 && unit.BossPhase >= 2)
        {
            var enemies = _units.Where(u => u.Side != unit.Side && u.IsAlive).ToList();
            if (enemies.Count > 0)
            {
                int waveDmg = 55 + unit.BossPhase * 35;
                foreach (var e in enemies)
                {
                    ApplyDamageToUnit(e, waveDmg, out int kills);
                    _visualEvents.Enqueue(new(BattleVisualEventKind.DamagePopup, unit.Id, unit.Position, e.Position, waveDmg, "ECLIPSE"));
                }
                _visualEvents.Enqueue(new(BattleVisualEventKind.SpellCast, unit.Id, unit.Position, unit.Position, waveDmg, "eclipse_wave"));
                Log(new($"{unit.Definition.Name.Id} melepaskan Gelombang Gerhana Kala ({waveDmg} dmg ke semua pasukan)!",
                        $"{unit.Definition.Name.En} unleashes Eclipse Shockwave ({waveDmg} dmg to all foes)!"));
                CheckOutcome();
                if (Outcome == BattleOutcome.InProgress) FinishUnitTurn(unit);
                return;
            }
        }

        var hostileUnits = _units.Where(u => u.Side != unit.Side && u.IsAlive).ToList();
        if (hostileUnits.Count == 0) { CheckOutcome(); return; }

        // Ranged shooter attacks highest-threat enemy
        if (CanShoot(unit))
        {
            var bestTarget = hostileUnits.OrderByDescending(u => u.Definition.Tier * 10 + (u.Definition.IsRanged ? 15 : 0)).First();
            AttackTarget(bestTarget);
            return;
        }

        // Melee: find any attackable enemy right now
        BattleUnit? attackTarget = null;
        HexCoord? bestApproach = null;
        int bestScore = int.MinValue;

        foreach (var enemy in hostileUnits)
        {
            HexCoord? spot = unit.DistanceTo(enemy) <= 1 ? unit.Position : FindBestAdjacentAttackHex(unit, enemy);
            if (spot == null) continue;
            var prev = PreviewAttack(unit, enemy, isRanged: false);
            int score = (prev.MinDamage + prev.MaxDamage) + (prev.WillRetaliate ? -30 : 40) + enemy.Definition.Tier * 12;
            if (score > bestScore)
            {
                bestScore = score;
                attackTarget = enemy;
                bestApproach = spot;
            }
        }

        if (attackTarget != null)
        {
            AttackTarget(attackTarget, bestApproach == unit.Position ? null : bestApproach);
            return;
        }

        // Otherwise advance toward closest enemy
        var nearest = hostileUnits.OrderBy(e => unit.DistanceTo(e)).First();
        var reachable = new HashSet<HexCoord>();
        FillReachableHexes(unit, reachable);
        if (reachable.Count > 0)
        {
            var step = reachable.OrderBy(h => h.DistanceTo(nearest.Position)).First();
            MoveActiveUnit(step);
        }
        else
        {
            DefendActiveUnit();
        }
    }

    public HexCoord? FindBestAdjacentAttackHex(BattleUnit attacker, BattleUnit target)
    {
        if (attacker.DistanceTo(target) <= 1) return attacker.Position;
        var reachable = new HashSet<HexCoord>();
        FillReachableHexes(attacker, reachable);

        HexCoord? best = null;
        int bestDist = int.MaxValue;
        Span<HexCoord> neighbors = stackalloc HexCoord[6];
        int nCount = target.Position.FillNeighbors(neighbors);

        for (int i = 0; i < nCount; i++)
        {
            var candidate = neighbors[i];
            if (!reachable.Contains(candidate)) continue;
            int d = attacker.Position.DistanceTo(candidate);
            if (d < bestDist)
            {
                bestDist = d;
                best = candidate;
            }
        }
        return best;
    }

    /// <summary>Syncs surviving attacker stacks back to the adventure Hero after combat.</summary>
    public void SyncSurvivorsToAttacker()
    {
        AttackerHero.Army.Clear();
        for (int i = 0; i < _units.Count; i++)
        {
            var u = _units[i];
            if (u.Side == 0 && u.IsAlive && !u.Id.StartsWith("summon_", StringComparison.Ordinal))
            {
                AttackerHero.TryAddCreatures(u.Definition.Id, u.Count);
            }
        }
    }

    private void ExecuteStrike(BattleUnit attacker, BattleUnit defender, bool ranged, int chargeHexes, bool isRetaliation)
    {
        var (minDmg, maxDmg) = CalculateDamageRange(attacker, defender, ranged, chargeHexes);
        int dmg = attacker.BlessRounds > 0
            ? (int)(maxDmg * 1.25f)
            : attacker.CurseRounds > 0
                ? minDmg
                : _rng.Next(minDmg, maxDmg + 1);

        // Luck roll
        int luck = attacker.Side == 0 ? AttackerHero.EffectiveLuck : (DefenderHero?.EffectiveLuck ?? 0);
        bool lucky = !isRetaliation && luck > 0 && _rng.Next(100) < Math.Min(25, luck * 7);
        if (lucky)
        {
            dmg *= 2;
            _visualEvents.Enqueue(new(BattleVisualEventKind.LuckyStrike, attacker.Id, attacker.Position, defender.Position, dmg, "LUCK"));
        }

        _visualEvents.Enqueue(new(ranged ? BattleVisualEventKind.RangedShot : BattleVisualEventKind.MeleeAttack,
            attacker.Id, attacker.Position, defender.Position, dmg, isRetaliation ? "RETAL" : ""));

        ApplyDamageToUnit(defender, dmg, out int kills);
        _visualEvents.Enqueue(new(BattleVisualEventKind.DamagePopup, defender.Id, attacker.Position, defender.Position, dmg, kills > 0 ? $"-{kills}" : ""));

        // Life Drain
        if ((attacker.Definition.Abilities & CreatureAbility.LifeDrain) != 0 && dmg > 0)
            HealUnit(attacker, Math.Max(1, dmg / 3));

        // Curse Strike
        if ((attacker.Definition.Abilities & CreatureAbility.CurseStrike) != 0 && defender.IsAlive)
            defender.CurseRounds = Math.Max(defender.CurseRounds, 2);

        string actionId = isRetaliation ? "membalas" : (ranged ? "menembak" : "menyerang");
        string actionEn = isRetaliation ? "retaliates against" : (ranged ? "shoots" : "strikes");
        string luckSuffixId = lucky ? " [SERANGAN BERUNTUNG x2!]" : "";
        string luckSuffixEn = lucky ? " [LUCKY STRIKE x2!]" : "";

        Log(new($"{attacker.Definition.Name.Id} {actionId} {defender.Definition.Name.Id}: {dmg} dmg ({kills} gugur){luckSuffixId}",
                $"{attacker.Definition.Name.En} {actionEn} {defender.Definition.Name.En}: {dmg} dmg ({kills} slain){luckSuffixEn}"));
    }

    private (int min, int max) CalculateDamageRange(BattleUnit attacker, BattleUnit defender, bool ranged, int chargeHexes)
    {
        int atk = attacker.Definition.Attack + (attacker.Side == 0
            ? AttackerHero.EffectiveAttack + RelationshipAttackBonus + DynastyStatBonus
            : (DefenderHero?.EffectiveAttack ?? 0));
        int def = defender.Definition.Defense + (defender.Side == 0
            ? AttackerHero.EffectiveDefense + DynastyStatBonus
            : (DefenderHero?.EffectiveDefense ?? 0));

        if (defender.IsDefending) def = (int)(def * 1.25f) + 2;
        if ((defender.Definition.Abilities & CreatureAbility.ShieldWall) != 0) def += 2;

        float mod = atk >= def
            ? 1f + Math.Min(3.0f, (atk - def) * 0.05f)
            : 1f / (1f + Math.Min(2.3f, (def - atk) * 0.04f));

        if (!ranged && attacker.Definition.IsRanged && (attacker.Definition.Abilities & CreatureAbility.RangedNoMeleePenalty) == 0)
            mod *= 0.5f;

        if ((attacker.Definition.Abilities & CreatureAbility.ChargeBonus) != 0 && chargeHexes > 0)
            mod *= 1f + chargeHexes * 0.08f;

        if (defender.ShieldRounds > 0) mod *= 0.70f;
        if (attacker.HasteRounds > 0) mod *= 1.15f;

        int min = Math.Max(1, (int)MathF.Round(attacker.Count * attacker.Definition.MinDamage * mod));
        int max = Math.Max(min, (int)MathF.Round(attacker.Count * attacker.Definition.MaxDamage * mod));
        return (min, max);
    }

    private void ApplySpellDamage(BattleUnit target, int rawDamage, SpellDefinition spell)
    {
        int dmg = rawDamage;
        if ((target.Definition.Abilities & CreatureAbility.MagicResist) != 0)
            dmg = (int)(dmg * 0.7f);

        ApplyDamageToUnit(target, dmg, out int kills);
        _visualEvents.Enqueue(new(BattleVisualEventKind.SpellCast, "hero", target.Position, target.Position, dmg, spell.Id));
        _visualEvents.Enqueue(new(BattleVisualEventKind.DamagePopup, target.Id, target.Position, target.Position, dmg, kills > 0 ? $"-{kills}" : ""));
        Log(new($"{spell.Name.Id} menghantam {target.Definition.Name.Id}: {dmg} dmg ({kills} gugur)!",
                $"{spell.Name.En} blasts {target.Definition.Name.En}: {dmg} dmg ({kills} slain)!"));
    }

    private void ApplyDamageToUnit(BattleUnit target, int dmg, out int kills)
    {
        int beforeCount = target.Count;
        int totalHp = target.TotalHpRemaining - dmg;
        if (totalHp <= 0)
        {
            target.Count = 0;
            target.CurrentUnitHp = 0;
            kills = beforeCount;
            _turnQueue.Remove(target);
        }
        else
        {
            int maxHp = target.Definition.MaxHp;
            target.Count = (totalHp + maxHp - 1) / maxHp;
            int rem = totalHp % maxHp;
            target.CurrentUnitHp = rem == 0 ? maxHp : rem;
            kills = beforeCount - target.Count;
        }

        if (target.Side == 1)
            TotalXpEarned += Math.Max(1, dmg / 2);

        // Colossal Boss phase shift trigger!
        if (target.IsColossal && target.IsAlive)
        {
            float hpRatio = target.TotalHpRemaining / (float)Math.Max(1, target.MaxTotalHp);
            int newPhase = hpRatio <= 0.34f ? 3 : hpRatio <= 0.67f ? 2 : 1;
            if (newPhase > target.BossPhase)
            {
                target.BossPhase = newPhase;
                target.HasteRounds = Math.Max(target.HasteRounds, 2);
                _visualEvents.Enqueue(new(BattleVisualEventKind.BossPhaseShift, target.Id, target.Position, target.Position, newPhase, $"PHASE {newPhase}"));
                Log(new($"PERINGATAN! {target.Definition.Name.Id} memasuki Fase {newPhase} — aura gerhana memuncak!",
                        $"WARNING! {target.Definition.Name.En} enters Phase {newPhase} — eclipse fury surges!"));
            }
        }
    }

    private void HealUnit(BattleUnit target, int amount)
    {
        int maxTotal = target.MaxTotalHp;
        int newTotal = Math.Min(maxTotal, target.TotalHpRemaining + amount);
        int maxHp = target.Definition.MaxHp;
        target.Count = Math.Max(1, (newTotal + maxHp - 1) / maxHp);
        int rem = newTotal % maxHp;
        target.CurrentUnitHp = rem == 0 ? maxHp : rem;
        _visualEvents.Enqueue(new(BattleVisualEventKind.HealPopup, target.Id, target.Position, target.Position, amount, "HEAL"));
        Log(new($"{target.Definition.Name.Id} pulih +{amount} HP!", $"{target.Definition.Name.En} heals +{amount} HP!"));
    }

    private static int EstimateKills(BattleUnit defender, int dmg)
    {
        int remaining = defender.TotalHpRemaining - dmg;
        if (remaining <= 0) return defender.Count;
        int maxHp = defender.Definition.MaxHp;
        int newCount = (remaining + maxHp - 1) / maxHp;
        return Math.Max(0, defender.Count - newCount);
    }

    private void FinishUnitTurn(BattleUnit unit)
    {
        unit.HasActedThisRound = true;
        _turnQueue.Remove(unit);
        if (_turnQueue.Count == 0)
        {
            StartNextRound();
        }
    }

    private void StartNextRound()
    {
        Round++;
        SpellCastThisRoundByAttacker = false;
        for (int i = 0; i < _units.Count; i++)
        {
            var u = _units[i];
            if (!u.IsAlive) continue;
            u.RetaliationAvailable = true;
            u.HasActedThisRound = false;
            u.HasWaited = false;
            u.IsDefending = false;
            if (u.ShieldRounds > 0) u.ShieldRounds--;
            if (u.BlessRounds > 0) u.BlessRounds--;
            if (u.HasteRounds > 0) u.HasteRounds--;
            if (u.SlowRounds > 0) u.SlowRounds--;
            if (u.CurseRounds > 0) u.CurseRounds--;
        }
        RebuildTurnQueue();
    }

    private void RebuildTurnQueue()
    {
        _turnQueue.Clear();
        for (int i = 0; i < _units.Count; i++)
        {
            if (_units[i].IsAlive) _turnQueue.Add(_units[i]);
        }
        _turnQueue.Sort((a, b) =>
        {
            int cmp = b.EffectiveSpeed.CompareTo(a.EffectiveSpeed);
            if (cmp != 0) return cmp;
            return a.Side.CompareTo(b.Side);
        });
    }

    private void CheckOutcome()
    {
        bool anyAttacker = _units.Any(u => u.Side == 0 && u.IsAlive);
        bool anyDefender = _units.Any(u => u.Side == 1 && u.IsAlive);
        if (!anyDefender)
        {
            Outcome = BattleOutcome.AttackerVictory;
            Log(new($"KEMENANGAN! Pasukan {AttackerHero.Name} menguasai medan perang! (+{TotalXpEarned} XP)",
                    $"VICTORY! {AttackerHero.Name}'s army triumphs! (+{TotalXpEarned} XP)"));
        }
        else if (!anyAttacker)
        {
            Outcome = BattleOutcome.DefenderVictory;
            Log(new($"Pasukan {AttackerHero.Name} kalah dalam pertempuran.",
                    $"{AttackerHero.Name}'s forces have fallen."));
        }
    }

    private bool CanOccupy(BattleUnit mover, HexCoord hex)
    {
        if (!hex.IsInBounds() || IsObstacle(hex)) return false;
        var occupant = GetUnitAt(hex);
        if (occupant != null && occupant != mover) return false;
        if (mover.Definition.FootprintHexes > 1)
        {
            var tail = new HexCoord(hex.Col + (mover.Side == 1 ? 1 : -1), hex.Row);
            if (!tail.IsInBounds() || IsObstacle(tail)) return false;
            var tailOcc = GetUnitAt(tail);
            if (tailOcc != null && tailOcc != mover) return false;
        }
        return true;
    }

    private void PlaceObstacles()
    {
        Array.Clear(_obstacles);
        // Place 6 tasteful tactical obstacles (banyan roots / candi pillars) in the middle columns
        int count = IsColossalBossBattle ? 4 : 6;
        for (int i = 0; i < count; i++)
        {
            int c = _rng.Next(4, Cols - 4);
            int r = _rng.Next(1, Rows - 1);
            _obstacles[r * Cols + c] = true;
        }
    }

    private void SpawnArmy(IReadOnlyList<CreatureStack> stacks, int side)
    {
        bool hasColossal = stacks.Any(s => s.Count > 0 && s.Definition.FootprintHexes > 1);
        int[] rows = hasColossal ? [5, 2, 8, 1, 9, 3, 7] : [1, 3, 5, 7, 9, 2, 8];
        int rowCursor = 0;

        for (int i = 0; i < stacks.Count && rowCursor < rows.Length; i++)
        {
            var s = stacks[i];
            if (s.Count <= 0) continue;
            var def = s.Definition;
            int row = def.FootprintHexes > 1 ? 5 : rows[rowCursor++];
            if (def.FootprintHexes == 1 && hasColossal && row == 5 && rowCursor < rows.Length)
                row = rows[rowCursor++];

            int col = side == 0 ? 1 : (def.FootprintHexes > 1 ? Cols - 3 : Cols - 2);
            _units.Add(new BattleUnit
            {
                Id = $"u_{side}_{i}_{def.Id}",
                Definition = def,
                Side = side,
                Position = new HexCoord(col, row),
                InitialCount = s.Count,
                Count = s.Count,
                CurrentUnitHp = def.MaxHp,
                ShotsLeft = def.Shots
            });
        }
    }

    private HexCoord? FindOpenSpawnHex(int side)
    {
        int startCol = side == 0 ? 2 : Cols - 3;
        for (int r = 1; r < Rows - 1; r++)
        {
            var h = new HexCoord(startCol, r);
            if (!IsObstacle(h) && GetUnitAt(h) == null) return h;
        }
        return null;
    }

    private void Log(LocalizedText text)
    {
        _combatLog.Add(text);
        if (_combatLog.Count > 60) _combatLog.RemoveAt(0);
    }
}
