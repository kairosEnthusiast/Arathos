# Saving, inventory and rewards

## Save checkpoints

The prototype has one local run save, stored as `run-save.json` under Unity's `Application.persistentDataPath`; it is not automatically synchronized between computers. The menu provides Continue and New Run. A previous checkpoint is kept as `run-save.json.bak`; if the main save cannot load, the menu offers Load Backup. Creating a new run replaces the current slot, retaining the previous file as the backup.

The game saves after starting a run, entering an encounter, completing a battle, choosing a reward, and changing equipment on the map. A save contains the run's deck by persistent card ID, health, money, map position, bag and equipped items, relic IDs, random-state history, selected encounter and pending reward buckets. If interrupted during combat, the current prototype restores the chosen encounter from its entry checkpoint, including the entry health and the same encounter seed. It does not preserve battle state or money gained during the interrupted battle. The in-combat Restart Fight control uses that same checkpoint rather than starting a new run.

Card and encounter assets have serialized persistent IDs. Renaming or moving an asset preserves the ID; duplicating an asset may duplicate its ID and cause saving to fail until the duplicate is replaced with a newly created asset. Missing or duplicate IDs and unsupported save versions cause an error rather than silently dropping data. Do not edit the hidden IDs on assets referenced by existing saves.

Version 4 assigns a stable ID to each run deck copy; versions 1 to 3 migrate their card definitions to separate copies. Authored items and the three active consumable slots use stable item IDs; version 1 and 2 saves load with empty active slots. Version 1 placeholder names and slots are retained. Missing, duplicate or slot-changed definitions cause a load error instead of silently losing data. Relics are stored as IDs only. Future persistent run state must be explicitly added to the save schema, validation and tests; it is not captured automatically.

## Inventory

Open Inventory from the map's upper right. The prototype screen shows money, a paper doll, bag, three active consumable slots and stored relic IDs. Click a bag equipment item to equip it; click an occupied equipment slot to remove it. Select a consumable slot, then click a bag consumable to assign or replace it; X returns it to the bag. Equipment and consumables can only be rearranged on the map. Combat shows the active consumables, which can be used once; other bag items cannot be used. The original two items are placeholders; see `Docs/ITEM_AUTHORING.md`. The bag is scrollable and has no capacity limit. Changes save immediately.

If combat is restarted or reloaded, the encounter-entry checkpoint restores active consumables used during the interrupted attempt. After victory, the reward checkpoint records the remaining consumables.

Equipment-granted cards are mixed into the ordinary combat deck before it is shuffled. Reloading or restarting reconstructs the same opening hand and draw order from the saved encounter seed, provided the deck, equipment definitions and shuffle implementation have not changed. The actual shuffled order is not serialized; changes to game content or shuffle logic may change the result across versions.

Cards with Banish are removed from the run when their use is committed at victory. Reloading or restarting combat restores the entry deck. Banish can leave a run deck empty; that state can be saved and loaded.

## Enemy rewards and deck style

Each enemy has a fixed Money Reward and optional rarity pools: Common, Uncommon, Rare, Epic and Legendary. Each pool has a weight and a list of cards. Defeated enemies pay once and contribute their pools; the current prototype rolls three buckets by pool weight and samples three eligible cards from each selected pool. A card must be in the player catalogue, lootable and available in the current biome. If there are no eligible cards, the reward screen allows continuing without a bucket. Example enemies currently have Common pools only.

The prototype derives a `DeckProfile` by counting attack, heavy-attack (at least 10 base damage) and debuff cards, including duplicate copies. It gives matching cards modest extra sampling weight while preserving a chance for other cards. The thresholds and weights are placeholders; this measures deck composition, not the player's actual combat behavior.

**Reminder:** hand-author the actual reward buckets in a script or data assets as requested. Give buckets explicit rarity and synergy tags, then use weighted selection against a transparent build profile rather than hard-filtering the player into one style. Consider tracking actual cards played and damage/effects used in addition to deck composition, and keep some off-build choices. A shop and item/relic rewards remain future work.
