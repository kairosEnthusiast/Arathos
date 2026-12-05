# Plan

Status: [x] implemented, [~] partially implemented, [ ] planned. This is a working plan, not a commitment to unresolved rules.

## Vision

Modern superhero world with some 1990s character, facing kaiju. First-person framing with the enemy or friendly encounter ahead and possibly the player's arms at the sides. The game is a 2D deckbuilder following Slay the Spire's style of hands, cards, and health.

## Implementation

- [~] Card foundation: reusable card definitions and deck piles exist. The encounter prototype currently uses its own temporary move data; data-driven card effects and presentation remain.
- [~] Encounter start: prototype shuffles both decks and draws a hand; animations remain.
- [~] Combat: one playable prototype encounter has health, energy, hands, attack and block cards, enemy actions, victory, defeat and restart. All values and UI are temporary.
- [~] Enemies have their own deck and preferred moves. The prototype kaiju draws two candidates, chooses the more offensive one and discards the other; richer enemy-specific data and behaviors remain.
- [ ] Encounter rewards: money and access to three preset card buckets for deck additions; define the exact choice and contents.
- [ ] Shops, artifacts, friendly and other events, enemy encounters, bosses, and stage bosses.
- [ ] First-person encounter presentation, optional visible arms, animations, and a 2D card interface.
- [ ] Progression, saving, balancing, audiovisual polish, and release workflow as the game takes shape.

## Current boundary

A standalone placeholder encounter is available in `Assets/Arathos/Scenes/PrototypeEncounter.unity`. It is not connected to progression or production card assets. Next, test and refine the feel, then replace the temporary UI and hardcoded moves with configurable game content.
