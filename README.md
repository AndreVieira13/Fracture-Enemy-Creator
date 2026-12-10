# Fracture Enemy Creator

A dark-themed Windows desktop app built with **C# and WPF (.NET 9)** for creating enemy stat blocks using the **Fracture Enemy Design Guide** and exporting clean, ready-to-use **Obsidian Markdown** files.

Auto-generate baseline stats, HP, defenses, attacks, manifestations, defensive actions, and boss economy from the rules—then freely tweak every single value while watching the live Markdown preview update in real time.

---

## Features

- **Rule-Accurate Auto-Fill:**
  - **Tiers:** Minion, Intermediary, Elite, Boss, and Eminence.
  - **Level & Ascension Scaling:** Levels `1–20` plus **Ascension Tiers I–V** unlocked at Level `20` (`20 + Ascension I–V`), automatically enforcing `6` stat floor, `40` / `50` stat caps, and the **Overflow Rule**.
  - **All 6 Personality Curves:** *Balanced*, *Linear*, *S-Curve*, *Twin-Peak*, *Very Spiky*, and *Top-Heavy*, with custom `1st → 6th` stat ranking and archetype presets.
  - **HP & Party Size Scaling:** Linear (`1–9`) and quadratic (`10–40`) HP formulas, Ascended multipliers (`1.5× / 2× / 2.5×`), optional Ascended flat HP bonuses, upward-only party scaling (`+25%` per player above 4), and the *Large-Party Minion Option*.
  - **Combat & Defense Math:** Proficiency Bonus, Combat Focus (`+2` Elite / `+4` Boss), PR / ER / MR Defense Pool guidance, Attack Progression, Base Dice scaling, *High-Level Modifier Scaling*, *Heavy Juggernaut Rule*, Diminishing Difficulty, Legendary Reactions, and Legendary Resistances.
- **Writable Innate Power Tag (Live Preview):** Type any custom Power Tag, Passive Name, and Effect, pick from all **13 Damage Types** (with category labels and tooltips), or pre-fill from built-in examples.
- **Manifestation Formula Templates:** One-click scaled templates for *Single-Target Nuke*, *AOE Breaker*, *Ultimate / Signature*, *Bonus-Action Buff/Control*, *15% / 30% Max HP Heals*, and *Ascended Blueprints (Levels 10–12)* using mental casting stats (`INT` / `WIS` / `CHA`).
- **Every Value Editable:** Modify any generated stat, attack, passive, manifestation, defensive action, or reaction freely after auto-filling.
- **Obsidian Markdown Export:** Live side-by-side preview (with **Inline** or **Table** stat format toggle), **Copy Markdown**, and **Export `.md`** (no image embed; enemy name is used strictly as the `.md` file title).

---

## Option 1: Ready-to-Use Portable App (No Installation Needed)

Run directly on any 64-bit Windows PC without installing Visual Studio or .NET:

1. Open the **[Latest Release](https://github.com/AndreVieira13/Fracture-Enemy-Creator/releases/latest)**.
2. Download **`EnemyCreator.exe`** from the release assets.
3. Double-click `EnemyCreator.exe` to launch the app.
   - *(Optional)* If Windows SmartScreen warns about an unrecognized publisher on first run, click **More info → Run anyway**.

### Quick Usage Guide
1. **Configure the Baseline (`1. Generator & Core`):** Set the enemy's **Name** (file title), **Tier**, **Level (1–20)**, **Ascension** (unlocked at Level 20), **Party Size**, **Personality Curve**, and **Stat Priority Ranking**, then click **`⚡ Auto-Fill Base Values`**.
2. **Customize Everything:** Edit any stat, HP, PR/ER/MR, optional immunities/resistances/weaknesses, writable **Innate Power Tag**, **Passives**, **Actions**, **Manifestations**, or **Defenses & Reactions** across the 5 tabs.
   - Use **`Sync Derived`** after manual stat tweaks to update saving throws, skills, defensive rolls, and attack bonuses automatically.
3. **Export to Obsidian:** Click **`Copy Markdown`** or **`Export .md`** in the top bar to save `{EnemyName}.md`.

---

## Option 2: Build & Run from Source (Developers)

### Prerequisites
- **Windows 10/11 (64-bit)**
- **[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)** (or **Visual Studio 2022 17.12+** with the *.NET desktop development* workload)

### Clone & Run
```powershell
git clone https://github.com/AndreVieira13/Fracture-Enemy-Creator.git
cd Fracture-Enemy-Creator
dotnet run --project EnemyCreator
```

Or open **`EnemyCreator.sln`** in Visual Studio and press **`F5`**.

### Build the Standalone Portable `.exe`
To bundle a self-contained single-file executable (no .NET installation required on the target PC):

```powershell
dotnet publish EnemyCreator\EnemyCreator.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None `
  -p:DebugSymbols=false `
  -o publish\EnemyCreator-Portable
```

The standalone executable will be generated at `publish\EnemyCreator-Portable\EnemyCreator.exe`.

---

## License

This project is open source under the [MIT License](LICENSE).
