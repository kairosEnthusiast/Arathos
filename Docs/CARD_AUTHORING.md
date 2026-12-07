# Prototype card and encounter authoring

## Create a card

1. In Unity's Project window choose **Assets > Create > Arathos > Playable Prototype Card**. It creates a card in `Assets/Arathos/Resources/PrototypeCards` and selects it.
2. Set Display Name, Description, optional Artwork, Cost and Rarity. Descriptions are plain text and must be kept in sync with effects.
3. Set Starting Copies to control the number included in every new run. Enable Lootable to include it in reward buckets. Rarity is displayed, but does not weight rewards yet.
4. Leave Biomes empty for every biome, or add the biome assets where this card may appear as a reward. Biome restrictions do not remove starting cards already in the deck.
5. Add entries to Effects in the order they should resolve. Each entry has a Type, Amount and Target. Automatic targets offensive effects at the selected enemy and other effects at the player. Self, Selected Enemy, Selected Enemies and All Enemies can be chosen explicitly. Draw and Energy currently work only on Self.
6. Enter Play mode and start a fresh run; the card catalog is loaded at run start. A card with Starting Copies 0 and Lootable disabled won't appear in play. The included Recovery and Shockwave assets are examples with both settings disabled.

Click an enemy to target it; Shift-click adds or removes enemies from a group. Single-target effects use the primary selection. The example east-side encounter has two enemies.

## Effects currently supported

Direct effects: Damage, Block, Heal, Draw and Energy. Statuses: Weakness, Vulnerable, Frail, Strength, Dexterity, Poison, Artifact, Thorns, Intangible, Regen, Doom, Strength Down and Dexterity Down. For timed statuses Amount means turns; for Poison, Strength and similar statuses it means stacks. Effects may target the player or enemies where meaningful. The encounter is a prototype and some status timing and interactions still require validation against Slay the Spire 2.

This is **not the full Slay the Spire 2 effect library**. Many card-, relic-, character- and monster-specific powers need systems that do not yet exist, including exhaust and retain piles, status cards, event triggers, temporary upgrades, companions, orbs and multiplayer. Reference inventory: [Slay the Spire 2 status effects](https://sts2.wiki/status-effects/). Do not use unavailable effects as though they are implemented.

## Biomes and encounters

- Create a biome with **Assets > Create > Arathos > Biome**. West and East sample biomes are in `Resources/PrototypeBiomes` and are assigned to the prototype map's corresponding sides.
- Create an encounter with **Assets > Create > Arathos > Encounter** and put it in `Assets/Arathos/Resources/PrototypeEncounters`. Set its enemy name, health, boss flag and available biomes. An empty Biomes list makes it available everywhere.
- To use an enemy asset, add an entry to the encounter's Enemies list and assign its Enemy. Entries without an asset use placeholder name and health; if the list is empty, the single enemy name and health are used. Encounter and enemy biome restrictions must match. See `Docs/ENEMY_AUTHORING.md` for card pools and behavior rules.
- If a victory has no lootable card available in that biome, the reward screen allows the player to continue without a card bucket.
