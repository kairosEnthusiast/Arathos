# Plan

Status: [x] implemented, [~] partially implemented, [ ] planned. This is a working plan, not a commitment to unresolved rules.

## Vision

Modern superhero world with some 1990s character, facing kaiju. First-person framing with the enemy or friendly encounter ahead and possibly the player's arms at the sides. The game is a 2D deckbuilder following Slay the Spire's style of hands, cards, and health.

## Implementation

- [~] Card foundation: reusable card definitions and deck piles exist. The encounter prototype currently uses its own temporary move data; data-driven card effects and presentation remain.
- [~] Encounter start: prototype shuffles both decks and draws a hand; animations remain.
- [~] Combat: one playable prototype encounter has health, energy, hands, attack and block cards, enemy actions, victory, defeat and restart. All values and UI are temporary.
- [~] Enemies have their own deck and preferred moves. The prototype kaiju draws two candidates and chooses one attack-favored move. Planned: each monster has its own strategy script, plays multiple affordable cards up to its energy, and can react to the player's previous turn.
- [~] Encounter rewards: victory automatically grants placeholder money and offers three randomized buckets of three basic cards; one bucket adds its cards to the run deck. Proper bucket definitions, balance and rewards remain.
- [~] City map: starts at one point with four separate routes, two on each side, leading to a west or east boss. Run health, deck and an equipment inventory are available on the map. Route art, content and full city design remain.
- [~] Inventory: a placeholder paper doll has head, body, hands, legs and accessory slots. Two sample items can be equipped or removed, without gameplay effects; real items, stats and persistence remain.
- [~] Artifacts: a reserved top-of-screen bar exists; acquiring artifacts and their effects remain. Shops, events, bosses and stage bosses remain.
- [~] First-person encounter layout: centered enemy sprite space, background slot, enemy health above, player energy and health at left, draw and discard at right, cards below. Optional enemy idle frames can loop. Background art, player arms, action animations and final UI remain.
- [ ] Progression, saving, balancing, audiovisual polish, and release workflow as the game takes shape.

## Current boundary

`Assets/Arathos/Scenes/PrototypeEncounter.unity` starts on the map and contains a placeholder combat, reward and city route loop. The run carries money, health, equipment and its growing deck between fights. Bosses currently differ only in name and health; production cards, saves, shops and varied enemies remain.
