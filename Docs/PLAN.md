# Plan

Status: [x] implemented, [~] partially implemented, [ ] planned. This is a working plan, not a commitment to unresolved rules.

## Vision

Modern superhero world with some 1990s character, facing kaiju. First-person framing with the enemy or friendly encounter ahead and possibly the player's arms at the sides. The game is a 2D deckbuilder following Slay the Spire's style of hands, cards, and health.

## Implementation

- [~] Card foundation: player cards have rarity, lootable status, biomes, starting copies, ordered effects and per-effect targeting. Several core Slay the Spire 2-inspired mechanics are present; the complete effect library, upgrades, card instances and rarity-weighted rewards remain. A custom Editor creation menu and prototype card styling are available.
- [~] Encounter start: prototype shuffles both decks and draws a hand; animations remain.
- [~] Combat: prototype encounters can have multiple enemies and cards can target one, a selected group or all. Health, energy, basic effects and status durations exist for player and enemies. Full status interactions and enemy multi-card turns remain.
- [~] Enemies have configurable assets with health, biomes, card pools, energy, draw and priority rules. They plan and show multiple affordable cards, including health and previous-player-attack conditions. More complex state machines, authored enemy content and animations remain.
- [~] Encounter rewards: victory automatically grants placeholder money and offers three randomized buckets of three basic cards; one bucket adds its cards to the run deck. Proper bucket definitions, balance and rewards remain.
- [~] City map: starts at one point with four separate routes, two on each side, leading to a west or east boss. Sides use biome assets; encounters and card rewards filter by biome. Run health, deck and an equipment inventory are available on the map. Route art, content and full city design remain.
- [ ] Illustrated city sections in layered artwork, with hover scaling, encounter/location information, route markers, a legend and keyword-information icons or tooltips.
- [~] Inventory: a placeholder paper doll has head, body, hands, legs and accessory slots. Two sample items can be equipped or removed, without gameplay effects; real items, stats and persistence remain.
- [~] Artifacts: a reserved top-of-screen bar exists; acquiring artifacts and their effects remain. Shops, events, bosses and stage bosses remain.
- [~] First-person encounter layout: centered enemy sprite space, background slot, enemy health above, player energy and health at left, draw and discard at right, cards below. Optional enemy idle frames can loop. Background art, player arms, action animations and final UI remain.
- [~] Card presentation: placeholder cards travel from the draw-pile area into the hand and ease into position; drag to rearrange or click to play. Production UI, polish, drag-to-target and full animation feedback remain.
- [ ] Progression, saving, balancing, audiovisual polish, and release workflow as the game takes shape.

## Current boundary

`Assets/Arathos/Scenes/PrototypeEncounter.unity` starts on the map and contains a placeholder combat, reward and city route loop. The run carries money, health, equipment and its growing deck between fights. Player cards are configurable assets; bosses currently differ only in name and health. Saves, shops and varied enemies remain.
