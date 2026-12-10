using System;
using System.Collections.Generic;
using System.Linq;

namespace EnemyCreator.Models;

public sealed record HpCalculationResult(
    decimal BaseHp,
    decimal AscendedMultiplier,
    decimal PartyMultiplier,
    int AscendedFlatBonus,
    int FinalHp,
    int SuggestedExtraEnemies,
    string Breakdown);

public sealed record AttackScalingResult(
    int TierAttacks,
    int EffectiveAttacks,
    int DroppedAttacks,
    int BaseDiceCount,
    int EffectiveDiceCount,
    int ModifierMultiplier,
    int DamageModifier,
    int HitBonus);

public sealed record DefensePoolRecommendation(
    int MinTotal,
    int MaxTotal,
    int DefaultPR,
    int DefaultER,
    int DefaultMR)
{
    public string RangeLabel => $"{MinTotal}%–{MaxTotal}%";
}

public sealed record DiminishingDifficultyInfo(
    int BonusPerStep,
    int MaxBonus,
    int Steps)
{
    public string Summary => $"+{BonusPerStep} per round / re-application (up to +{MaxBonus} — {Steps} steps)";
}

public static class EnemyFormulaEngine
{
    public const int MinStat = 6;
    public const int StandardMaxStat = 40;
    public const int AscendedMaxStat = 50;

    public static int GetModifier(int score) => (int)Math.Floor((score - 10) / 2.0);

    public static string FormatSigned(int value) => value >= 0 ? $"+{value}" : value.ToString();

    public static bool IsBossLike(EnemyTier tier) => tier is EnemyTier.Boss or EnemyTier.Eminence;

    public static int GetEffectiveLevel(int baseLevel, AscensionTier ascension)
    {
        var clampedBase = Math.Clamp(baseLevel, 1, 20);
        if (clampedBase < 20 || ascension == AscensionTier.None)
            return clampedBase;

        // Level 20 + Ascension I–V maps cleanly across Levels 21–40 (4 levels per Ascension tier)
        return 20 + ((int)ascension * 4);
    }

    public static int GetStatCap(int level, AscensionTier ascension) =>
        level >= 21 || ascension != AscensionTier.None ? AscendedMaxStat : StandardMaxStat;

    public static AscensionTier GetDefaultAscension(int level)
    {
        if (level <= 20) return AscensionTier.None;
        if (level <= 24) return AscensionTier.TierI;
        if (level <= 28) return AscensionTier.TierII;
        if (level <= 32) return AscensionTier.TierIII;
        if (level <= 36) return AscensionTier.TierIV;
        return AscensionTier.TierV;
    }

    public static int GetTotalStatPool(EnemyTier tier, int level)
    {
        var lvl = Math.Clamp(level, 1, 40);
        var raw = tier switch
        {
            EnemyTier.Minion => 68m + lvl * 2.6m,
            EnemyTier.Intermediary => 78m + lvl * 2.8m,
            EnemyTier.Elite => 88m + lvl * 2.9m,
            EnemyTier.Boss or EnemyTier.Eminence => 92m + lvl * 3.0m,
            _ => 78m + lvl * 2.8m
        };
        return (int)Math.Round(raw, MidpointRounding.AwayFromZero);
    }

    public static Dictionary<AbilityStat, int> GenerateStats(
        EnemyTier tier,
        int level,
        AscensionTier ascension,
        PersonalityCurve curve,
        IReadOnlyList<AbilityStat> priorityOrder)
    {
        var pool = GetTotalStatPool(tier, level);
        var cap = GetStatCap(level, ascension);
        var curveInfo = FractureCatalog.GetCurve(curve);

        var scores = new int[6];
        for (var i = 0; i < 6; i++)
        {
            scores[i] = (int)Math.Round(pool * (curveInfo.Percentages[i] / 100m), MidpointRounding.AwayFromZero);
        }

        // Enforce floor of 6 first
        for (var i = 0; i < 6; i++)
        {
            if (scores[i] < MinStat)
            {
                scores[i] = MinStat;
            }
        }

        // Enforce cap with Overflow Rule (Page 1):
        // Lock capped stats at cap and spill leftover points down across remaining stats below cap.
        var overflow = 0;
        for (var i = 0; i < 6; i++)
        {
            if (scores[i] > cap)
            {
                overflow += scores[i] - cap;
                scores[i] = cap;
            }
        }

        while (overflow > 0)
        {
            var distributedAny = false;
            for (var i = 0; i < 6 && overflow > 0; i++)
            {
                if (scores[i] < cap)
                {
                    scores[i]++;
                    overflow--;
                    distributedAny = true;
                }
            }
            if (!distributedAny) break;
        }

        var result = new Dictionary<AbilityStat, int>(6);
        for (var i = 0; i < 6; i++)
        {
            result[priorityOrder[i]] = scores[i];
        }
        return result;
    }

    public static HpCalculationResult CalculateHp(
        EnemyTier tier,
        int level,
        AscensionTier ascension,
        int partySize,
        bool largePartyMinionOption,
        bool includeAscendedFlatBonus)
    {
        var lvl = Math.Clamp(level, 1, 40);
        var players = Math.Max(1, partySize);

        decimal baseHp = tier switch
        {
            EnemyTier.Minion => lvl <= 9 ? 10m + lvl * 5m : 10m + lvl * lvl * 0.5m,
            EnemyTier.Intermediary => lvl <= 9 ? 20m + lvl * 10m : 20m + lvl * lvl * 1.0m,
            EnemyTier.Elite => lvl <= 9 ? 30m + lvl * 15m : 30m + lvl * lvl * 1.5m,
            EnemyTier.Boss or EnemyTier.Eminence => lvl <= 9 ? 80m + lvl * 40m : 80m + lvl * lvl * 4.0m,
            _ => 20m + lvl * 10m
        };

        decimal ascendedMult = ascension switch
        {
            AscensionTier.TierI or AscensionTier.TierII => 1.5m,
            AscensionTier.TierIII or AscensionTier.TierIV => 2.0m,
            AscensionTier.TierV => 2.5m,
            _ => 1.0m
        };

        var extraPlayers = Math.Max(0, players - 4);
        var applyMinionOption = largePartyMinionOption
            && extraPlayers > 0
            && tier is EnemyTier.Minion or EnemyTier.Intermediary;

        decimal partyMult = applyMinionOption ? 1.0m : 1.0m + 0.25m * extraPlayers;

        int flatBonus = includeAscendedFlatBonus
            ? ascension switch
            {
                AscensionTier.TierI => 25,
                AscensionTier.TierII => 25,
                AscensionTier.TierIII => 50,
                AscensionTier.TierIV => 50,
                AscensionTier.TierV => 100,
                _ => 0
            }
            : 0;

        var scaled = Math.Round(baseHp * ascendedMult * partyMult, MidpointRounding.AwayFromZero);
        var finalHp = Math.Max(1, (int)scaled + flatBonus);

        var parts = new List<string> { $"Base {baseHp:0.#}" };
        if (ascendedMult > 1.0m) parts.Add($"×{ascendedMult:0.#} Asc");
        if (partyMult > 1.0m) parts.Add($"×{partyMult:0.##} ({players}p)");
        if (flatBonus > 0) parts.Add($"+{flatBonus} Tier Bonus");
        var breakdown = $"{string.Join(" ", parts)} = {finalHp:N0} HP";
        if (applyMinionOption)
        {
            breakdown += $" (+{extraPlayers} extra enemy recommended)";
        }

        return new HpCalculationResult(
            baseHp,
            ascendedMult,
            partyMult,
            flatBonus,
            finalHp,
            applyMinionOption ? extraPlayers : 0,
            breakdown);
    }

    public static int GetProficiencyBonus(int level) =>
        2 + ((Math.Clamp(level, 1, 40) - 1) / 4);

    public static int GetCombatFocus(EnemyTier tier) => tier switch
    {
        EnemyTier.Elite => 2,
        EnemyTier.Boss or EnemyTier.Eminence => 4,
        _ => 0
    };

    public static int GetTierAttacksPerTurn(EnemyTier tier, int level) => tier switch
    {
        EnemyTier.Minion => level <= 14 ? 1 : 2,
        EnemyTier.Intermediary => level <= 9 ? 1 : 2,
        EnemyTier.Elite => level <= 7 ? 1 : (level <= 17 ? 2 : 3),
        EnemyTier.Boss or EnemyTier.Eminence => level <= 9 ? 2 : 3,
        _ => 1
    };

    public static int GetBaseWeaponDiceCount(EnemyTier tier, int level) => tier switch
    {
        EnemyTier.Minion => 1 + (level / 5),
        EnemyTier.Intermediary => 2 + (level / 4),
        EnemyTier.Elite => 2 + (level / 3),
        EnemyTier.Boss or EnemyTier.Eminence => 3 + (level / 2),
        _ => 1
    };

    public static AttackScalingResult GetAttackScaling(
        EnemyTier tier,
        int level,
        AscensionTier ascension,
        int primaryMod,
        int proficiencyBonus,
        bool heavyJuggernaut,
        int requestedDroppedAttacks)
    {
        var tierAttacks = GetTierAttacksPerTurn(tier, level);
        var maxDrop = Math.Max(0, tierAttacks - 1);
        var dropped = heavyJuggernaut ? Math.Clamp(requestedDroppedAttacks, 0, maxDrop) : 0;
        var effectiveAttacks = Math.Max(1, tierAttacks - dropped);

        var baseDice = GetBaseWeaponDiceCount(tier, level);
        var effectiveDice = dropped > 0
            ? (int)Math.Round(baseDice * (1.0m + 0.5m * dropped), MidpointRounding.AwayFromZero)
            : baseDice;

        // High-Level Modifier Scaling (Page 5):
        // Lvl 15+ Elites/Bosses: 2x Primary Mod; Ascension III+ Bosses: 3x Primary Mod.
        // Heavy Juggernaut Rule: doubles damage modifier when dropping attacks.
        var baseMult = 1;
        if (IsBossLike(tier) && (int)ascension >= (int)AscensionTier.TierIII)
        {
            baseMult = 3;
        }
        else if ((tier == EnemyTier.Elite || IsBossLike(tier)) && level >= 15)
        {
            baseMult = 2;
        }

        var finalMult = dropped > 0 ? baseMult * 2 : baseMult;
        var dmgMod = primaryMod * finalMult;
        var hitBonus = primaryMod + proficiencyBonus;

        return new AttackScalingResult(
            tierAttacks,
            effectiveAttacks,
            dropped,
            baseDice,
            effectiveDice,
            finalMult,
            dmgMod,
            hitBonus);
    }

    public static int CalculateAverageDamage(int diceCount, int dieSides, int flatBonus)
    {
        if (diceCount <= 0 || dieSides <= 0) return Math.Max(0, flatBonus);
        var avg = diceCount * ((dieSides + 1) / 2.0m) + flatBonus;
        return Math.Max(0, (int)Math.Floor(avg));
    }

    public static DefensePoolRecommendation GetDefensePool(EnemyTier tier) => tier switch
    {
        EnemyTier.Minion => new(0, 20, 10, 5, 0),
        EnemyTier.Intermediary => new(20, 35, 15, 10, 5),
        EnemyTier.Elite => new(35, 55, 25, 15, 10),
        EnemyTier.Boss or EnemyTier.Eminence => new(50, 75, 30, 20, 15),
        _ => new(0, 20, 10, 0, 0)
    };

    public static DiminishingDifficultyInfo GetDiminishingDifficulty(EnemyTier tier) => tier switch
    {
        EnemyTier.Minion or EnemyTier.Intermediary => new(2, 10, 5),
        EnemyTier.Elite => new(3, 12, 4),
        EnemyTier.Boss or EnemyTier.Eminence => new(4, 12, 3),
        _ => new(2, 10, 5)
    };

    public static int GetDefaultLegendaryReactions(EnemyTier tier, int level)
    {
        if (!IsBossLike(tier) || level < 10) return 0;
        if (level <= 14) return 1;
        if (level <= 19) return 2;
        return 3;
    }

    public static int GetDefaultLegendaryResistances(EnemyTier tier, int level)
    {
        if (!IsBossLike(tier) || level < 10) return 0;
        if (level <= 14) return 1;
        if (level <= 19) return 2;
        return 3;
    }

    public static int GetRecommendedManifestationCount(EnemyTier tier) => tier switch
    {
        EnemyTier.Minion => 0,
        EnemyTier.Intermediary => 1,
        EnemyTier.Elite => 1,
        EnemyTier.Boss or EnemyTier.Eminence => 3,
        _ => 0
    };

    public static int GetManifestationDice(int singleStrikeDice, ManifestationTemplateKind kind, EnemyTier tier) => kind switch
    {
        ManifestationTemplateKind.SingleTargetNuke =>
            (int)Math.Round(singleStrikeDice * (IsBossLike(tier) ? 3.0m : 2.5m), MidpointRounding.AwayFromZero),
        ManifestationTemplateKind.AoeBreaker =>
            (int)Math.Round(singleStrikeDice * 1.5m, MidpointRounding.AwayFromZero),
        ManifestationTemplateKind.UltimateSignature =>
            (int)Math.Round(singleStrikeDice * 2.5m, MidpointRounding.AwayFromZero),
        _ => 0
    };

    public static int GetManifestationModBonus(int castingMod, ManifestationTemplateKind kind) => kind switch
    {
        ManifestationTemplateKind.SingleTargetNuke => castingMod * 2,
        ManifestationTemplateKind.AoeBreaker => castingMod * 2,
        ManifestationTemplateKind.UltimateSignature => castingMod * 3,
        _ => 0
    };

    public static int GetPercentageHeal(int maxHp, bool isEncounterLimit)
    {
        var pct = isEncounterLimit ? 0.30m : 0.15m;
        return Math.Max(1, (int)Math.Round(maxHp * pct, MidpointRounding.AwayFromZero));
    }

    public static int GetSaveDc(int proficiencyBonus, int castingMod) =>
        8 + proficiencyBonus + castingMod;
}
