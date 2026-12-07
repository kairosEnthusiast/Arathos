## Overview
- Date: 2026-12-07
- Prompt: 14
- Added a Unity enemy-authoring tool with configurable card pools and priority-based moves, informed by Slay the Spire 2 enemy pattern concepts.

## Mechanical Changes
- Enemy assets specify health, optional artwork, biomes, energy per turn, cards drawn and a card pool with copy counts. Enemies choose affordable cards from the cards actually drawn and show the planned order before the player's turn.
- Rules can prefer cards based on health percentage, turn number, player attacks on the preceding turn or defeated allies. Rules also support cooldowns, consecutive-use limits and once-per-combat behavior. A committed plan stays fixed until the enemy acts.
- Enemy card effects use the enemy as their source; opponent effects target the player. Enemy Draw and Energy effects are accounted for when the visible plan is built. Debuffs applied to the player during the enemy phase no longer expire immediately.
- The prototype encounters now use sample enemy assets and enemy-only card assets. Each sample has placeholder health, three energy, three draws and conditional Guard priorities; the east normal encounter contains two enemies.

## Architectural Changes
- `EnemyDefinition` holds authoring data and rules; each `Combatant` owns its runtime enemy card piles, planned cards and rule history. Encounter assets reference enemy assets, and biome restrictions and valid pools are checked before allowing a route. See `Docs/ARCHITECTURE.md`.
- Added Unity creation menus for prototype enemies and enemy-only cards and an Inspector with setup guidance. Added `Docs/ENEMY_AUTHORING.md`; updated the card guide, plan and flags.

## Questions
- What enemy health, energy, hand sizes, card pools and behaviors should the first actual kaiju have?
- How should rarity influence rewards, and what are the final biome and encounter designs?
- Which additional Slay the Spire 2-inspired conditions and mechanics should be prioritized, including fixed sequences and compound conditions?

## Recommendations for Next Steps
- Playtest and balance the sample enemies, then create the first designed kaiju and its card pool. Add more move conditions and richer intent presentation as needed.
- Continue implementing and validating the remaining requested Slay the Spire 2-inspired effect library.

## Troubleshooting
- In Unity use Assets > Create > Arathos > Playable Prototype Enemy, add card pool entries and optional rules, then assign it to an encounter's Enemies list. See `Docs/ENEMY_AUTHORING.md` for detailed steps and limits.
- Unity compiled without reported diagnostics and all 25 EditMode tests passed, including health and previous-attack conditions, energy use, debuff timing, cooldown, once-per-combat and invalid pools. A Game view capture showed a sample enemy's card plan; pointer interaction and overall balance still need playtesting.
- The rule set borrows common pattern ideas, not the complete Slay the Spire 2 condition or state-machine library. No commit was made.
