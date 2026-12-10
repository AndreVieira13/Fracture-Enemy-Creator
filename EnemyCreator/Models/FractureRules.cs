using System.Collections.Generic;
using System.Linq;

namespace EnemyCreator.Models;

public enum EnemyTier
{
    Minion,
    Intermediary,
    Elite,
    Boss,
    Eminence
}

public enum AscensionTier
{
    None = 0,
    TierI = 1,
    TierII = 2,
    TierIII = 3,
    TierIV = 4,
    TierV = 5
}

public enum PersonalityCurve
{
    Balanced,
    Linear,
    SCurve,
    TwinPeak,
    VerySpiky,
    TopHeavy
}

public enum AbilityStat
{
    STR,
    DEX,
    CON,
    INT,
    WIS,
    CHA
}

public enum ManifestationTemplateKind
{
    SingleTargetNuke,
    AoeBreaker,
    UltimateSignature,
    BuffBonusAction,
    ControlBonusAction,
    HealRecharge,
    HealEncounter
}

public sealed record PersonalityCurveInfo(
    PersonalityCurve Curve,
    string Name,
    string Subtitle,
    int[] Percentages,
    string Description)
{
    public string SplitLabel => string.Join(" / ", Percentages.Select(p => $"{p}%"));
    public string DisplayName => $"{Name} ({Subtitle})";
}

public sealed record StatOrderPreset(
    string Name,
    string Description,
    AbilityStat[] Order);

public sealed record PowerTagPreset(
    string Name,
    string DamageType,
    string PassiveTitle,
    string PassiveDescription);

public sealed record DamageTypeOption(
    string Name,
    string Category,
    string Description)
{
    public string DisplayLabel => $"{Name} ({Category})";
}

public sealed record AscensionFeatureInfo(
    int RequiredTier,
    string Title,
    string Description);

public static class FractureCatalog
{
    public static IReadOnlyList<PersonalityCurveInfo> Curves { get; } =
    [
        new(
            PersonalityCurve.Balanced,
            "Balanced",
            "Generalist",
            [19, 19, 17, 17, 14, 14],
            "Disciplined tactician, veteran soldier, adaptable rival. Reliable across the board with no glaring weaknesses."),
        new(
            PersonalityCurve.Linear,
            "Linear",
            "Staircase",
            [23, 20, 18, 15, 13, 11],
            "Seasoned warrior, proud duelist, pragmatic leader. Smooth hierarchy from primary strength down to a clear flaw."),
        new(
            PersonalityCurve.SCurve,
            "S-Curve",
            "Polarized",
            [24, 23, 20, 13, 11, 9],
            "Physical juggernaut or pure archmage. Three dominant stats at the top, a sharp cliff in the middle, and three exposed blind spots."),
        new(
            PersonalityCurve.TwinPeak,
            "Twin-Peak",
            "Focused Duo",
            [25, 24, 15, 15, 11, 10],
            "Zealot, assassin, or unstoppable bruiser. Two oppressive core stats, a hollowed-out middle, and clear tactical flaws."),
        new(
            PersonalityCurve.VerySpiky,
            "Very Spiky",
            "Obsessive",
            [26, 19, 17, 15, 13, 10],
            "Maniacal genius, berserker, or apex predator. One overwhelming signature stat towering over the rest of its kit."),
        new(
            PersonalityCurve.TopHeavy,
            "Top-Heavy",
            "Flawed Titan",
            [22, 21, 20, 18, 10, 9],
            "Arrogant tyrant, colossal monster, or hubristic commander. Four strong stats covering most threats, paired with two severe Achilles' heels.")
    ];

    public static PersonalityCurveInfo GetCurve(PersonalityCurve curve) =>
        Curves.First(c => c.Curve == curve);

    public static IReadOnlyList<StatOrderPreset> StatOrderPresets { get; } =
    [
        new("Physical Brute", "STR > CON > DEX > WIS > CHA > INT",
            [AbilityStat.STR, AbilityStat.CON, AbilityStat.DEX, AbilityStat.WIS, AbilityStat.CHA, AbilityStat.INT]),
        new("Agile Skirmisher", "DEX > STR > CON > WIS > CHA > INT",
            [AbilityStat.DEX, AbilityStat.STR, AbilityStat.CON, AbilityStat.WIS, AbilityStat.CHA, AbilityStat.INT]),
        new("Colossal Titan", "STR > CON > WIS > CHA > INT > DEX",
            [AbilityStat.STR, AbilityStat.CON, AbilityStat.WIS, AbilityStat.CHA, AbilityStat.INT, AbilityStat.DEX]),
        new("Arcane Caster", "INT > WIS > CON > DEX > CHA > STR",
            [AbilityStat.INT, AbilityStat.WIS, AbilityStat.CON, AbilityStat.DEX, AbilityStat.CHA, AbilityStat.STR]),
        new("Primal / Divine", "WIS > CON > CHA > DEX > STR > INT",
            [AbilityStat.WIS, AbilityStat.CON, AbilityStat.CHA, AbilityStat.DEX, AbilityStat.STR, AbilityStat.INT]),
        new("Tyrant / Leader", "CHA > STR > CON > WIS > INT > DEX",
            [AbilityStat.CHA, AbilityStat.STR, AbilityStat.CON, AbilityStat.WIS, AbilityStat.INT, AbilityStat.DEX])
    ];

    public static IReadOnlyList<PowerTagPreset> PowerTags { get; } =
    [
        new("None", "Slashing", "", ""),
        new(
            "Shadow / Umbral",
            "Necrotic",
            "Chilling Grasp",
            "On a hit, the target's movement speed is halved for their next turn (functions as a Grapple move penalty)."),
        new(
            "Wire / Strings",
            "Slashing",
            "Snagged",
            "On a hit, razor wires bind the target, granting the next attack roll against this target a +2 bonus."),
        new(
            "Blood Magic",
            "Necrotic",
            "Hemorrhage",
            "On a hit, the target takes an additional 1d4 damage at the start of their next turn."),
        new(
            "Beast Morph (Chimera)",
            "Bludgeoning",
            "Heavy Impact",
            "On a hit, the target is pushed 5 feet backwards. If the hit deals 20+ damage, they fall Prone."),
        new(
            "Bio-Blight / Acid",
            "Acid",
            "Corrosive",
            "The attack ignores 15% of the target's armor damage reduction for this specific strike."),
        new(
            "Scrap-Tech / Magnetism",
            "Lightning",
            "Magnetic Pull",
            "On a hit, the target is forcefully pulled 10 feet toward the enemy.")
    ];

    public static IReadOnlyList<DamageTypeOption> DamageTypeOptions { get; } =
    [
        // Physical Damage Types
        new("Bludgeoning", "Physical", "Crushing force from heavy impacts, falls, or blunt weapons like clubs and hammers."),
        new("Piercing", "Physical", "Puncturing or impaling from arrows, bites, or spears."),
        new("Slashing", "Physical", "Cutting and shearing from claws, swords, or axes."),

        // Elemental Damage Types
        new("Acid", "Elemental", "Corrosive liquids that dissolve flesh and material, like black dragon breath."),
        new("Cold", "Elemental", "Freezing temperatures and ice, such as an ice storm or cone of cold."),
        new("Fire", "Elemental", "Heat and flames from spells like Fireball or torches."),
        new("Lightning", "Elemental", "Electrical shocks from Lightning Bolt or natural storms."),
        new("Thunder", "Elemental", "Concussive sound waves and sonic vibrations from spells like Shatter."),

        // Magical Damage Types
        new("Force", "Magical", "Pure, concentrated magical energy from spells like Magic Missile."),
        new("Necrotic", "Magical", "Withering energy linked to undeath, decay, and negative emotion."),
        new("Poison", "Magical", "Toxic substances injected or ingested, such as snake venom or a green dragon's breath."),
        new("Psychic", "Magical", "Mental or psionic disruption targeting a creature's mind."),
        new("Radiant", "Magical", "Divine or holy light that sears flesh and spirit, such as Divine Smite.")
    ];

    public static IReadOnlyList<string> AllDamageTypes { get; } =
        DamageTypeOptions.Select(d => d.Name).ToList();

    public static IReadOnlyList<int> StandardDiceSides { get; } = [4, 6, 8, 10, 12];

    public static IReadOnlyList<AscensionFeatureInfo> AscensionPassives { get; } =
    [
        new(1, "Ascension I — Absolute Anatomy & Dominant Infusion",
            "Completely immune to forced movement, immune to Dismembering, and immune to one damage type related to its power. All attacks can be changed to its innate damage type."),
        new(2, "Ascension II — Domain of Influence",
            "Permanently projects a 30-foot aura. Any unascended player inside this area suffers disadvantage on all attack rolls, spell rolls, saving throws, and defensive reactions against the enemy's innate powers."),
        new(3, "Ascension III — Unbound Flow",
            "Once per round, can cast any spell (Level 3 or lower) as a completely Free Action alongside a standard attack, while moving, or even during a player's turn."),
        new(4, "Ascension IV — Lethal Precision & Suppressive Strikes",
            "Triggers Dismembering on a natural hit roll of 10+ (instead of 18) against targets Level 20 or lower, provided it beats the defensive roll by 10. Additionally, players suffer a penalty to reactions and saving throws equal to 2× the difference in Ascension Tiers."),
        new(5, "Ascension V — Absolute Malleability",
            "Pays no maintenance costs for Lingering Zones or Glyphs, and can relocate active Lingering Zones up to 30 feet as a Free Action. Calculated Sequences can be held indefinitely during combat.")
    ];

    public static IReadOnlyList<AscensionFeatureInfo> AscensionBlueprints { get; } =
    [
        new(1, "Level 10 Blueprint: Combat Stance",
            "1/Encounter — Duration 3 Rounds. Enters a stance where it can cast up to three stored spells per combat round as an Action, Bonus Action, or Reaction, ignoring normal action economy limits."),
        new(3, "Level 11 Blueprint: The Cascading Payload",
            "1/Encounter — Duration 4 Rounds. Becomes a walking catalyst: whenever it hits a player with a physical attack, or successfully performs a Dodge, Block, or Counterattack, it instantly detonates a queued spell directly onto the target as a free collateral effect."),
        new(5, "Level 12 Blueprint: The Axiom",
            "1/Encounter — Permanent for Encounter. Establishes a 500-foot Territory with a permanent Level 9 Buff on itself, a permanent Level 9 Control effect on the environment, and a Level 9 Offensive spell that automatically strikes any player inside the Territory who targets the caster or uses a defensive Reaction (no hit roll).")
    ];

    public static IReadOnlyList<AscensionFeatureInfo> ThroneRules { get; } =
    [
        new(0, "The Throne — Infinite Scale",
            "Pool of 500 World Mana that regenerates 50 Mana at the start of every round, drawn from the planet's leylines."),
        new(0, "The Throne — Absolute Senses",
            "Completely ignores standard Range and Line of Sight restrictions. Can target any player touching the world (ground, air, or water), originating spells or physical attacks from anywhere in the environment."),
        new(0, "The Throne — Absolute Overrule",
            "Once per round, rejects a player's successful Dodge, Block, or Counterattack roll, instantly converting it into a Fail Margin of 10+ (worst possible failure bracket).")
    ];
}
