## Overview
- Date: 2026-12-07
- Prompt: 17
- Added three map-managed consumable slots and combat controls; confirmed equipment and slot changes remain locked throughout combat, including after reload.

## Mechanical Changes
- Select an active consumable slot in the map inventory, then choose a consumable from the bag to assign or swap it. X returns it to the bag. Only active consumables can be used in combat; use consumes one copy.
- Consumables use ordered effects targeting the player or all enemies. Restarting or reloading a fight restores the encounter-entry consumables; victory saves the remaining slots.

## Architectural Changes
- Item definitions now distinguish equipment from consumables. Consumables reuse the card effect resolver, while PrototypeRun enforces map-only equipment and slot management.
- Save version 3 records active slots and snapshots them at encounter entry. Versions 1 and 2 load with empty active slots. See Docs/ARCHITECTURE.md and Docs/SAVING_AND_REWARDS.md.

## Questions
- Is restarting the same encounter from its entry checkpoint, including restoring used consumables, the desired behavior after closing the game mid-fight? This is the current implementation.
- Should equipment max-HP changes adjust current HP as implemented, or should another rule apply?
- What should final rarity weights, build tags, item/relic rules and shop economy be?

## Recommendations for Next Steps
- Reminder: author actual reward buckets by hand in a script or data assets, with rarity and synergy tags. Consider tracking cards actually played as well as deck composition.
- Add consumable acquisition and targeted single-enemy effects when needed, and continue the remaining Slay the Spire 2-inspired effect library.

## Troubleshooting
- In Unity create an item, set Kind to Consumable, add Use Effects and set Starting Copies above zero to test it in a new run. Assign it from the map inventory before entering combat; see Docs/ITEM_AUTHORING.md.
- Unity compiled and all 41 EditMode tests passed, including slot locking, encounter-entry restoration, older-save migration, item use and victory persistence. Manual UI interaction still needs verification. No commit was made.
