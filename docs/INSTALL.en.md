# Install, sources and upgrades

> **中文**: [`INSTALL.md`](INSTALL.md) · Current version: **0.8.7** (`mod/mod_info.yaml`; requires Spaced Out!, built against game build 766861).
>
> Start here as a player. For what changed in a version see [`CHANGELOG.en.md`](CHANGELOG.en.md); for a specific error see [`SUPPORT.en.md`](SUPPORT.en.md).

## Choose a source

| Source | Best for | Link |
|---|---|---|
| **Steam Workshop** | Playing with automatic updates | [Slime Expansion Pack on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860300081) |
| **GitHub Release package** | Offline copy or manual management | [PuddingSlimes-0.8.7.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.7/PuddingSlimes-0.8.7.zip) |
| **Source archive / build it yourself** | Modding or contributing | [PuddingSlimes-0.8.7-Source.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.7/PuddingSlimes-0.8.7-Source.zip) · [Build guide](../BUILD.md) |

**Enable only one copy: Workshop or local.** Having both active loads the mod twice. Disable the other copy in the Mods menu and restart before switching.

## Install (local / Release package)

1. Close the game and back up your saves. A new colony is recommended for a first run.
2. Open your Windows Documents folder and go to `Klei\OxygenNotIncluded\mods\local`. Create `mods` or `local` if missing.
3. When upgrading, move the old `PuddingSlimes` folder **outside** `mods` first to avoid duplicate loading.
4. Extract the entire `PuddingSlimes` folder into `local`. The correct path is `mods\local\PuddingSlimes\mod.yaml`, with `PuddingSlimes.dll` beside it.
5. Start the game, enable `slime | 史莱姆` in Mods and restart when prompted.

A bilingual copy of these steps ships with every release as [`mod/INSTALL.txt`](../mod/INSTALL.txt).

## Upgrading and saves

- **Back up saves before updating.** Test with a save copy first, then continue your main colony.
- Nitric acid and the standalone Urea Synthesizer from test builds have been removed; those objects may be lost from old saves. Produce urea in the **Gas Reactor** instead, and check fertilizer orders.
- New terrain (Wet Valley, Sulfur Sea) is generated only in **new colonies**; existing maps keep their terrain.
- Check ingredient stocks for jelly and Titanium Welding Station orders after updating.
- Saves containing mod items or critters are not guaranteed to work with the mod disabled. Keep backups before uninstalling.

## Where to start

In a **Sandbox** colony, spawn a Blue Slime, offer Meal Lice or Bristle Berries, and place a tile with more than 350 kg of Water nearby. Select it to see the Hydrated status, then open the Codex for other species, materials and recipes. Experience rescue storylines in normal gameplay — Sandbox spawns do not count as story rescues.

For gameplay guides (ranching, chemistry, brewing, trade, royal story, rockets), see the [Workshop description](workshop/Workshop-en.md) and the [web wiki](https://pudding-0101.github.io/PuddingSlimes-Wiki/) (follows your browser language, Chinese or English).

## Language and community translations

In-game text follows the game language: Chinese locales see Chinese, other locales see English, and player `.po` packs can override either with fallback to built-in text. Configuration directory and format are documented in the [translation guide](../mod/translations/README.md), [template](../mod/translations/template.pot) and [Korean example](../tools/Localization/ko.example.po).

## Uninstalling

1. Close the game and back up your saves.
2. Workshop: unsubscribe on Steam. Local: delete `mods\local\PuddingSlimes`.
3. If a save still contains mod items or critters, keep the mod enabled or continue from a backup.

## Verification

Every GitHub Release includes `SHA256SUMS.txt` and `runtime.json` in the matching [`docs/releases/`](releases/) directory so you can verify your download.
