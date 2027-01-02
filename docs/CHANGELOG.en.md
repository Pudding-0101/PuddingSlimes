# Changelog

> **中文**: [`CHANGELOG.md`](CHANGELOG.md) · Version-by-version originals in [`updates/`](updates/); GitHub releases and checksums in [`releases/`](releases/).
>
> The front pages ([`README.en.md`](../README.en.md) / [`README.md`](../README.md)) do not list version history. General upgrade notes live in [`INSTALL.md`](INSTALL.md).

---

## 0.8.7 (2027-01-02)

- Wine Casks resume standard wine deliveries after auto-bottling or piping out all Cellar Reserve; the next batch ages for a fresh 50 cycles once it reaches the selected fill level. Manual emptying still pauses deliveries, and a blocked pipe keeps the remaining wine.
- All Culture Dish and Advanced Culture Dish recipes now use the Ranching work priority. Ingredient deliveries, skill requirements and crafting times are unchanged.
- Adjusted outlines on 3 sets of rock debris, 7 slime sprite sheets and 7 building sprite sheets; placement outlines unchanged.
- Plainer wording: trading post progress reads "Trading", Bionic Load spells out the 20-point cluster cap, and red-to-green signals and white/green/blue ports get a short explanation on first mention. The web wiki is updated to match and follows the browser language by default.

Originals: [0.8.7.en.md](updates/0.8.7.en.md) · [0.8.7.md](updates/0.8.7.md)

## 0.8.6 (2027-01-02)

- Wine Casks gain Auto-Bottle and Pipe Output, set per cask; existing saves default to manual pickup. Automatic output handles only Cellar Reserve aged 50 cycles: bottles hold up to 2 kg each, pipes output up to 10 kg/s from the bottom-right green port.
- A blocked or mismatched pipe leaves wine in the cask. Settings persist after emptying, but the next batch needs delivery enabled again.
- Blazing Steel Slimes pause smelting when called for care, being cared for, or when hungry with food selected. Hungry slimes can seek food when oxygen runs out; smelting resumes with batch progress and absorbed oxygen preserved.

Originals: [0.8.6.en.md](updates/0.8.6.en.md) · [0.8.6.md](updates/0.8.6.md)

## 0.8.5 (2027-01-01)

- Slime Codex lists hatchling and adult death drops separately: adults show total mass and cores first, then per-crystal or egg mass, with the remainder as gel.
- Selecting a Slime now shows expected split products and the current reason for waiting.
- Trading posts, portals, bionic equipment and reactors have step-by-step instructions; gel, alloys and elements separate uses from quantities. Recipes, numbers, drop rules and save format unchanged.

Originals: [0.8.5.en.md](updates/0.8.5.en.md) · [0.8.5.md](updates/0.8.5.md)

## 0.8.4 (2027-01-01)

- Advanced and Royal Bionic Slimes can turn compost heaps with Operating enabled; tier II and higher units can dismantle marked buildings with Building enabled.
- Chip delivery priority (1–9, default 5) is configurable per chassis in Bionic Skills, with immediate updates to existing delivery orders. Fixed a ladder-to-door movement timeout.
- Fermentation Kegs, Wine Casks and Bar Counters accept the full building wood category (Wood, Plywood, Gum Wood) at unchanged costs. Fermentation Kegs vent CO₂ through Airflow and Mesh Tiles above.

Originals: [0.8.4.en.md](updates/0.8.4.en.md) · [0.8.4.md](updates/0.8.4.md)

## 0.8.3 (2027-01-01)

- Adult Resin Slimes gain Advanced Hydration from at least 423.5 kg of Concentrated Nutrient Solution per tile, raising Bubble Slime Egg chance by 1 percentage point per 60 s up to 100%. Bubble Slimes eat Plastic, excrete Foam Gel and adults can fly in a vacuum.
- Algae Photobioreactor (Photosynthesis 800 g/s O₂, Biological Denitrification 400 g/s N₂, 600 W, +25% at 8,000 lux average across the top four tiles); Tungsten Steel at the Metal Refinery; stockpiles for the Advanced Farm Station.
- Royal tech can be previewed while still locked before the reunion. Fixed a missing-skill false alarm for bionic workstations and a duplicate-registration crash on load.

Originals: [0.8.3.en.md](updates/0.8.3.en.md) · [0.8.3.md](updates/0.8.3.md)

## 0.8.2 (2026-12-31)

- Heating a cell of Aqueous Ammonia releases 80% steam and 20% ammonia gas; melting Titanium Nitride produces 77% molten titanium and 23% nitrogen gas. Launched TNT is protected from chain reactions during horizontal flight and free fall, and can chain after landing on a solid tile; its five-second fuse still starts at launch.
- Fixed portal and freight link errors when loading another save in the same session. Advanced Farm Station moved to Farming and Interstellar Freight Link to Shipping.
- Consolidated 14 building registrations, reserved animation memory up front and fixed color warnings in six animation sets.

Originals: [0.8.2.en.md](updates/0.8.2.en.md) · [0.8.2.md](updates/0.8.2.md)

## 0.8.1 (2026-12-31)

- Fixed startup failure when only the Spaced Out! DLC was enabled; cold boots, new worlds and old-save loads pass with base game 766861 and all DLCs.

Originals: [0.8.1.en.md](updates/0.8.1.en.md) · [0.8.1.md](updates/0.8.1.md)

## 0.8.0 (2026-12-31)

- Added Creeper and Lightning Creeper Slimes, culturing Creeper Crystals in the Pulse Reactor, Joyful Bursts, Blast Generators and TNT Dispensers; blast-proof materials and chain-detonation rules.
- Interstellar Portals for Duplicants and critters, three-lane Interstellar Freight Links, and 100 kW Superconducting Wires, Bridges and Transformers.
- Gas Reactor synthesizes Ammonia, Aqueous Ammonia and Urea; advanced micronutrients, ammonia water recovery and Mixed Effluent processing; Pulse Reactor produces Royal Solvent, Titanium Nitride and Neutron Alloy.
- Five-cycle stomach capacity, Royal Bionic chassis with independent Research and Piloting skills, and multiple pathing, care and blast-targeting fixes.

Originals: [0.8.0.en.md](updates/0.8.0.en.md) · [0.8.0.md](updates/0.8.0.md)

## 0.7.0 (2026-12-26 to 2026-12-31, four incremental updates)

- Chemistry & brewing: Wet Valley and Sulfur Sea resources, mixing, settling, extraction, distillation and brewing with 50-cycle aging; Infinite Trading Post for credits and barter. Fractionation column is not open yet.
- Seeds & new recipes: six planting materials enter the Printing Pod pool by cycle; two new desserts and two drinks.
- Titanium Remnant: Lab start TIREM-C, Emergency Research Archive with two blueprints, routes to Dewdrop Shard and Frost Ridge.
- Community translations: 1,782 translatable strings with optional player `.po` packs; research tips and Codex drop weights.

Originals: [0.7.0.en.md](updates/0.7.0.en.md) · [0.7.0-food.en.md](updates/0.7.0-food.en.md) · [0.7.0-remnant.en.md](updates/0.7.0-remnant.en.md) · [0.7.0-translations.en.md](updates/0.7.0-translations.en.md) · [0.7.0-codex.en.md](updates/0.7.0-codex.en.md)

## 0.6.1 and earlier

- R43: Interstellar Phone Booth null-reference and call-interruption fixes ([r43.md](updates/r43.md)).
- R35–R42: two-stage escape, Gamma Firefly conditions, experiment idle expressions, Slime and Chemistry build menus and Codex, bionic charging station, Solid Oxidizer Tank.
- Older 0.5.26 and earlier notes live in [`README.history.md`](../README.history.md); development snapshots in [`PROGRESS.md`](../PROGRESS.md).

---

> Release packages and checksums are in [`releases/`](releases/); internal progress and test counts in [`PROGRESS.md`](../PROGRESS.md) are snapshots, not current-version promises.