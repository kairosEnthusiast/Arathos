## Overview
- Date: 2026-12-07
- Prompt: 15
- Added prototype run checkpoint saving, a dedicated map inventory screen, enemy money and rarity pools, and a basic deck-style profile for reward selection.

## Mechanical Changes
- A Continue/New Run menu loads or starts the local run. Checkpoints retain deck, health, money, map position, placeholder bag/equipment, relic IDs, random-state history, selected encounter and pending reward buckets. Combat reloads at encounter entry; battle state and money earned during an interrupted fight are not retained. Restart Fight uses the same checkpoint.
- The map's upper-right Inventory button opens a full-screen paper doll, scrollable bag, relic list and money display. Placeholder items can be equipped or removed and are saved.
- Enemies have fixed money rewards and Common, Uncommon, Rare, Epic and Legendary weighted card pools. Money is credited once per enemy death. The prototype samples three-card buckets from eligible enemy pools and modestly weights cards matching the run's attack, heavy-attack and debuff composition. Sample enemy pools currently contain Common cards only.

## Architectural Changes
- Added versioned `RunSaveData`, atomic file replacement with a previous-checkpoint backup, card and encounter persistent IDs, save validation and restore. Added a project instruction to include future persistent state in the schema and tests. See `Docs/ARCHITECTURE.md` and `Docs/SAVING_AND_REWARDS.md`.
- Added `DeckProfile` and enemy reward pool configuration. Updated the plan, flags and enemy authoring guide.

## Questions
- Is restarting the same encounter from its entry checkpoint the desired behavior after closing the game mid-fight? This is the current implementation.
- What should final rarity weights, build tags, item/relic rules and shop economy be?

## Recommendations for Next Steps
- Reminder: author the actual reward buckets by hand in a script or data assets, with rarity and synergy tags. Consider tracking cards actually played as well as deck composition.
- Build real item/relic definitions and effects, a shop, version migrations and broader save/load playtests. Continue the remaining Slay the Spire 2-inspired effect library.

## Troubleshooting
- Saves use Unity's local `Application.persistentDataPath` and do not sync across computers. The menu offers the prior backup after a load error. Duplicated or missing card IDs stop saving/loading instead of silently losing data.
- Unity compiled and 34 EditMode tests passed during implementation, covering encounter-entry restore, pending rewards, random continuity, inventory, relic IDs and money. Additional failure/recovery tests were added afterward; the latest runtime and test sources compiled against Unity assemblies, and repeated file replacement was checked separately, but the final Unity test run could not be completed because the Editor was reconnecting.
- A Game view capture showed the inventory layout; real pointer interactions and a complete save/restart playthrough still need manual verification. No commit was made.
