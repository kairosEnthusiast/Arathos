# Item authoring

In Unity, right-click the Project window and choose **Create > Arathos > Playable Prototype Item**. The asset is created in `Assets/Arathos/Resources/PrototypeItems` and selected for editing. This folder is required for items to load and saved item IDs to resolve. Create a fresh asset rather than duplicating an existing one, as duplicated IDs are rejected.

Set a display name, description, optional artwork, and paper-doll slot. Set **Starting Copies** to one or more to place the item in the bag on a new run; changing this does not add it to an existing run. There is no item drop or shop yet. Equip from the map inventory. Hover over a bag item or equipment slot to see its description and effects.

**Max Health Bonus** increases maximum HP while equipped. Equipping increases current HP by the change in maximum; removing it reduces current HP by the same amount, clamped to at least 1. Swapping items uses the net difference. These rules are provisional.

Add **Combat Start Effects** in the order they should resolve. Each entry uses the same implemented effect and status rules as cards. Target Player or All Enemies; Draw and Energy only work on Player. Effects happen once after the opening hand and energy are set. Example: Strength 2 on Player and Weakness 1 on All Enemies. Heal restores current HP at combat start up to maximum. Equipment is applied by slot order: Head, Body, Hands, Legs, Accessory. Saved combats restart from the encounter entry and apply these effects once again.

For a consumable, set **Kind** to Consumable and add **Use Effects**. These resolve in order on the player, selected enemy or all enemies and consume one copy when used; Draw and Energy only work on the player. Max Health Bonus and Combat Start Effects are equipment-only. In the map inventory, select one of the three active slots, then click a consumable in the bag to assign or swap it. X returns the active item to the bag. Only active slots appear in combat, and only those items can be used there. Changing equipment and active slots is locked during combat, including after reloading or restarting a fight.

Equipment can have Granted Cards entries with a definition and copy count. They are shuffled into the player's normal combat deck while the equipment is worn, drawn like other cards, restored at encounter reload with the same encounter seed, and do not enter the saved run deck. Innate cards still use their usual opening-hand priority.

Combat checkpoints restore the consumables present on entry, including ones used during an interrupted fight; victory saves their remaining state. The effect list covers the card effects implemented so far, not every Slay the Spire 2 power. Item rarity, set bonuses, loot distribution and shop are not implemented. Artwork is stored but not displayed in the prototype bag. The old Training Mask and Training Jacket remain effect-free placeholders.
