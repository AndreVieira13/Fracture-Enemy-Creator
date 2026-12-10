using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using EnemyCreator.Models;

namespace EnemyCreator.ViewModels;

public sealed class StatPrioritySlot : ObservableBase
{
    private int _rank;
    private AbilityStat _stat;
    private int _percentage;

    public StatPrioritySlot(int rank, AbilityStat stat, int percentage)
    {
        _rank = rank;
        _stat = stat;
        _percentage = percentage;
    }

    public int Rank { get => _rank; set { if (SetField(ref _rank, value)) OnPropertyChanged(nameof(RankLabel)); } }
    public AbilityStat Stat { get => _stat; set => SetField(ref _stat, value); }
    public int Percentage { get => _percentage; set { if (SetField(ref _percentage, value)) OnPropertyChanged(nameof(PercentLabel)); } }

    public string RankLabel => Rank switch
    {
        1 => "1st",
        2 => "2nd",
        3 => "3rd",
        _ => $"{Rank}th"
    };

    public string PercentLabel => $"{Percentage}%";
}

public sealed class MainViewModel : ObservableBase
{
    private EnemyTier _selectedTier = EnemyTier.Elite;
    private int _level = 10;
    private AscensionTier _selectedAscension = AscensionTier.None;
    private int _partySize = 4;
    private bool _largePartyMinionOption;
    private bool _includeAscendedFlatHpBonus;
    private PersonalityCurveInfo _selectedCurve = FractureCatalog.GetCurve(PersonalityCurve.Linear);
    private StatOrderPreset _selectedStatOrderPreset = FractureCatalog.StatOrderPresets[0];
    private AbilityStat _primaryAttackStat = AbilityStat.STR;
    private AbilityStat _castingStat = AbilityStat.WIS;
    private int _primaryDieSides = 8;
    private bool _heavyJuggernautEnabled;
    private int _droppedAttacks = 1;
    private PowerTagPreset _selectedPowerTagExample = FractureCatalog.PowerTags[4];

    private string _markdownPreview = string.Empty;
    private string _statusMessage = "Base values auto-filled from Fracture rules. Edit any field freely.";

    public MainViewModel()
    {
        Enemy = new EnemyBlueprint { Name = "Iron Vanguard" };
        HookEnemyNotifications();

        for (var i = 0; i < 6; i++)
        {
            StatPrioritySlots.Add(new StatPrioritySlot(
                i + 1,
                _selectedStatOrderPreset.Order[i],
                _selectedCurve.Percentages[i]));
        }

        // Commands
        GenerateAllCommand = new RelayCommand(GenerateAllFromRules);
        RecalcStatsOnlyCommand = new RelayCommand(RecalculateStatsFromCurve);
        RecalcHpOnlyCommand = new RelayCommand(RecalculateHpFromRules);
        SyncDerivedFromStatsCommand = new RelayCommand(SyncDerivedFieldsFromCurrentStats);

        MovePriorityUpCommand = new RelayCommand(MovePriorityUp);
        MovePriorityDownCommand = new RelayCommand(MovePriorityDown);

        AddPassiveCommand = new RelayCommand(() => Enemy.Passives.Add(new PassiveEntry { Title = "New Passive", Description = "Describe the passive trait." }));
        ClearPowerTagCommand = new RelayCommand(ClearPowerTag);
        AddDismembermentPassiveCommand = new RelayCommand(AddDismembermentPassive);
        AddAscensionPassivesCommand = new RelayCommand(AddAscensionTierPassives);
        AddThroneRulesCommand = new RelayCommand(AddThronePassives);
        RemovePassiveCommand = new RelayCommand(p => { if (p is PassiveEntry item) Enemy.Passives.Remove(item); });

        AddMeleeAttackCommand = new RelayCommand(() => AddScaledAttack(isRanged: false));
        AddRangedAttackCommand = new RelayCommand(() => AddScaledAttack(isRanged: true));
        RemoveAttackCommand = new RelayCommand(p => { if (p is AttackEntry item) Enemy.Attacks.Remove(item); });

        AddManifestationTemplateCommand = new RelayCommand(AddManifestationFromTemplate);
        AddBlankManifestationCommand = new RelayCommand(() => Enemy.Manifestations.Add(new ManifestationEntry
        {
            ActionType = "Action",
            Name = "Custom Manifestation",
            TagSubtitle = "Custom",
            UsageLimit = "Recharge 5-6",
            Description = "Describe the effect and saving throw."
        }));
        AddAscensionBlueprintsCommand = new RelayCommand(AddAscensionBlueprintManifestations);
        RemoveManifestationCommand = new RelayCommand(p => { if (p is ManifestationEntry item) Enemy.Manifestations.Remove(item); });

        AddDefensiveActionCommand = new RelayCommand(() => Enemy.DefensiveActions.Add(new DefensiveActionEntry
        {
            Name = "Custom Defense",
            RollBonus = Enemy.DexMod + Enemy.CombatFocus,
            StatNote = $"{Enemy.DexModText} DEX" + (Enemy.CombatFocus > 0 ? $", +{Enemy.CombatFocus} Combat Focus" : ""),
            Description = "against the margin table."
        }));
        RemoveDefensiveActionCommand = new RelayCommand(p => { if (p is DefensiveActionEntry item) Enemy.DefensiveActions.Remove(item); });

        AddReactionCommand = new RelayCommand(() => Enemy.Reactions.Add(new ReactionEntry
        {
            Name = "Opportunity Strike",
            Description = "When a hostile creature within reach triggers this reaction, make one standard attack."
        }));
        RemoveReactionCommand = new RelayCommand(p => { if (p is ReactionEntry item) Enemy.Reactions.Remove(item); });

        // Seed initial Power Tag example (freely editable or clearable)
        Enemy.PowerTagName = _selectedPowerTagExample.Name;
        Enemy.PowerTagDamageType = _selectedPowerTagExample.DamageType;
        Enemy.PowerTagPassiveTitle = _selectedPowerTagExample.PassiveTitle;
        Enemy.PowerTagPassiveDescription = _selectedPowerTagExample.PassiveDescription;

        GenerateAllFromRules();
    }

    public EnemyBlueprint Enemy { get; }

    public IReadOnlyList<EnemyTier> Tiers { get; } = Enum.GetValues<EnemyTier>();
    public IReadOnlyList<AscensionTier> AscensionTiers { get; } = Enum.GetValues<AscensionTier>();
    public IReadOnlyList<PersonalityCurveInfo> Curves => FractureCatalog.Curves;
    public IReadOnlyList<StatOrderPreset> StatOrderPresets => FractureCatalog.StatOrderPresets;
    public IReadOnlyList<AbilityStat> AllStats { get; } = Enum.GetValues<AbilityStat>();
    public IReadOnlyList<AbilityStat> CastingStats { get; } = [AbilityStat.INT, AbilityStat.WIS, AbilityStat.CHA];
    public IReadOnlyList<int> DiceSidesOptions => FractureCatalog.StandardDiceSides;
    public IReadOnlyList<PowerTagPreset> PowerTagExamples => FractureCatalog.PowerTags;
    public IReadOnlyList<DamageTypeOption> DamageTypeOptions => FractureCatalog.DamageTypeOptions;
    public IReadOnlyList<string> AttackKinds { get; } =
    [
        "Melee Weapon Attack",
        "Ranged Weapon Attack",
        "Melee Spell Attack",
        "Ranged Spell Attack"
    ];
    public IReadOnlyList<string> ActionTypeOptions { get; } =
    [
        "Action",
        "Bonus Action",
        "Free Action",
        "Reaction",
        "Passive"
    ];
    public IReadOnlyList<string> UsageLimitOptions { get; } =
    [
        "At-Will",
        "Recharge 4-6",
        "Recharge 5-6",
        "Recharge 6",
        "1/Encounter",
        "2/Encounter",
        "3/Encounter"
    ];

    public ObservableCollection<StatPrioritySlot> StatPrioritySlots { get; } = [];

    public RelayCommand GenerateAllCommand { get; }
    public RelayCommand RecalcStatsOnlyCommand { get; }
    public RelayCommand RecalcHpOnlyCommand { get; }
    public RelayCommand SyncDerivedFromStatsCommand { get; }
    public RelayCommand MovePriorityUpCommand { get; }
    public RelayCommand MovePriorityDownCommand { get; }

    public RelayCommand AddPassiveCommand { get; }
    public RelayCommand ClearPowerTagCommand { get; }
    public RelayCommand AddDismembermentPassiveCommand { get; }
    public RelayCommand AddAscensionPassivesCommand { get; }
    public RelayCommand AddThroneRulesCommand { get; }
    public RelayCommand RemovePassiveCommand { get; }

    public RelayCommand AddMeleeAttackCommand { get; }
    public RelayCommand AddRangedAttackCommand { get; }
    public RelayCommand RemoveAttackCommand { get; }

    public RelayCommand AddManifestationTemplateCommand { get; }
    public RelayCommand AddBlankManifestationCommand { get; }
    public RelayCommand AddAscensionBlueprintsCommand { get; }
    public RelayCommand RemoveManifestationCommand { get; }

    public RelayCommand AddDefensiveActionCommand { get; }
    public RelayCommand RemoveDefensiveActionCommand { get; }

    public RelayCommand AddReactionCommand { get; }
    public RelayCommand RemoveReactionCommand { get; }

    public EnemyTier SelectedTier
    {
        get => _selectedTier;
        set
        {
            if (SetField(ref _selectedTier, value))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public int Level
    {
        get => _level;
        set
        {
            var clamped = Math.Clamp(value, 1, 20);
            if (SetField(ref _level, clamped))
            {
                if (clamped < 20 && _selectedAscension != AscensionTier.None)
                {
                    _selectedAscension = AscensionTier.None;
                    OnPropertyChanged(nameof(SelectedAscension));
                }
                OnPropertyChanged(nameof(CanSelectAscension));
                OnPropertyChanged(nameof(EffectiveLevel));
                OnPropertyChanged(nameof(LevelDisplaySummary));
                NotifyRuleSummaries();
            }
        }
    }

    public bool CanSelectAscension => Level == 20;

    public int EffectiveLevel => EnemyFormulaEngine.GetEffectiveLevel(Level, SelectedAscension);

    public string LevelDisplaySummary =>
        SelectedAscension == AscensionTier.None
            ? $"Level {Level}"
            : $"Level 20 + {SelectedAscension} (Effective Lvl {EffectiveLevel})";

    public AscensionTier SelectedAscension
    {
        get => _selectedAscension;
        set
        {
            var effective = Level == 20 ? value : AscensionTier.None;
            if (SetField(ref _selectedAscension, effective))
            {
                OnPropertyChanged(nameof(EffectiveLevel));
                OnPropertyChanged(nameof(LevelDisplaySummary));
                NotifyRuleSummaries();
            }
        }
    }

    public int PartySize
    {
        get => _partySize;
        set
        {
            var clamped = Math.Clamp(value, 1, 12);
            if (SetField(ref _partySize, clamped))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public bool LargePartyMinionOption
    {
        get => _largePartyMinionOption;
        set
        {
            if (SetField(ref _largePartyMinionOption, value))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public bool IncludeAscendedFlatHpBonus
    {
        get => _includeAscendedFlatHpBonus;
        set
        {
            if (SetField(ref _includeAscendedFlatHpBonus, value))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public PersonalityCurveInfo SelectedCurve
    {
        get => _selectedCurve;
        set
        {
            if (SetField(ref _selectedCurve, value))
            {
                UpdatePriorityPercentages();
                NotifyRuleSummaries();
            }
        }
    }

    public StatOrderPreset SelectedStatOrderPreset
    {
        get => _selectedStatOrderPreset;
        set
        {
            if (SetField(ref _selectedStatOrderPreset, value))
            {
                for (var i = 0; i < 6; i++)
                {
                    StatPrioritySlots[i].Stat = value.Order[i];
                }
                PrimaryAttackStat = value.Order[0];
                CastingStat = PickDefaultCastingStat(value.Order);
                NotifyRuleSummaries();
            }
        }
    }

    public AbilityStat PrimaryAttackStat
    {
        get => _primaryAttackStat;
        set
        {
            if (SetField(ref _primaryAttackStat, value))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public AbilityStat CastingStat
    {
        get => _castingStat;
        set
        {
            var valid = value is AbilityStat.INT or AbilityStat.WIS or AbilityStat.CHA
                ? value
                : AbilityStat.WIS;
            if (SetField(ref _castingStat, valid))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public int PrimaryDieSides
    {
        get => _primaryDieSides;
        set
        {
            if (SetField(ref _primaryDieSides, value))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public bool HeavyJuggernautEnabled
    {
        get => _heavyJuggernautEnabled;
        set
        {
            if (SetField(ref _heavyJuggernautEnabled, value))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public int DroppedAttacks
    {
        get => _droppedAttacks;
        set
        {
            var clamped = Math.Clamp(value, 1, 2);
            if (SetField(ref _droppedAttacks, clamped))
            {
                NotifyRuleSummaries();
            }
        }
    }

    public PowerTagPreset SelectedPowerTagExample
    {
        get => _selectedPowerTagExample;
        set
        {
            if (SetField(ref _selectedPowerTagExample, value) && value is not null)
            {
                if (value.Name == "None")
                {
                    ClearPowerTag();
                }
                else
                {
                    PowerTagName = value.Name;
                    PowerTagDamageType = value.DamageType;
                    PowerTagPassiveTitle = value.PassiveTitle;
                    PowerTagPassiveDescription = value.PassiveDescription;
                }
            }
        }
    }

    public string PowerTagName
    {
        get => Enemy.PowerTagName;
        set
        {
            if (Enemy.PowerTagName != value)
            {
                Enemy.PowerTagName = value;
                OnPropertyChanged();
            }
        }
    }

    public string PowerTagDamageType
    {
        get => Enemy.PowerTagDamageType;
        set
        {
            if (Enemy.PowerTagDamageType != value)
            {
                Enemy.PowerTagDamageType = value;
                OnPropertyChanged();
            }
        }
    }

    public string PowerTagPassiveTitle
    {
        get => Enemy.PowerTagPassiveTitle;
        set
        {
            if (Enemy.PowerTagPassiveTitle != value)
            {
                Enemy.PowerTagPassiveTitle = value;
                OnPropertyChanged();
            }
        }
    }

    public string PowerTagPassiveDescription
    {
        get => Enemy.PowerTagPassiveDescription;
        set
        {
            if (Enemy.PowerTagPassiveDescription != value)
            {
                Enemy.PowerTagPassiveDescription = value;
                OnPropertyChanged();
            }
        }
    }

    public string MarkdownPreview
    {
        get => _markdownPreview;
        private set => SetField(ref _markdownPreview, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    // Live Rule Guide Readouts
    public int RecommendedStatPool => EnemyFormulaEngine.GetTotalStatPool(SelectedTier, EffectiveLevel);
    public int StatCap => EnemyFormulaEngine.GetStatCap(EffectiveLevel, SelectedAscension);

    public string StatPoolSummary =>
        $"Current Sum: {Enemy.TotalStatSum} / {RecommendedStatPool} Pool  ·  Floor: 6  ·  Cap: {StatCap}";

    public HpCalculationResult CurrentHpFormula =>
        EnemyFormulaEngine.CalculateHp(SelectedTier, EffectiveLevel, SelectedAscension, PartySize, LargePartyMinionOption, IncludeAscendedFlatHpBonus);

    public string HpFormulaSummary => CurrentHpFormula.Breakdown;

    public DefensePoolRecommendation DefenseRecommendation => EnemyFormulaEngine.GetDefensePool(SelectedTier);

    public string DefensePoolSummary =>
        $"Current Total: {Enemy.TotalDefensePool:0.#}%  (Recommended for {SelectedTier}: {DefenseRecommendation.RangeLabel}, max 50% per stat)";

    public AttackScalingResult CurrentAttackScaling =>
        EnemyFormulaEngine.GetAttackScaling(
            SelectedTier,
            EffectiveLevel,
            SelectedAscension,
            Enemy.GetStatModifier(PrimaryAttackStat),
            Enemy.ProficiencyBonus,
            HeavyJuggernautEnabled,
            DroppedAttacks);

    public string AttackScalingSummary
    {
        get
        {
            var s = CurrentAttackScaling;
            var avg = EnemyFormulaEngine.CalculateAverageDamage(s.EffectiveDiceCount, PrimaryDieSides, s.DamageModifier);
            var modNote = s.ModifierMultiplier > 1 ? $" ({s.ModifierMultiplier}× {PrimaryAttackStat})" : $" ({PrimaryAttackStat})";
            var jugNote = s.DroppedAttacks > 0 ? $" · Heavy Juggernaut (-{s.DroppedAttacks} hit)" : "";
            return $"{s.EffectiveAttacks} Hit(s)/Turn · Hit {EnemyFormulaEngine.FormatSigned(s.HitBonus)} · {avg} ({s.EffectiveDiceCount}d{PrimaryDieSides} {FormatBonusInFormula(s.DamageModifier)}){modNote}{jugNote}";
        }
    }

    public string ManifestationGuidance
    {
        get
        {
            var count = EnemyFormulaEngine.GetRecommendedManifestationCount(SelectedTier);
            var dc = EnemyFormulaEngine.GetSaveDc(Enemy.ProficiencyBonus, Enemy.GetStatModifier(CastingStat));
            return SelectedTier switch
            {
                EnemyTier.Minion => $"Minion rule: 1 Power Tag + 0 Manifestations (Save DC {dc} if added).",
                EnemyTier.Intermediary => $"Intermediary: 1 Power Tag + 0–1 Manifestation (Save DC {dc}).",
                EnemyTier.Elite => $"Elite: 1 Power Tag + 1 tactical Manifestation (Save DC {dc}).",
                EnemyTier.Boss => $"Boss: 1 Power Tag + 3 Manifestations — Damage (Recharge 4-6), Buff (Bonus), Support (Save DC {dc}).",
                EnemyTier.Eminence => $"Eminence: 1 Power Tag + 3 Manifestations + Lingering AOE / Throne rules (Save DC {dc}).",
                _ => $"Recommended: {count} Manifestation(s) (Save DC {dc})."
            };
        }
    }

    public string DiminishingGuidance => EnemyFormulaEngine.GetDiminishingDifficulty(SelectedTier).Summary;

    public void GenerateAllFromRules()
    {
        // 1. HP
        var hp = CurrentHpFormula;
        Enemy.MaxHp = hp.FinalHp;

        // 2. Defenses (PR / ER / MR)
        var defPool = DefenseRecommendation;
        Enemy.PhysicalReduction = defPool.DefaultPR;
        Enemy.ElementalReduction = defPool.DefaultER;
        Enemy.MagicReduction = defPool.DefaultMR;
        Enemy.Speed = SelectedTier switch
        {
            EnemyTier.Minion => "30 ft",
            EnemyTier.Intermediary => "30 ft",
            EnemyTier.Elite => "35 ft",
            EnemyTier.Boss => "40 ft",
            EnemyTier.Eminence => "50 ft",
            _ => "30 ft"
        };

        // 3. Proficiency & Combat Focus
        Enemy.ProficiencyBonus = EnemyFormulaEngine.GetProficiencyBonus(EffectiveLevel);
        Enemy.CombatFocus = EnemyFormulaEngine.GetCombatFocus(SelectedTier);

        // 4. Ability Scores (Step 1 & 2 + Overflow Rule)
        var order = StatPrioritySlots.Select(s => s.Stat).ToList();
        var generatedStats = EnemyFormulaEngine.GenerateStats(
            SelectedTier, EffectiveLevel, SelectedAscension, SelectedCurve.Curve, order);

        Enemy.Str = generatedStats[AbilityStat.STR];
        Enemy.Dex = generatedStats[AbilityStat.DEX];
        Enemy.Con = generatedStats[AbilityStat.CON];
        Enemy.Int = generatedStats[AbilityStat.INT];
        Enemy.Wis = generatedStats[AbilityStat.WIS];
        Enemy.Cha = generatedStats[AbilityStat.CHA];

        // 5. Saving Throws & Skills
        SyncSavingThrowsAndSkills();

        // 6. Passives (Innate Power Tag renders live from Enemy.PowerTag* fields)
        Enemy.Passives.Clear();
        if (SelectedTier is EnemyTier.Elite or EnemyTier.Boss or EnemyTier.Eminence)
        {
            AddDismembermentPassive();
        }
        if (SelectedAscension != AscensionTier.None)
        {
            AddAscensionTierPassives();
        }
        if (SelectedTier == EnemyTier.Eminence)
        {
            Enemy.Passives.Add(new PassiveEntry
            {
                Title = "Eminence Lingering Presence",
                Description = "Can maintain a Lingering Area of Effect Manifestation without spending an action on subsequent turns."
            });
        }

        // Diminishing Difficulty
        var dim = EnemyFormulaEngine.GetDiminishingDifficulty(SelectedTier);
        Enemy.DiminishingDifficultyNote = $"Repeated saving throws or breakout checks against ongoing/re-applied status effects gain {dim.Summary}.";
        Enemy.IncludeDiminishingDifficultyNote = true;

        // 7. Attacks & Multiattack
        var scaling = CurrentAttackScaling;
        Enemy.ActionsHeaderNote = scaling.DroppedAttacks > 0
            ? $"{scaling.EffectiveAttacks} {(scaling.EffectiveAttacks == 1 ? "Hit" : "Hits")} per Turn — Heavy Juggernaut Rule"
            : $"{scaling.EffectiveAttacks} {(scaling.EffectiveAttacks == 1 ? "Hit" : "Hits")} per Turn";

        var primaryWeaponName = GetDefaultWeaponName(PrimaryAttackStat);
        Enemy.MultiattackText = scaling.EffectiveAttacks >= 2
            ? $"Makes {NumberToWord(scaling.EffectiveAttacks)} attacks with **{primaryWeaponName}**."
            : string.Empty;

        Enemy.Attacks.Clear();
        AddScaledAttack(isRanged: PrimaryAttackStat is AbilityStat.INT or AbilityStat.WIS or AbilityStat.CHA, customName: primaryWeaponName);

        // 8. Manifestations
        Enemy.Manifestations.Clear();
        Enemy.IncludeManifestationsNoneNote = SelectedTier == EnemyTier.Minion;
        if (SelectedTier == EnemyTier.Elite)
        {
            AddManifestationFromTemplate(ManifestationTemplateKind.AoeBreaker);
        }
        else if (EnemyFormulaEngine.IsBossLike(SelectedTier))
        {
            AddManifestationFromTemplate(ManifestationTemplateKind.AoeBreaker);
            AddManifestationFromTemplate(ManifestationTemplateKind.BuffBonusAction);
            AddManifestationFromTemplate(ManifestationTemplateKind.HealRecharge);
        }

        // 9. Defensive Actions (Dodge / Block / Counterattack)
        RebuildDefensiveActions();

        // 10. Reactions & Boss Action Economy
        Enemy.Reactions.Clear();
        var firstAtk = Enemy.Attacks.FirstOrDefault();
        var reactionHit = firstAtk is not null
            ? $"**{firstAtk.Name}** ({firstAtk.HitBonusDisplay} to hit, `{firstAtk.DiceFormula}` {firstAtk.DamageType} damage)"
            : "one standard attack";
        Enemy.Reactions.Add(new ReactionEntry
        {
            Name = "Opportunistic Strike (1/Round)",
            Description = $"When a hostile creature within reach moves out of reach, stands up from Prone, or misses an attack, make one immediate {reactionHit}."
        });

        Enemy.LegendaryReactionsCount = EnemyFormulaEngine.GetDefaultLegendaryReactions(SelectedTier, EffectiveLevel);
        Enemy.LegendaryReactionsText = Enemy.LegendaryReactionsCount > 0
            ? "At the end of another creature's turn—or in response to a battlefield trigger (such as an enemy casting a spell, missing an attack, or moving within reach)—spend a Legendary Reaction to execute one standard attack, reposition, or trigger an available Manifestation. Unused Reactions reset at the start of its turn."
            : string.Empty;

        Enemy.LegendaryResistancesCount = EnemyFormulaEngine.GetDefaultLegendaryResistances(SelectedTier, EffectiveLevel);
        Enemy.LegendaryResistancesText = Enemy.LegendaryResistancesCount > 0
            ? "When it fails a saving throw or breakout check against a spell, condition, or control effect, it can choose to succeed instead."
            : string.Empty;

        NotifyRuleSummaries();
        RefreshMarkdown();
        StatusMessage = $"Generated base values for {LevelDisplaySummary} {SelectedTier}. All fields can now be edited freely.";
    }

    private void RecalculateStatsFromCurve()
    {
        var order = StatPrioritySlots.Select(s => s.Stat).ToList();
        var generated = EnemyFormulaEngine.GenerateStats(
            SelectedTier, EffectiveLevel, SelectedAscension, SelectedCurve.Curve, order);

        Enemy.Str = generated[AbilityStat.STR];
        Enemy.Dex = generated[AbilityStat.DEX];
        Enemy.Con = generated[AbilityStat.CON];
        Enemy.Int = generated[AbilityStat.INT];
        Enemy.Wis = generated[AbilityStat.WIS];
        Enemy.Cha = generated[AbilityStat.CHA];

        SyncDerivedFieldsFromCurrentStats();
        StatusMessage = $"Regenerated 6 stats using {SelectedCurve.Name} curve ({RecommendedStatPool} pool, cap {StatCap}).";
    }

    private void RecalculateHpFromRules()
    {
        Enemy.MaxHp = CurrentHpFormula.FinalHp;
        RefreshMarkdown();
        StatusMessage = $"Updated Max HP to {Enemy.MaxHp:N0} ({CurrentHpFormula.Breakdown}).";
    }

    private void SyncDerivedFieldsFromCurrentStats()
    {
        Enemy.ProficiencyBonus = EnemyFormulaEngine.GetProficiencyBonus(EffectiveLevel);
        Enemy.CombatFocus = EnemyFormulaEngine.GetCombatFocus(SelectedTier);
        SyncSavingThrowsAndSkills();
        RebuildDefensiveActions();

        var scaling = CurrentAttackScaling;
        foreach (var atk in Enemy.Attacks)
        {
            atk.HitBonus = scaling.HitBonus;
            atk.DiceCount = scaling.EffectiveDiceCount;
            atk.DamageBonus = scaling.DamageModifier;
        }

        NotifyRuleSummaries();
        RefreshMarkdown();
        StatusMessage = "Synced Saving Throws, Skills, Defensive Actions, and Attack bonuses from current stats.";
    }

    private void SyncSavingThrowsAndSkills()
    {
        var ranked = new[]
        {
            (Stat: AbilityStat.STR, Score: Enemy.Str, Mod: Enemy.StrMod),
            (Stat: AbilityStat.DEX, Score: Enemy.Dex, Mod: Enemy.DexMod),
            (Stat: AbilityStat.CON, Score: Enemy.Con, Mod: Enemy.ConMod),
            (Stat: AbilityStat.INT, Score: Enemy.Int, Mod: Enemy.IntMod),
            (Stat: AbilityStat.WIS, Score: Enemy.Wis, Mod: Enemy.WisMod),
            (Stat: AbilityStat.CHA, Score: Enemy.Cha, Mod: Enemy.ChaMod)
        }
        .OrderByDescending(x => x.Score)
        .ThenBy(x => StatPrioritySlots.Select(s => s.Stat).ToList().IndexOf(x.Stat))
        .ToList();

        var topTwo = ranked.Take(2).ToList();
        var saves = topTwo.Select(s => $"{s.Stat} {EnemyFormulaEngine.FormatSigned(s.Mod + Enemy.ProficiencyBonus)}");
        Enemy.SavingThrowsText = string.Join(", ", saves);

        // Sensible default skills based on top stats
        var skillList = new List<string>();
        foreach (var s in ranked.Take(3))
        {
            var bonus = EnemyFormulaEngine.FormatSigned(s.Mod + Enemy.ProficiencyBonus);
            switch (s.Stat)
            {
                case AbilityStat.STR: skillList.Add($"Athletics {bonus}"); break;
                case AbilityStat.DEX: skillList.Add($"Acrobatics {bonus}"); skillList.Add($"Stealth {bonus}"); break;
                case AbilityStat.INT: skillList.Add($"Arcana {bonus}"); break;
                case AbilityStat.WIS: skillList.Add($"Perception {bonus}"); break;
                case AbilityStat.CHA: skillList.Add($"Intimidation {bonus}"); break;
                case AbilityStat.CON: skillList.Add($"Endurance {bonus}"); break;
            }
        }
        if (!skillList.Any(s => s.StartsWith("Perception", StringComparison.Ordinal)))
        {
            skillList.Add($"Perception {EnemyFormulaEngine.FormatSigned(Enemy.WisMod + Enemy.ProficiencyBonus)}");
        }
        Enemy.SkillsText = string.Join(", ", skillList.Take(4));
    }

    private void RebuildDefensiveActions()
    {
        Enemy.DefensiveActions.Clear();
        var focus = Enemy.CombatFocus;
        var focusSuffix = focus > 0 ? $", +{focus} Combat Focus" : "";

        var blockStat = Enemy.Str >= Enemy.Con ? AbilityStat.STR : AbilityStat.CON;
        var blockMod = Enemy.GetStatModifier(blockStat);

        var counterStat = Enemy.Dex >= Enemy.Str ? AbilityStat.DEX : AbilityStat.STR;
        var counterMod = Enemy.GetStatModifier(counterStat);

        Enemy.DefensiveActions.Add(new DefensiveActionEntry
        {
            Name = "Dodge",
            RollBonus = Enemy.DexMod + focus,
            StatNote = $"{Enemy.DexModText} DEX{focusSuffix}",
            Description = "against the Dodge margin table."
        });

        Enemy.DefensiveActions.Add(new DefensiveActionEntry
        {
            Name = "Block",
            RollBonus = blockMod + focus,
            StatNote = $"{EnemyFormulaEngine.FormatSigned(blockMod)} {blockStat}{focusSuffix}",
            Description = "against the Block margin table."
        });

        Enemy.DefensiveActions.Add(new DefensiveActionEntry
        {
            Name = "Counterattack",
            RollBonus = counterMod + focus,
            StatNote = $"{EnemyFormulaEngine.FormatSigned(counterMod)} {counterStat}{focusSuffix}",
            Description = "against the Counterattack margin table when targeted by a melee attack."
        });
    }

    private void ClearPowerTag()
    {
        PowerTagName = string.Empty;
        PowerTagPassiveTitle = string.Empty;
        PowerTagPassiveDescription = string.Empty;
    }

    private void AddDismembermentPassive()
    {
        var isAsc4Plus = (int)SelectedAscension >= (int)AscensionTier.TierIV;
        var desc = isAsc4Plus
            ? "As an Ascended IV+ threat, triggers **Dismemberment** on a natural attack roll of `10+` against targets Level 20 or lower (or `18+` otherwise) that beats the target's defensive roll by 10 or more."
            : $"As a{(SelectedTier == EnemyTier.Elite ? "n Elite" : " Boss")}, attacks can inflict **Dismemberment** on a natural attack roll of `18+` that beats the target's defensive roll by 10 or more.";

        Enemy.Passives.Add(new PassiveEntry
        {
            Title = $"{SelectedTier} Status Application",
            Description = desc
        });
    }

    private void AddAscensionTierPassives()
    {
        var currentTierNum = (int)SelectedAscension;
        if (currentTierNum <= 0)
        {
            StatusMessage = "Select an Ascension Tier (I–V) first to add Ascension passives.";
            return;
        }

        foreach (var feat in FractureCatalog.AscensionPassives.Where(f => f.RequiredTier <= currentTierNum))
        {
            if (!Enemy.Passives.Any(p => p.Title == feat.Title))
            {
                Enemy.Passives.Add(new PassiveEntry { Title = feat.Title, Description = feat.Description });
            }
        }
    }

    private void AddThronePassives()
    {
        foreach (var rule in FractureCatalog.ThroneRules)
        {
            if (!Enemy.Passives.Any(p => p.Title == rule.Title))
            {
                Enemy.Passives.Add(new PassiveEntry { Title = rule.Title, Description = rule.Description });
            }
        }
    }

    private void AddScaledAttack(bool isRanged, string? customName = null)
    {
        var scaling = CurrentAttackScaling;
        var dmgType = !string.IsNullOrWhiteSpace(PowerTagDamageType)
            ? PowerTagDamageType.Trim()
            : (isRanged ? "Piercing" : "Slashing");

        var extra = !string.IsNullOrWhiteSpace(PowerTagPassiveTitle)
            ? $"plus **{PowerTagPassiveTitle.Trim()}**"
            : (!string.IsNullOrWhiteSpace(PowerTagName) ? $"plus **{PowerTagName.Trim()}**" : string.Empty);

        var isSpell = PrimaryAttackStat is AbilityStat.INT or AbilityStat.WIS or AbilityStat.CHA;
        var attackKind = isRanged
            ? (isSpell ? "Ranged Spell Attack" : "Ranged Weapon Attack")
            : (isSpell ? "Melee Spell Attack" : "Melee Weapon Attack");

        Enemy.Attacks.Add(new AttackEntry
        {
            Name = customName ?? (isRanged ? "Ranged Strike" : "Melee Strike"),
            AttackKind = attackKind,
            HitBonus = scaling.HitBonus,
            ReachOrRange = isRanged ? "range 60/180 ft., one target" : "reach 5 ft., one target",
            DiceCount = scaling.EffectiveDiceCount,
            DieSides = PrimaryDieSides,
            DamageBonus = scaling.DamageModifier,
            DamageType = dmgType,
            ExtraNote = extra
        });
    }

    private void AddManifestationFromTemplate(object? param)
    {
        if (param is string str && Enum.TryParse<ManifestationTemplateKind>(str, out var parsed))
        {
            AddManifestationFromTemplate(parsed);
        }
        else if (param is ManifestationTemplateKind kind)
        {
            AddManifestationFromTemplate(kind);
        }
    }

    private void AddManifestationFromTemplate(ManifestationTemplateKind kind)
    {
        var singleStrikeDice = EnemyFormulaEngine.GetBaseWeaponDiceCount(SelectedTier, EffectiveLevel);
        var dieSides = Enemy.Attacks.FirstOrDefault()?.DieSides ?? PrimaryDieSides;
        var castMod = Enemy.GetStatModifier(CastingStat);
        var dc = EnemyFormulaEngine.GetSaveDc(Enemy.ProficiencyBonus, castMod);
        var dmgType = !string.IsNullOrWhiteSpace(PowerTagDamageType)
            ? PowerTagDamageType.Trim().ToLowerInvariant()
            : "force";

        ManifestationEntry entry;
        switch (kind)
        {
            case ManifestationTemplateKind.SingleTargetNuke:
            {
                var dice = EnemyFormulaEngine.GetManifestationDice(singleStrikeDice, kind, SelectedTier);
                var bonus = EnemyFormulaEngine.GetManifestationModBonus(castMod, kind);
                var avg = EnemyFormulaEngine.CalculateAverageDamage(dice, dieSides, bonus);
                var hit = EnemyFormulaEngine.FormatSigned(castMod + Enemy.ProficiencyBonus);
                entry = new ManifestationEntry
                {
                    ActionType = "Action",
                    Name = "Focused Burst",
                    TagSubtitle = "Single-Target Nuke",
                    UsageLimit = "Recharge 5-6",
                    Description = $"Unleashes a concentrated strike against one target within 60 ft ({hit} to hit or DC {dc} DEX save), dealing **{avg} ({dice}d{dieSides} {FormatBonusInFormula(bonus)}) {dmgType} damage**."
                };
                break;
            }
            case ManifestationTemplateKind.AoeBreaker:
            {
                var dice = EnemyFormulaEngine.GetManifestationDice(singleStrikeDice, kind, SelectedTier);
                var bonus = EnemyFormulaEngine.GetManifestationModBonus(castMod, kind);
                var avg = EnemyFormulaEngine.CalculateAverageDamage(dice, dieSides, bonus);
                var recharge = EnemyFormulaEngine.IsBossLike(SelectedTier) ? "Recharge 4-6" : "Recharge 5-6";
                entry = new ManifestationEntry
                {
                    ActionType = "Action",
                    Name = "Shattering Wave",
                    TagSubtitle = "AOE Breaker",
                    UsageLimit = recharge,
                    Description = $"All creatures in a 20-foot radius make a **DC {dc} DEX save**, taking **{avg} ({dice}d{dieSides} {FormatBonusInFormula(bonus)}) {dmgType} damage** on a failed save, or half as much on a success."
                };
                break;
            }
            case ManifestationTemplateKind.UltimateSignature:
            {
                var dice = EnemyFormulaEngine.GetManifestationDice(singleStrikeDice, kind, SelectedTier);
                var bonus = EnemyFormulaEngine.GetManifestationModBonus(castMod, kind);
                var avg = EnemyFormulaEngine.CalculateAverageDamage(dice, dieSides, bonus);
                entry = new ManifestationEntry
                {
                    ActionType = "Action",
                    Name = "Cataclysmic Signature",
                    TagSubtitle = "Ultimate / Signature Spell",
                    UsageLimit = "1/Encounter",
                    Description = $"Every creature in a 30-foot radius makes a **DC {dc} DEX save**, taking **{avg} ({dice}d{dieSides} {FormatBonusInFormula(bonus)}) {dmgType} damage** and becoming **Stunned** until the end of its next turn on a failed save, or half damage with no condition on a success."
                };
                break;
            }
            case ManifestationTemplateKind.BuffBonusAction:
                entry = new ManifestationEntry
                {
                    ActionType = "Bonus Action",
                    Name = "Battle Surge",
                    TagSubtitle = "Buff",
                    UsageLimit = "Recharge 5-6",
                    Description = "Without giving up its Attack Action, empowers itself for 2 rounds: gains **+10% PR/MR** and **+15 ft movement speed**."
                };
                break;
            case ManifestationTemplateKind.ControlBonusAction:
                entry = new ManifestationEntry
                {
                    ActionType = "Bonus Action",
                    Name = "Binding Snare",
                    TagSubtitle = "Support / Control",
                    UsageLimit = "Recharge 5-6",
                    Description = $"Targets up to 2 creatures within 30 ft. Each must succeed on a **DC {dc} STR save** or become **Rooted** until it breaks free."
                };
                break;
            case ManifestationTemplateKind.HealRecharge:
            {
                var heal = EnemyFormulaEngine.GetPercentageHeal(Enemy.MaxHp, isEncounterLimit: false);
                entry = new ManifestationEntry
                {
                    ActionType = "Bonus Action",
                    Name = "Rapid Regeneration",
                    TagSubtitle = "Healing — 15% Max HP",
                    UsageLimit = "Recharge 5-6",
                    Description = $"Draws upon its reserves to immediately restore **{heal:N0} HP (15% Max HP)**."
                };
                break;
            }
            default:
            {
                var heal = EnemyFormulaEngine.GetPercentageHeal(Enemy.MaxHp, isEncounterLimit: true);
                entry = new ManifestationEntry
                {
                    ActionType = "Bonus Action",
                    Name = "Second Wind",
                    TagSubtitle = "Healing — 30% Max HP",
                    UsageLimit = "1/Encounter",
                    Description = $"Surges back from the brink, immediately restoring **{heal:N0} HP (30% Max HP)**."
                };
                break;
            }
        }

        Enemy.Manifestations.Add(entry);
        Enemy.IncludeManifestationsNoneNote = false;
    }

    private void AddAscensionBlueprintManifestations()
    {
        var tierNum = (int)SelectedAscension;
        if (tierNum <= 0)
        {
            StatusMessage = "Select Ascension Tier I, III, or V to add Level 10–12 Ascended Blueprints.";
            return;
        }

        foreach (var bp in FractureCatalog.AscensionBlueprints.Where(b => b.RequiredTier <= tierNum))
        {
            if (!Enemy.Manifestations.Any(m => m.Name == bp.Title))
            {
                Enemy.Manifestations.Add(new ManifestationEntry
                {
                    ActionType = "Action",
                    Name = bp.Title,
                    TagSubtitle = "Ascended Blueprint",
                    UsageLimit = "1/Encounter",
                    Description = bp.Description
                });
            }
        }
    }

    private void MovePriorityUp(object? param)
    {
        if (param is not StatPrioritySlot slot) return;
        var idx = StatPrioritySlots.IndexOf(slot);
        if (idx <= 0) return;

        var other = StatPrioritySlots[idx - 1];
        (slot.Stat, other.Stat) = (other.Stat, slot.Stat);
        PrimaryAttackStat = StatPrioritySlots[0].Stat;
        NotifyRuleSummaries();
    }

    private void MovePriorityDown(object? param)
    {
        if (param is not StatPrioritySlot slot) return;
        var idx = StatPrioritySlots.IndexOf(slot);
        if (idx < 0 || idx >= StatPrioritySlots.Count - 1) return;

        var other = StatPrioritySlots[idx + 1];
        (slot.Stat, other.Stat) = (other.Stat, slot.Stat);
        PrimaryAttackStat = StatPrioritySlots[0].Stat;
        NotifyRuleSummaries();
    }

    private void UpdatePriorityPercentages()
    {
        for (var i = 0; i < StatPrioritySlots.Count && i < SelectedCurve.Percentages.Length; i++)
        {
            StatPrioritySlots[i].Percentage = SelectedCurve.Percentages[i];
        }
    }

    private void HookEnemyNotifications()
    {
        Enemy.PropertyChanged += (_, _) =>
        {
            NotifyRuleSummaries();
            RefreshMarkdown();
        };

        HookCollection(Enemy.Passives);
        HookCollection(Enemy.Attacks);
        HookCollection(Enemy.Manifestations);
        HookCollection(Enemy.DefensiveActions);
        HookCollection(Enemy.Reactions);
    }

    private void HookCollection<T>(ObservableCollection<T> collection) where T : INotifyPropertyChanged
    {
        collection.CollectionChanged += (_, e) =>
        {
            if (e.NewItems is not null)
            {
                foreach (INotifyPropertyChanged item in e.NewItems)
                {
                    item.PropertyChanged += OnChildItemChanged;
                }
            }
            if (e.OldItems is not null)
            {
                foreach (INotifyPropertyChanged item in e.OldItems)
                {
                    item.PropertyChanged -= OnChildItemChanged;
                }
            }
            RefreshMarkdown();
        };
    }

    private void OnChildItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        RefreshMarkdown();
    }

    private void NotifyRuleSummaries()
    {
        OnPropertyChanged(nameof(RecommendedStatPool));
        OnPropertyChanged(nameof(StatCap));
        OnPropertyChanged(nameof(StatPoolSummary));
        OnPropertyChanged(nameof(CurrentHpFormula));
        OnPropertyChanged(nameof(HpFormulaSummary));
        OnPropertyChanged(nameof(DefenseRecommendation));
        OnPropertyChanged(nameof(DefensePoolSummary));
        OnPropertyChanged(nameof(CurrentAttackScaling));
        OnPropertyChanged(nameof(AttackScalingSummary));
        OnPropertyChanged(nameof(ManifestationGuidance));
        OnPropertyChanged(nameof(DiminishingGuidance));
    }

    public void RefreshMarkdown()
    {
        MarkdownPreview = MarkdownExporter.Generate(Enemy);
    }

    private static AbilityStat PickDefaultCastingStat(IReadOnlyList<AbilityStat> order)
    {
        foreach (var stat in order)
        {
            if (stat is AbilityStat.INT or AbilityStat.WIS or AbilityStat.CHA)
                return stat;
        }
        return AbilityStat.WIS;
    }

    private static string GetDefaultWeaponName(AbilityStat stat) => stat switch
    {
        AbilityStat.STR => "Heavy Cleave",
        AbilityStat.DEX => "Rending Blade",
        AbilityStat.CON => "Crushing Slam",
        AbilityStat.INT => "Arcane Bolt",
        AbilityStat.WIS => "Spirit Lance",
        AbilityStat.CHA => "Sovereign Strike",
        _ => "Standard Strike"
    };

    private static string FormatBonusInFormula(int bonus) =>
        bonus >= 0 ? $"+ {bonus}" : $"- {Math.Abs(bonus)}";

    private static string NumberToWord(int count) => count switch
    {
        1 => "one",
        2 => "two",
        3 => "three",
        4 => "four",
        _ => count.ToString()
    };
}
