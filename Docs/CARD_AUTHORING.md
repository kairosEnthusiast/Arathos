# Prototype card and encounter authoring

## Create a card

1. In Unity's Project window choose **Assets > Create > Arathos > Playable Prototype Card**. It creates a card in `Assets/Arathos/Resources/PrototypeCards` and selects it.
2. Set Display Name, Description, optional Artwork, Cost and Rarity. Descriptions are plain text and must be kept in sync with effects.
   Card Set and Placeholder are authoring metadata; the prototype does not yet enforce class-specific decks or rewards. See `Docs/PLACEHOLDER_CONTENT.md` for tagged starter assets.
3. Set Starting Copies to control the number included in every new run. Enable Lootable to include it in reward buckets. Rarity is displayed, but does not weight rewards yet.
4. Leave Biomes empty for every biome, or add the biome assets where this card may appear as a reward. Biome restrictions do not remove starting cards already in the deck.
5. Add entries to Effects in the order they should resolve. Each entry has a Type, Amount and Target. Automatic targets offensive effects at the selected enemy and other effects at the player. Self, Selected Enemy, Selected Enemies and All Enemies can be chosen explicitly. Draw and Energy currently work only on Self.
6. Enter Play mode and start a fresh run; the card catalog is loaded at run start. A card with Starting Copies 0 and Lootable disabled won't appear in play. The included Recovery and Shockwave assets are examples with both settings disabled.

Click an enemy to target it; Shift-click adds or removes enemies from a group. Single-target effects use the primary selection. The example east-side encounter has two enemies.

## Effects currently supported

Cards can be marked Exhaust, Retain, Ethereal, Innate and Unplayable in the Inspector. Exhaust sends a played card to the combat-only exhaust pile; Ethereal exhausts it at turn end even if it also has Retain. Retain keeps it in hand, Innate prioritizes the opening draw, and Unplayable prevents playing it. The player's exhaust pile is inspectable in combat and cards return for the next encounter. Enemy cards use these keywords too; enemy Banish only removes the card for that combat. The ten-card hand limit currently also limits opening Innate cards. Card Type identifies Power cards for combat-scoped triggers; other type-specific rules are not yet implemented.

End Of Turn Effects on a card in the player's hand resolve before discard, retain or Ethereal. For a status that hurts through block, choose Lose Health, amount and Self. More details and limitations are in `Docs/COMBAT_EFFECTS.md`.

Effects can check statuses, health, energy, pile sizes, cards played or block; Repeat Count applies the effect separately for each hit (0 and 1 both mean once). Conditions are checked once per target before repeats. Power cards register Triggered Effects after their own play. Player powers and equipment support turn, card, health damage, block and enemy-defeat events, with optional card-type filters for card events. Triggers target Self or All Enemies and resolve in registration order; nested events are queued with a limit of 256 per chain. See `Docs/COMBAT_EFFECTS.md` for precise timing and limitations.

Choice effects can select cards from the hand for discard, exhaust or cost changes, or from discard/exhaust for retrieval. Add them in effect order, including multiple choices on one card, and set Selection Count. An unconditional first choice can be cancelled before playing; later or conditional choices must be completed after play starts. Choices require Self or Automatic, one repetition and a non-Power card; they are not supported in triggers, items or enemy cards.

Choose Discount Until Played and Choose Increase Cost Until Played change selected copies until each is successfully played, even across turns or pile moves. Exhaust Draw Top and Exhaust Discard Top move Amount cards to exhaust; Shuffle Draw Pile reshuffles the draw pile. Remove Specific Power removes up to Amount copies of the assigned Power definition from the target. Remove Buffs and Remove Debuffs clear the prototype's named status groups; see `Docs/COMBAT_EFFECTS.md` for exact contents and limitations.

Create Card adds Amount copies to hand, the top of the draw pile or the discard pile for this combat only; a full hand sends generated cards to discard. It can use a specific definition or independently sample from an authored random pool, and supports effect conditions. Discount Hand This Turn and Increase Hand Cost This Turn change costs of cards currently in hand until the next turn. Retrieve Discard Top and Retrieve Exhaust Top return cards from the top of those piles to hand. Upgrade To references another definition in the live card catalogue. On the map open Deck, then Upgrade, select a copy, preview it and confirm. The prototype currently upgrades without cost; final upgrade content and rules remain to be designed. Enemy card creation supports Self-targeted creation at execution time; enemy hand-cost and retrieval effects are not supported.

Enable Banish on a card to make it a single-use run card. Once played, that specific copy leaves combat and is removed from the run deck on victory. If the encounter is restarted or reloaded, its entry checkpoint restores the card. An event can remove a selected deck copy using `PrototypeRun.BanishCard(index)` while on the map; events and their selection UI are still to be built. Combat-generated cards marked Banish disappear on use but do not remove a run-owned copy.

Direct effects: Damage, Block, Heal, Draw and Energy. Statuses: Weakness, Vulnerable, Frail, Strength, Dexterity, Poison, Artifact, Thorns, Intangible, Regen, Doom, Strength Down and Dexterity Down. For timed statuses Amount means turns; for Poison, Strength and similar statuses it means stacks. Effects may target the player or enemies where meaningful. The encounter is a prototype and some status timing and interactions still require validation against Slay the Spire 2.

This is **not the full Slay the Spire 2 effect library**. Many card-, relic-, character- and monster-specific powers need additional systems, including status cards, richer event triggers, temporary upgrades, companions, orbs and multiplayer. Reference inventory: [Slay the Spire 2 status effects](https://sts2.wiki/status-effects/). Do not use unavailable effects as though they are implemented.

## Biomes and encounters

- Create a biome with **Assets > Create > Arathos > Biome**. West and East sample biomes are in `Resources/PrototypeBiomes` and are assigned to the prototype map's corresponding sides.
- Create an encounter with **Assets > Create > Arathos > Encounter** and put it in `Assets/Arathos/Resources/PrototypeEncounters`. Set its enemy name, health, boss flag and available biomes. An empty Biomes list makes it available everywhere.
- To use an enemy asset, add an entry to the encounter's Enemies list and assign its Enemy. Entries without an asset use placeholder name and health; if the list is empty, the single enemy name and health are used. Encounter and enemy biome restrictions must match. See `Docs/ENEMY_AUTHORING.md` for card pools and behavior rules.
- If a victory has no lootable card available in that biome, the reward screen allows the player to continue without a card bucket.
