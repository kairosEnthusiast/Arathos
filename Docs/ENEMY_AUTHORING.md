# Prototype enemy authoring

## Create an enemy

1. In Unity's Project window choose **Assets > Create > Arathos > Playable Prototype Enemy**.
2. Set Display Name, Max Health, Energy Per Turn, Cards Per Turn, optional Artwork and Biomes. An empty biome list permits every biome. Energy resets and the enemy draws its configured number of cards each turn.
3. Add cards to Card Pool, with a copy count for each. Only drawn cards may be chosen. To create a card used only by enemies, choose **Assets > Create > Arathos > Enemy Card**. It is created outside the player's prototype card catalogue with Lootable disabled.
   Set Money Reward to the fixed amount awarded when this enemy dies. Add Reward Pools for Common, Uncommon, Rare, Epic or Legendary and assign each a weight and cards from the player card catalogue. Only lootable cards allowed in the current biome can be offered. These pools currently generate random prototype buckets; hand-authored bucket definitions are still to be designed.
4. Add optional Moveset rules. Each rule references a card in that pool, one condition, a threshold, a priority and optional limits. A card with no rules has priority 0. If a card has rules but none currently match, it cannot be selected. The matching rule with the highest priority decides that card's priority; the highest-priority affordable card is selected next. Equal priorities follow drawn-hand order.
5. In an encounter asset under `Assets/Arathos/Resources/PrototypeEncounters`, add an entry to Enemies and assign the enemy asset. Enemy biome restrictions must also match the encounter's location. An enemy with no valid card pool makes its encounter unavailable. An empty Enemies list uses the older single-enemy placeholder.

## Rule conditions

- **Always:** use for baseline priorities and fallback behavior.
- **Health At Or Below / Above Percent:** compare current enemy health with the chosen percentage of maximum health.
- **Turn At Least:** first encounter turn is 1.
- **Player Attacks Last Turn At Least:** number of cards containing a damage effect played by the player during their preceding turn.
- **Allies Defeated At Least:** number of the enemy's encounter allies currently defeated.

Each rule can also specify a cooldown measured in whole turns after the last use, a maximum consecutive number of uses of that card (0 means unlimited), and once per combat. These limits apply to uses within the planned sequence as well as previous turns. A rule has one main condition; separate rules are alternatives, not AND conditions.

The enemy draws, chooses its affordable cards and shows the planned order before the player's turn. Its plan stays fixed while the player acts; new health or player-attack conditions affect the next plan. After acting, planned and unused cards go to discard, and the draw pile reshuffles from discard when needed. Draw and Energy effects on enemy cards are accounted for when the visible plan is created; their targets must be Automatic or Self. The hand is limited to 10 cards. With no valid affordable card, the enemy passes.

For enemy cards, Automatic offensive effects target the player and Automatic defensive effects target the enemy using the card. The current game has one player, so selected/all opponent targets resolve to that player. See `Docs/CARD_AUTHORING.md` for implemented effects. The complete Slay the Spire 2 enemy condition and effect library is not implemented.

## Examples and limitations

The `PrototypeEnemies` folder contains sample West and East kaiju and boss assets. They draw three cards, use three energy and favor Smash or Jab, but raise Guard's priority below half health or after two player attacks. Smash has a one-turn cooldown. Their values, behavior and art are placeholders.

This priority system is inspired by patterns such as conditional branches, cooldowns and repetition limits, but it is not a copy of the complete Slay the Spire 2 state-machine system. Fixed sequences, weighted random branches, conditional combinations, summoning and arbitrary custom per-enemy scripts remain future work. See the [Slay the Spire 2 enemy AI reference](https://teemo.dev/game-design/slay-the-spire-2/systems/enemies-and-ai/).
