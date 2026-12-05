# Plan

Status: [x] implemented, [~] partially implemented, [ ] planned. This is a working plan, not a commitment to unresolved rules.

## Vision

Modern superhero world with some 1990s character, facing kaiju. First-person framing with the enemy or friendly encounter ahead and possibly the player's arms at the sides. The game is a 2D deckbuilder with a standard playing-card foundation, inspired by Balatro and Slay the Spire.

## Implementation

- [~] Card foundation: card definitions have suits and values; deck piles support drawing, discarding and explicit shuffling. Aces are worth 1, Jacks 11, Queens 12 and Kings 13. Rank identity, standard deck generation, in-game cards and effect execution remain.
- [~] Club energy and bonus distribution: energy fills to the cap, with excess immediately available as bonus; divide bonus points evenly across other effect types, remainder to the first effect. The calculations exist; integration and trigger order remain.
- [ ] Encounter start: play animations, shuffle deck, draw initial hand.
- [ ] Combat: select up to five cards per play. Hearts heal, spades defend, diamonds attack, clubs build energy; club points above maximum energy support other card effects. Define target, turn and remaining resource rules first.
- [ ] Enemies use the same underlying card rules, with tailored decks and preferred moves.
- [ ] Encounter rewards: money and access to three preset card buckets for deck additions; define the exact choice and contents.
- [ ] Shops, artifacts, friendly and other events, enemy encounters, bosses, and stage bosses.
- [ ] First-person encounter presentation, optional visible arms, animations, and a 2D card interface.
- [ ] Progression, saving, balancing, audiovisual polish, and release workflow as the game takes shape.

## Current boundary

No playable encounter or visual interface is implemented. Next, settle enough of the card-play rules to build a small testable combat prototype.
