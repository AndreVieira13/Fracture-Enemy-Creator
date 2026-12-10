using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace EnemyCreator.Models;

public static class MarkdownExporter
{
    public static string Generate(EnemyBlueprint enemy)
    {
        var sb = new StringBuilder();

        // Top vitals line (no image embed and no name heading — enemy name is the file title)
        var hpText = enemy.MaxHp.ToString("N0", CultureInfo.InvariantCulture);
        sb.Append($"**HP:** {hpText} | **PR:** {enemy.PhysicalReduction:0.#}% | **ER:** {enemy.ElementalReduction:0.#}% | **MR:** {enemy.MagicReduction:0.#}%");
        if (!string.IsNullOrWhiteSpace(enemy.Speed))
        {
            sb.Append($" | **Speed:** {enemy.Speed.Trim()}");
        }
        sb.AppendLine();
        sb.AppendLine();

        // Optional Damage Affinities line (only emitted if populated)
        var affinityParts = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrWhiteSpace(enemy.DamageImmunities))
            affinityParts.Add($"**Immunities:** {enemy.DamageImmunities.Trim()}");
        if (!string.IsNullOrWhiteSpace(enemy.DamageResistances))
            affinityParts.Add($"**Resistances:** {enemy.DamageResistances.Trim()}");
        if (!string.IsNullOrWhiteSpace(enemy.DamageWeaknesses))
            affinityParts.Add($"**Weaknesses:** {enemy.DamageWeaknesses.Trim()}");
        if (affinityParts.Count > 0)
        {
            sb.AppendLine(string.Join(" | ", affinityParts));
            sb.AppendLine();
        }

        // Proficiency & Combat Focus
        var profText = EnemyFormulaEngine.FormatSigned(enemy.ProficiencyBonus);
        if (enemy.CombatFocus > 0)
        {
            sb.AppendLine($"**Proficiency Bonus:** {profText} | **Combat Focus:** +{enemy.CombatFocus}");
        }
        else
        {
            sb.AppendLine($"**Proficiency Bonus:** {profText}");
        }
        sb.AppendLine();

        // Six Ability Scores (inline or Obsidian Markdown table)
        if (enemy.UseStatTableFormat)
        {
            sb.AppendLine("|**STR**|**DEX**|**CON**|**INT**|**WIS**|**CHA**|");
            sb.AppendLine("|---|---|---|---|---|---|");
            sb.AppendLine($"|{enemy.Str} ({enemy.StrModText})|{enemy.Dex} ({enemy.DexModText})|{enemy.Con} ({enemy.ConModText})|{enemy.Int} ({enemy.IntModText})|{enemy.Wis} ({enemy.WisModText})|{enemy.Cha} ({enemy.ChaModText})|");
        }
        else
        {
            sb.AppendLine(
                $"**STR:** {enemy.Str} ({enemy.StrModText}) | " +
                $"**DEX:** {enemy.Dex} ({enemy.DexModText}) | " +
                $"**CON:** {enemy.Con} ({enemy.ConModText}) | " +
                $"**INT:** {enemy.Int} ({enemy.IntModText}) | " +
                $"**WIS:** {enemy.Wis} ({enemy.WisModText}) | " +
                $"**CHA:** {enemy.Cha} ({enemy.ChaModText})");
        }
        sb.AppendLine();

        // Saving Throws & Skills
        if (!string.IsNullOrWhiteSpace(enemy.SavingThrowsText))
        {
            sb.AppendLine($"**Saving Throws:** {enemy.SavingThrowsText.Trim()}");
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(enemy.SkillsText))
        {
            sb.AppendLine($"**Skills:** {enemy.SkillsText.Trim()}");
            sb.AppendLine();
        }

        // Passive Abilities (including live Innate Power Tag)
        var hasDiminishing = enemy.IncludeDiminishingDifficultyNote && !string.IsNullOrWhiteSpace(enemy.DiminishingDifficultyNote);
        if (enemy.HasPowerTag || enemy.Passives.Count > 0 || hasDiminishing)
        {
            sb.AppendLine("**Passive Abilities:**");
            sb.AppendLine();

            if (enemy.HasPowerTag)
            {
                var tagName = enemy.PowerTagName.Trim();
                var passiveTitle = enemy.PowerTagPassiveTitle.Trim();
                var dmgType = enemy.PowerTagDamageType.Trim();
                var desc = enemy.PowerTagPassiveDescription.Trim();

                var metaParts = new System.Collections.Generic.List<string>();
                if (!string.IsNullOrWhiteSpace(tagName)) metaParts.Add(tagName);
                if (!string.IsNullOrWhiteSpace(dmgType)) metaParts.Add(dmgType);

                var headerTitle = !string.IsNullOrWhiteSpace(passiveTitle)
                    ? $"Power Tag — {passiveTitle}" + (metaParts.Count > 0 ? $" ({string.Join(" — ", metaParts)})" : "")
                    : $"Power Tag — {string.Join(" — ", metaParts)}";

                if (string.IsNullOrWhiteSpace(desc))
                    sb.AppendLine($"- **{headerTitle}**");
                else
                    sb.AppendLine($"- **{headerTitle}:** {desc}");
                sb.AppendLine();
            }

            foreach (var passive in enemy.Passives)
            {
                if (string.IsNullOrWhiteSpace(passive.Title) && string.IsNullOrWhiteSpace(passive.Description))
                    continue;

                if (string.IsNullOrWhiteSpace(passive.Title))
                    sb.AppendLine($"- {passive.Description.Trim()}");
                else
                    sb.AppendLine($"- **{passive.Title.Trim()}:** {passive.Description.Trim()}");
                sb.AppendLine();
            }

            if (hasDiminishing)
            {
                sb.AppendLine($"- **Diminishing Difficulty:** {enemy.DiminishingDifficultyNote.Trim()}");
                sb.AppendLine();
            }
        }

        // Actions
        if (enemy.Attacks.Count > 0 || !string.IsNullOrWhiteSpace(enemy.MultiattackText))
        {
            var header = string.IsNullOrWhiteSpace(enemy.ActionsHeaderNote)
                ? "**Actions:**"
                : $"**Actions ({enemy.ActionsHeaderNote.Trim()}):**";
            sb.AppendLine(header);
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(enemy.MultiattackText))
            {
                sb.AppendLine($"- **Multiattack:** {enemy.MultiattackText.Trim()}");
                sb.AppendLine();
            }

            foreach (var atk in enemy.Attacks)
            {
                if (string.IsNullOrWhiteSpace(atk.Name)) continue;

                var kind = string.IsNullOrWhiteSpace(atk.AttackKind) ? "Weapon Attack" : atk.AttackKind.Trim();
                var reachPart = string.IsNullOrWhiteSpace(atk.ReachOrRange) ? "" : $", {atk.ReachOrRange.Trim()}";
                var dmgType = string.IsNullOrWhiteSpace(atk.DamageType) ? "damage" : $"{atk.DamageType.Trim().ToLowerInvariant()} damage";
                var extraPart = string.IsNullOrWhiteSpace(atk.ExtraNote) ? "." : $", {atk.ExtraNote.Trim().TrimEnd('.')}.";

                sb.AppendLine($"- **{atk.Name.Trim()}:** _{kind}:_ {atk.HitBonusDisplay} to hit{reachPart}. _Hit:_ **{atk.HitSummary} {dmgType}**{extraPart}");
                sb.AppendLine();
            }
        }

        // Manifestations
        if (enemy.Manifestations.Count > 0)
        {
            var mHeader = string.IsNullOrWhiteSpace(enemy.ManifestationsHeaderNote)
                ? "**Manifestations:**"
                : $"**Manifestations ({enemy.ManifestationsHeaderNote.Trim()}):**";
            sb.AppendLine(mHeader);
            sb.AppendLine();

            foreach (var m in enemy.Manifestations)
            {
                if (string.IsNullOrWhiteSpace(m.Name) && string.IsNullOrWhiteSpace(m.Description)) continue;

                var titlePart = string.IsNullOrWhiteSpace(m.ActionType)
                    ? $"**{m.Name.Trim()}**"
                    : $"**{m.ActionType.Trim()}: {m.Name.Trim()}**";

                var subPart = string.IsNullOrWhiteSpace(m.TagSubtitle) ? "" : $" — _{m.TagSubtitle.Trim()}_";
                var usagePart = string.IsNullOrWhiteSpace(m.UsageLimit) ? "" : $" — **{m.UsageLimit.Trim()}.**";
                var descPart = string.IsNullOrWhiteSpace(m.Description) ? "" : $" {m.Description.Trim()}";

                sb.AppendLine($"- {titlePart}{subPart}{usagePart}{descPart}");
                sb.AppendLine();
            }
        }
        else if (enemy.IncludeManifestationsNoneNote)
        {
            sb.AppendLine("- **Manifestations:** None");
            sb.AppendLine();
        }

        // Defensive Actions
        if (enemy.DefensiveActions.Count > 0)
        {
            sb.AppendLine("**Defensive Actions (Against Incoming Attacks):**");
            sb.AppendLine();
            foreach (var def in enemy.DefensiveActions)
            {
                if (string.IsNullOrWhiteSpace(def.Name)) continue;

                var notePart = string.IsNullOrWhiteSpace(def.StatNote) ? "" : $" ({def.StatNote.Trim()})";
                var descPart = string.IsNullOrWhiteSpace(def.Description) ? "" : $" {def.Description.Trim()}";
                sb.AppendLine($"- **{def.Name.Trim()}:** Roll `{def.RollExpression}`{notePart}{descPart}");
                sb.AppendLine();
            }
        }

        // Reactions & Boss Action Economy
        var hasBossEconomy =
            (enemy.LegendaryReactionsCount > 0 && !string.IsNullOrWhiteSpace(enemy.LegendaryReactionsText)) ||
            (enemy.LegendaryResistancesCount > 0 && !string.IsNullOrWhiteSpace(enemy.LegendaryResistancesText));

        if (enemy.Reactions.Count > 0 || hasBossEconomy)
        {
            sb.AppendLine(hasBossEconomy
                ? "**Reactions & Boss Action Economy:**"
                : "**Reactions (Out-of-Turn Actions — 1/Round):**");
            sb.AppendLine();

            foreach (var reaction in enemy.Reactions)
            {
                if (string.IsNullOrWhiteSpace(reaction.Name) && string.IsNullOrWhiteSpace(reaction.Description))
                    continue;

                sb.AppendLine($"- **{reaction.Name.Trim()}:** {reaction.Description.Trim()}");
                sb.AppendLine();
            }

            if (enemy.LegendaryReactionsCount > 0 && !string.IsNullOrWhiteSpace(enemy.LegendaryReactionsText))
            {
                var label = enemy.LegendaryReactionsCount == 1
                    ? "Boss Legendary Reaction (1/Round)"
                    : $"Boss Legendary Reactions ({enemy.LegendaryReactionsCount}/Round)";
                sb.AppendLine($"- **{label}:** {enemy.LegendaryReactionsText.Trim()}");
                sb.AppendLine();
            }

            if (enemy.LegendaryResistancesCount > 0 && !string.IsNullOrWhiteSpace(enemy.LegendaryResistancesText))
            {
                var label = enemy.LegendaryResistancesCount == 1
                    ? "Legendary Resistance (1/Encounter)"
                    : $"Legendary Resistances ({enemy.LegendaryResistancesCount}/Encounter)";
                sb.AppendLine($"- **{label}:** {enemy.LegendaryResistancesText.Trim()}");
                sb.AppendLine();
            }
        }

        return sb.ToString().TrimEnd() + "\r\n";
    }

    public static string SanitizeFileName(string? enemyName)
    {
        var raw = string.IsNullOrWhiteSpace(enemyName) ? "New Enemy" : enemyName.Trim();
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(raw.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "New Enemy" : cleaned;
    }
}
