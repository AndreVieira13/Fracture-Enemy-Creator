using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace EnemyCreator.Models;

public abstract class ObservableBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}

public sealed class PassiveEntry : ObservableBase
{
    private string _title = string.Empty;
    private string _description = string.Empty;

    public string Title
    {
        get => _title;
        set => SetField(ref _title, value);
    }

    public string Description
    {
        get => _description;
        set => SetField(ref _description, value);
    }
}

public sealed class AttackEntry : ObservableBase
{
    private string _name = "Standard Strike";
    private string _attackKind = "Melee Weapon Attack";
    private int _hitBonus = 5;
    private string _reachOrRange = "reach 5 ft., one target";
    private int _diceCount = 2;
    private int _dieSides = 8;
    private int _damageBonus = 3;
    private string _damageType = "Slashing";
    private string _extraNote = string.Empty;

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public string AttackKind
    {
        get => _attackKind;
        set => SetField(ref _attackKind, value);
    }

    public int HitBonus
    {
        get => _hitBonus;
        set
        {
            if (SetField(ref _hitBonus, value))
            {
                OnPropertyChanged(nameof(HitBonusDisplay));
            }
        }
    }

    public string ReachOrRange
    {
        get => _reachOrRange;
        set => SetField(ref _reachOrRange, value);
    }

    public int DiceCount
    {
        get => _diceCount;
        set
        {
            if (SetField(ref _diceCount, Math.Max(0, value)))
            {
                NotifyDamageChanged();
            }
        }
    }

    public int DieSides
    {
        get => _dieSides;
        set
        {
            if (SetField(ref _dieSides, Math.Max(1, value)))
            {
                NotifyDamageChanged();
            }
        }
    }

    public int DamageBonus
    {
        get => _damageBonus;
        set
        {
            if (SetField(ref _damageBonus, value))
            {
                NotifyDamageChanged();
            }
        }
    }

    public string DamageType
    {
        get => _damageType;
        set => SetField(ref _damageType, value);
    }

    public string ExtraNote
    {
        get => _extraNote;
        set => SetField(ref _extraNote, value);
    }

    public string HitBonusDisplay => EnemyFormulaEngine.FormatSigned(HitBonus);

    public int AverageDamage => EnemyFormulaEngine.CalculateAverageDamage(DiceCount, DieSides, DamageBonus);

    public string DiceFormula
    {
        get
        {
            if (DiceCount <= 0) return DamageBonus.ToString();
            if (DamageBonus == 0) return $"{DiceCount}d{DieSides}";
            return DamageBonus > 0
                ? $"{DiceCount}d{DieSides} + {DamageBonus}"
                : $"{DiceCount}d{DieSides} - {Math.Abs(DamageBonus)}";
        }
    }

    public string HitSummary => $"{AverageDamage} ({DiceFormula})";

    private void NotifyDamageChanged()
    {
        OnPropertyChanged(nameof(AverageDamage));
        OnPropertyChanged(nameof(DiceFormula));
        OnPropertyChanged(nameof(HitSummary));
    }
}

public sealed class ManifestationEntry : ObservableBase
{
    private string _actionType = "Action";
    private string _name = string.Empty;
    private string _tagSubtitle = string.Empty;
    private string _usageLimit = "Recharge 5-6";
    private string _description = string.Empty;

    public string ActionType
    {
        get => _actionType;
        set => SetField(ref _actionType, value);
    }

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public string TagSubtitle
    {
        get => _tagSubtitle;
        set => SetField(ref _tagSubtitle, value);
    }

    public string UsageLimit
    {
        get => _usageLimit;
        set => SetField(ref _usageLimit, value);
    }

    public string Description
    {
        get => _description;
        set => SetField(ref _description, value);
    }
}

public sealed class DefensiveActionEntry : ObservableBase
{
    private string _name = string.Empty;
    private int _rollBonus;
    private string _statNote = string.Empty;
    private string _description = string.Empty;

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public int RollBonus
    {
        get => _rollBonus;
        set
        {
            if (SetField(ref _rollBonus, value))
            {
                OnPropertyChanged(nameof(RollExpression));
            }
        }
    }

    public string StatNote
    {
        get => _statNote;
        set => SetField(ref _statNote, value);
    }

    public string Description
    {
        get => _description;
        set => SetField(ref _description, value);
    }

    public string RollExpression =>
        RollBonus >= 0 ? $"1d20 + {RollBonus}" : $"1d20 - {Math.Abs(RollBonus)}";
}

public sealed class ReactionEntry : ObservableBase
{
    private string _name = string.Empty;
    private string _description = string.Empty;

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public string Description
    {
        get => _description;
        set => SetField(ref _description, value);
    }
}

public sealed class EnemyBlueprint : ObservableBase
{
    private string _name = "New Enemy";
    private int _maxHp = 120;
    private double _physicalReduction = 15;
    private double _elementalReduction = 10;
    private double _magicReduction = 5;
    private string _speed = "30 ft";
    private int _proficiencyBonus = 4;
    private int _combatFocus;

    private int _str = 18;
    private int _dex = 16;
    private int _con = 16;
    private int _int = 12;
    private int _wis = 14;
    private int _cha = 12;

    private string _savingThrowsText = string.Empty;
    private string _skillsText = string.Empty;
    private string _damageResistances = string.Empty;
    private string _damageWeaknesses = string.Empty;
    private string _damageImmunities = string.Empty;

    private string _powerTagName = string.Empty;
    private string _powerTagDamageType = "Slashing";
    private string _powerTagPassiveTitle = string.Empty;
    private string _powerTagPassiveDescription = string.Empty;

    private string _actionsHeaderNote = "1 Hit per Turn";
    private string _multiattackText = string.Empty;
    private bool _includeManifestationsNoneNote;
    private string _manifestationsHeaderNote = "Recharge & Charges — No Mana";

    private int _legendaryReactionsCount;
    private string _legendaryReactionsText = string.Empty;
    private int _legendaryResistancesCount;
    private string _legendaryResistancesText = string.Empty;
    private bool _includeDiminishingDifficultyNote = true;
    private string _diminishingDifficultyNote = string.Empty;
    private bool _useStatTableFormat;

    public string Name { get => _name; set => SetField(ref _name, value); }
    public int MaxHp { get => _maxHp; set => SetField(ref _maxHp, Math.Max(1, value)); }

    public double PhysicalReduction
    {
        get => _physicalReduction;
        set { if (SetField(ref _physicalReduction, Math.Clamp(value, 0, 100))) OnPropertyChanged(nameof(TotalDefensePool)); }
    }

    public double ElementalReduction
    {
        get => _elementalReduction;
        set { if (SetField(ref _elementalReduction, Math.Clamp(value, 0, 100))) OnPropertyChanged(nameof(TotalDefensePool)); }
    }

    public double MagicReduction
    {
        get => _magicReduction;
        set { if (SetField(ref _magicReduction, Math.Clamp(value, 0, 100))) OnPropertyChanged(nameof(TotalDefensePool)); }
    }

    public double TotalDefensePool => PhysicalReduction + ElementalReduction + MagicReduction;

    public string Speed { get => _speed; set => SetField(ref _speed, value); }
    public int ProficiencyBonus { get => _proficiencyBonus; set => SetField(ref _proficiencyBonus, value); }
    public int CombatFocus { get => _combatFocus; set => SetField(ref _combatFocus, Math.Max(0, value)); }

    public int Str
    {
        get => _str;
        set { if (SetField(ref _str, value)) NotifyStatChanged(nameof(StrMod), nameof(StrModText)); }
    }

    public int Dex
    {
        get => _dex;
        set { if (SetField(ref _dex, value)) NotifyStatChanged(nameof(DexMod), nameof(DexModText)); }
    }

    public int Con
    {
        get => _con;
        set { if (SetField(ref _con, value)) NotifyStatChanged(nameof(ConMod), nameof(ConModText)); }
    }

    public int Int
    {
        get => _int;
        set { if (SetField(ref _int, value)) NotifyStatChanged(nameof(IntMod), nameof(IntModText)); }
    }

    public int Wis
    {
        get => _wis;
        set { if (SetField(ref _wis, value)) NotifyStatChanged(nameof(WisMod), nameof(WisModText)); }
    }

    public int Cha
    {
        get => _cha;
        set { if (SetField(ref _cha, value)) NotifyStatChanged(nameof(ChaMod), nameof(ChaModText)); }
    }

    public int StrMod => EnemyFormulaEngine.GetModifier(Str);
    public int DexMod => EnemyFormulaEngine.GetModifier(Dex);
    public int ConMod => EnemyFormulaEngine.GetModifier(Con);
    public int IntMod => EnemyFormulaEngine.GetModifier(Int);
    public int WisMod => EnemyFormulaEngine.GetModifier(Wis);
    public int ChaMod => EnemyFormulaEngine.GetModifier(Cha);

    public string StrModText => EnemyFormulaEngine.FormatSigned(StrMod);
    public string DexModText => EnemyFormulaEngine.FormatSigned(DexMod);
    public string ConModText => EnemyFormulaEngine.FormatSigned(ConMod);
    public string IntModText => EnemyFormulaEngine.FormatSigned(IntMod);
    public string WisModText => EnemyFormulaEngine.FormatSigned(WisMod);
    public string ChaModText => EnemyFormulaEngine.FormatSigned(ChaMod);

    public int TotalStatSum => Str + Dex + Con + Int + Wis + Cha;

    public int GetStatScore(AbilityStat stat) => stat switch
    {
        AbilityStat.STR => Str,
        AbilityStat.DEX => Dex,
        AbilityStat.CON => Con,
        AbilityStat.INT => Int,
        AbilityStat.WIS => Wis,
        AbilityStat.CHA => Cha,
        _ => 10
    };

    public int GetStatModifier(AbilityStat stat) => EnemyFormulaEngine.GetModifier(GetStatScore(stat));

    public string SavingThrowsText { get => _savingThrowsText; set => SetField(ref _savingThrowsText, value); }
    public string SkillsText { get => _skillsText; set => SetField(ref _skillsText, value); }
    public string DamageResistances { get => _damageResistances; set => SetField(ref _damageResistances, value); }
    public string DamageWeaknesses { get => _damageWeaknesses; set => SetField(ref _damageWeaknesses, value); }
    public string DamageImmunities { get => _damageImmunities; set => SetField(ref _damageImmunities, value); }

    public string PowerTagName { get => _powerTagName; set => SetField(ref _powerTagName, value); }
    public string PowerTagDamageType { get => _powerTagDamageType; set => SetField(ref _powerTagDamageType, value); }
    public string PowerTagPassiveTitle { get => _powerTagPassiveTitle; set => SetField(ref _powerTagPassiveTitle, value); }
    public string PowerTagPassiveDescription { get => _powerTagPassiveDescription; set => SetField(ref _powerTagPassiveDescription, value); }

    public bool HasPowerTag =>
        !string.IsNullOrWhiteSpace(PowerTagName) ||
        !string.IsNullOrWhiteSpace(PowerTagPassiveTitle) ||
        !string.IsNullOrWhiteSpace(PowerTagPassiveDescription);

    public string ActionsHeaderNote { get => _actionsHeaderNote; set => SetField(ref _actionsHeaderNote, value); }
    public string MultiattackText { get => _multiattackText; set => SetField(ref _multiattackText, value); }
    public bool IncludeManifestationsNoneNote { get => _includeManifestationsNoneNote; set => SetField(ref _includeManifestationsNoneNote, value); }
    public string ManifestationsHeaderNote { get => _manifestationsHeaderNote; set => SetField(ref _manifestationsHeaderNote, value); }

    public int LegendaryReactionsCount { get => _legendaryReactionsCount; set => SetField(ref _legendaryReactionsCount, Math.Max(0, value)); }
    public string LegendaryReactionsText { get => _legendaryReactionsText; set => SetField(ref _legendaryReactionsText, value); }
    public int LegendaryResistancesCount { get => _legendaryResistancesCount; set => SetField(ref _legendaryResistancesCount, Math.Max(0, value)); }
    public string LegendaryResistancesText { get => _legendaryResistancesText; set => SetField(ref _legendaryResistancesText, value); }
    public bool IncludeDiminishingDifficultyNote { get => _includeDiminishingDifficultyNote; set => SetField(ref _includeDiminishingDifficultyNote, value); }
    public string DiminishingDifficultyNote { get => _diminishingDifficultyNote; set => SetField(ref _diminishingDifficultyNote, value); }
    public bool UseStatTableFormat { get => _useStatTableFormat; set => SetField(ref _useStatTableFormat, value); }

    public ObservableCollection<PassiveEntry> Passives { get; } = [];
    public ObservableCollection<AttackEntry> Attacks { get; } = [];
    public ObservableCollection<ManifestationEntry> Manifestations { get; } = [];
    public ObservableCollection<DefensiveActionEntry> DefensiveActions { get; } = [];
    public ObservableCollection<ReactionEntry> Reactions { get; } = [];

    private void NotifyStatChanged(string modProp, string modTextProp)
    {
        OnPropertyChanged(modProp);
        OnPropertyChanged(modTextProp);
        OnPropertyChanged(nameof(TotalStatSum));
    }
}
