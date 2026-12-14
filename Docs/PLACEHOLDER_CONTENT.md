# Placeholder content

## Reference balance inventories

`Docs/REFERENCE_BALANCE_CARDS.csv` contains 281 reference rows mapped to Mutant, Agent and General, using the [community card dataset](https://github.com/NightCodeOfficial/sts2-data). `Docs/REFERENCE_BALANCE_ITEMS.csv` contains 240 rows parsed from the [KOTC item catalogue](https://knock-on-the-coffin-lid.fandom.com/wiki/Items). These are partial research inventories, not playable assets or complete imports. Automated extraction only recognizes a few simple numeric patterns; blank fields do not mean no effect, and extracted numbers can omit conditions, targets, variants or timing. Validate every row against the source before implementing. The card dataset may not match the user's v0.107.1 copy or current STS2. Costs, upgrades and many effects remain missing; KOTC variants and different equipment slots need manual review. No reference descriptions, art or flavor text are included.

`Assets/Arathos/Placeholders` contains 24 original starter card concepts (eight each for Mutant, Agent and General) and 12 original item concepts. They are inspired by broad deckbuilder and equipment mechanics; they are not copies or a complete import of the reference games' content. They do not use reference-game artwork or card text. Values are provisional.

Every asset has the Unity label `Placeholder` and a Placeholder checkbox. Search the Project window for `l:Placeholder`, or find everything under the dedicated folder. Remove or adapt these assets before release. Each card also has a Card Set field: General, Mutant or Agent. This is authoring metadata only; player class selection and set-specific rewards have not been implemented.

The placeholder folder is outside `Resources` and is not included in the live run catalogue. To test a card, move it into `Assets/Arathos/Resources/PrototypeCards`, set Starting Copies or Lootable, and start a new run. Enemy reward pools must explicitly include a lootable card to offer it. To test an item, move it into `Assets/Arathos/Resources/PrototypeItems` and set Starting Copies. Start a new run to receive it in the bag. Moving assets in Unity preserves their IDs; deleting or moving an item/card out of the catalogue after saving a run can make that save unloadable.

Card and item effects are limited to what Arathos currently implements. The [effects reference](EFFECTS_REFERENCE.md) lists indexed reference names and systems still missing. A label does not make an unsupported effect work. The sample assets use the existing effect engine and have no imported art.

The requested reference collections remain incomplete: the STS2 Ironclad, Silent and colorless catalogues and the Knock on the Coffin Lid item catalogue are not reproduced here. For research, consult the [STS2 card index](https://sts2.app/docs/cards/) and [KOTC item catalogue](https://knock-on-the-coffin-lid.fandom.com/wiki/Items). Hand-authored buckets and a shop remain future work.

## Equipment research

The KOTC catalogue describes armor, helmets, boots, weapons, shields, accessories and consumables. Individual pieces can have passive stats, triggered effects, linked cards or set membership; item and character combinations may differ. The current Arathos samples cover only maximum HP, combat-start effects and consumable use. Equipment-linked cards, sets, combat-event triggers, item drops and several slot types require further design and implementation. The [game review](https://www.softpedia.com/reviews/games/pc/knock-on-the-coffin-lid-review-537611.shtml) also describes equipment adding cards; [patch notes](https://steamdb.info/patchnotes/16235053/) mention equipment sets and slot handling.
