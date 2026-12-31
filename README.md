# BEXTI - BattleTech Extended Tactics Installer

One program, `BEXTI.exe`, that installs BattleTech Extended Tactics (BEXT) 2.0.0.4 with all 13 Community Asset Bundles (CAB), plus CAC, the Expansion Pack, The Big Deal and Blacknova's Lore Pack.

## Use

1. Start `BEXTI.exe` (from [Releases](https://github.com/drewpi/BEXTI-Unofficial-BattleTech-Extended-Tactics-Installer/releases)), choose the BATTLETECH folder, tick any optional extras, and press Install.
2. One file has to be downloaded in your browser, because its site has no direct link for programs: [Extended_Tactics_2_0_0_4.zip](https://discourse.modsinexile.com/t/battletech-extended-tactics/1859). When it is missing, the installer opens its page for you. Save it in Downloads, then press Install again.
3. A second file, for The Big Deal, comes the same way: [The Big Deal Add-On, BEX 2.0 Full Pack](https://discourse.modsinexile.com/t/the-big-deal-add-on-for-battletech-extended-tactics/631).

Everything else comes from each author's GitHub, at a fixed version that is checked after download. Asset bundles that are already in the Mods folder are kept. With "Reuse asset bundles from another game folder" they are copied from another install. Only missing ones are downloaded (12 GB for all 13).

Your old Mods folder is replaced and kept as a backup. "Undo last install" puts it back. If an undo is blocked by an open file, close that program and undo again: it goes on where it stopped. Undo also works after the game folder was moved or renamed. Mods and settings you added yourself stay in the backup; they are not carried over.

## What it installs

Every time: BEXT, the asset bundles, CAC, Expansion Pack, The Big Deal and Blacknova's Lore Pack (4th Succession War), with what the Lore Pack requires: More Missions, Company Decorations, and Colourful Flashpoints and Mission Control from the Mission Pack's download.

Optional: Heraldry Picker and Commander Abilities.

The "Also available" tab names the other mods of the [community spreadsheet](https://docs.google.com/spreadsheets/d/1WOUP5tXFidmdEVWDyvDLMNHifyPbCie_s5S-Uwgk_hw) with a link to each, and The Big Deal's [Improved Medical Upgrades](https://discourse.modsinexile.com/t/the-big-deal-add-on-for-battletech-extended-tactics/631). BEXTI does not install them. Some are marked as having led to a crash while loading in testing on the retail game.

It also adds its own small mod, `BEXTI_Fixes`. With the Expansion Pack 1.4.2, skirmish matches never finish loading; the mod fixes that. Its source and DLL are in `fixes/BextiFixes`.

## UCU marks and AI-generated art

`[UCU ✓]` works with the Unofficial Community Update, `[UCU ✗ do not use]` does not, `[UCU ?]` not tested. The marks come from the spreadsheet's "UCU ok?" column. Mods whose pictures were made with an AI image generator are marked in the list.

## How collisions are prevented

The whole Mods folder is built in a side folder first. Every file has one owner. A second mod may touch a file only when its content is the same, or when `catalog.json` has a rule for that path and that owner. Anything else stops the install before the game folder is touched. Files that two mods both need to change are merged (`src/Merging`). `BEXT-Installer\report.txt` in the game folder lists every merge and replacement.

## The Big Deal

How it is put together:

- Its CAC edition is used.
- Its whole copies of MechAffinity's settings and affinities would undo BEXT's and the Expansion Pack's, so only what they add is merged in. No chassis is placed twice, which would stop the game from loading.
- Its JwTweaks is left out when the Expansion Pack brings its own.

## Command line

Options of `BEXTI.exe`:

    --list
    --check
    --game DIR --install heraldry,cmdrabilities      (or: all, none)
    --game DIR --restore
      --source DIR    also take packages, or asset bundles, from this folder
      --offline       download nothing
    --content-hash ZIP     the contentHash of a repository zip, for catalog.json

## Changing the code

`src` has one folder per step of an install:

| Folder | What it does |
|---|---|
| `Catalog` | Reads `catalog.json`: the mods, their versions, and which files they may replace |
| `Packages` | Finds or downloads the zips and asset bundles, and lists the files in them |
| `Staging` | Builds the new Mods folder to one side, and detects collisions |
| `Merging` | Merges files that several mods change, and works out ModTek's load order |
| `Installation` | Puts the result in the game folder, with backup, undo and report. Start reading at `Installer.cs` |
| `GameFiles` | Finds the game, and file helpers |
| `Ui` | The window and the command line |

    dotnet build src -c Release -o build

## Changing a version or adding a mod

1. Edit `catalog.json`. Mods are installed in the order of that file. The fields are explained in `src/Catalog`.
2. For a `gitHubSource` package, download the repository's zip for that commit and get its `contentHash` with `--content-hash`. The other kinds use the zip's SHA-256.
3. Build, and run `--check`. It tries every possible set of options and lists any collision. It takes a few minutes.
4. When two mods have different versions of one file, decide which one is right and add a `mayReplace` rule, or write a merge in `src/Merging/SharedFileMerges.cs` when both are needed.

## License

The installer is under the [MIT License](LICENSE), except for the banner and the icon: `src/Ui/Banner.jpg` and `src/BEXTI.ico` are artwork from the game BATTLETECH and belong to their owners, and the title in `src/Ui/BannerTitle.png` is set in the font Battletech Oldstyle by Jason M. Knight, which is free for non-profit use. It contains Newtonsoft.Json, see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

The mods are not part of this repository. They belong to their authors, and are downloaded from where the authors published them. This is a fan project, not connected to the makers of BATTLETECH.
