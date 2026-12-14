# Plan

Status: [x] implemented, [~] partially implemented, [ ] planned. This is a working plan, not a commitment to unresolved rules.

## Vision

Modern superhero world with some 1990s character, facing kaiju. First-person framing with the enemy or friendly encounter ahead and possibly the player's arms at the sides. The game is a 2D deckbuilder following Slay the Spire's style of hands, cards, and health.

## Implementation

- [~] Card foundation: player cards have rarity, lootable status, biomes, starting copies, ordered effects and per-effect targeting. Several core Slay the Spire 2-inspired mechanics are present; the complete effect library, upgrades, card instances and rarity-weighted rewards remain. A custom Editor creation menu and prototype card styling are available.
- [~] Card lifecycle: player keywords include single-use Banish; enemies use core card keywords for their own combat piles. Run copy IDs follow draw, discard and hand. An inspectable player exhaust pile, basic conditional/repeated effects, three power/equipment triggers, map upgrade UI, combat-only card creation and temporary hand discounts exist. Actual upgrade definitions are deferred until near completion. Event UI, combat upgrade effects, broader costs, conditions/events and enemy powers remain. Permanent creation is not currently needed.
- [ ] Move upgrade UI access from the unrestricted map to explicit battle or event calls; define the invocation and costs when those mechanics are implemented.
- [~] Starter content: 24 tagged original placeholder cards in General, Mutant and Agent sets and 12 tagged original items are available outside the live catalogues. Set membership is authoring metadata only. The requested complete reference collections, class selection, class-specific rewards and unsupported mechanics remain outstanding; see `Docs/PLACEHOLDER_CONTENT.md` and `Docs/EFFECTS_REFERENCE.md`.
- [~] Reference balance research: partial numeric inventories list 281 card rows and 240 item rows. They require manual verification and conversion to tagged assets; missing values and mechanics must not be interpreted as zero.
- [~] Encounter start: prototype shuffles both decks and draws a hand; animations remain.
- [~] Combat: prototype encounters can have multiple enemies and cards can target one, a selected group or all. Health, energy, basic effects and status durations exist for player and enemies. Full status interactions and enemy multi-card turns remain.
- [~] Enemies have configurable assets with health, biomes, card pools, energy, draw and priority rules. They plan and show multiple affordable cards, including health and previous-player-attack conditions. More complex state machines, authored enemy content and animations remain.
- [~] Encounter rewards: each enemy pays fixed money and has weighted rarity card pools. The prototype offers three random three-card buckets with a simple deck-composition bias. Hand-authored buckets, finalized build profiling and item/relic rewards remain.
- [~] City map: starts at one point with four separate routes, two on each side, leading to a west or east boss. Sides use biome assets; encounters and card rewards filter by biome. Run health, deck and an equipment inventory are available on the map. Route art, content and full city design remain.
- [ ] Illustrated city sections in layered artwork, with hover scaling, encounter/location information, route markers, a legend and keyword-information icons or tooltips.
- [~] Inventory: a map screen shows money, a paper doll, bag, three active consumable slots and relic list. Equipment supports max HP, combat-start effects and combat-granted cards; consumables can target selected enemies. Acquisition, set bonuses, expanded event triggers and final presentation remain.
- [~] Artifacts: a reserved top-of-screen bar exists; acquiring artifacts and their effects remain. Shops, events, bosses and stage bosses remain.
- [~] First-person encounter layout: centered enemy sprite space, background slot, enemy health above, player energy and health at left, draw and discard at right, cards below. Optional enemy idle frames can loop. Background art, player arms, action animations and final UI remain.
- [~] Card presentation: placeholder cards travel from the draw-pile area into the hand and ease into position; drag to rearrange or click to play. Production UI, polish, drag-to-target and full animation feedback remain.
- [~] Run saving: one versioned local slot covers map, encounter-entry and reward checkpoints, with a previous-save backup. Full battle state, advanced item/relic systems, future-state migrations, progression, balancing and polish remain.

## Current boundary

`Assets/Arathos/Scenes/PrototypeEncounter.unity` starts at a run menu and contains a placeholder combat, reward and city route loop. The run carries money, health, equipment, relic IDs and its growing deck between fights and local checkpoints. Player cards and enemy reward pools are configurable; bosses currently share placeholder behavior. Shops, production item/relic systems and varied enemies remain.
