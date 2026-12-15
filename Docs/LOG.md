## Overview
- Date: 2026-12-05
- Prompt: 1 (documentation numbering begins with this foundation request).
- Established a starting point for Arathos, a 2D deckbuilder inspired by Slay the Spire, and connected the documentation workflow to future project changes.

## Mechanical Changes
- Added a reusable card definition with a name, description, artwork, and cost.
- Added draw and discard piles, explicit shuffle, and explicit return of discards to the draw pile. These are building blocks; no playable encounter or automatic draw rules exist yet.

## Architectural Changes
- Added separate runtime and Editor test assemblies. Card definitions are shared assets; an encounter deck owns its pile state. See `Docs/ARCHITECTURE.md` for boundaries and limitations.
- Added `AGENTS.md` to require checking `Docs/CHANGE_TEMPLATE.md`, updating this synopsis and appending the same entry to the log, and recording architectural changes.

## Questions
- What is the intended setting and player fantasy for Arathos?
- What should the first playable encounter contain: player and enemy actions, resources, win/loss conditions, and initial cards?
- Should we follow familiar deckbuilder rules for drawing, energy, discard reshuffling, and turn order, or use different rules?

## Recommendations for Next Steps
- Agree on a small playable combat loop and a handful of placeholder cards, then implement the encounter state and a basic UI around it.
- Decide the visual direction and target resolution before building presentation assets.

## Troubleshooting
- Unity 6000.3.6f1 recompiled successfully through the running Editor; three Arathos EditMode tests passed.
- Create card assets from Unity's Assets > Create > Arathos > Card menu. No scene or UI is wired to them yet.
- An existing change to `ProjectSettings/ProjectSettings.asset` was left untouched. No commit was made.

## Overview
- Date: 2026-12-05
- Prompt: 2
- Recorded the modern/1990s superhero-versus-kaiju setting, first-person encounter framing, playing-card combat direction, and progression loop. Added planning and revisit documents and a reminder to recommend a commit message after every response.
- Inspected the reference game folder's top level; it contains a packaged Slay the Spire 2 build. No game code or assets were copied.

## Mechanical Changes
- Card definitions now have a suit and numeric value instead of a cost. Hearts heal, spades defend, diamonds attack, and clubs build energy in the intended design; effect execution is not implemented.
- Implemented independent calculations for club energy overflow and splitting bonus points evenly, with the remainder assigned to the first effect. These are not yet wired to combat.
- Decisions recorded: select up to five cards per play; Ace is 1, Jack 11, Queen 12, King 13; club points above the energy cap become bonus immediately. Rank identity, hand selection, and their enforcement are not implemented yet.

## Architectural Changes
- Added pure club energy and bonus calculations, with EditMode tests. See `Docs/ARCHITECTURE.md`.
- Added `Docs/PLAN.md` with implementation status and `Docs/FLAGS.md` for unresolved decisions. Updated `AGENTS.md` and the change template with the new workflow and commit-message reminder.

## Questions
- What are the energy cap, starting energy, and energy reset rules?
- How large is a hand, how many plays are allowed per turn, and do poker combinations matter?
- What happens to club bonus when no other suit is played? Is it split between effect types or individual cards, and what determines trigger order?
- After encounters, does the player choose one of the three preset buckets, receive all three, or select individual cards within them?

## Recommendations for Next Steps
- Settle the basic turn and hand rules, then build a small encounter resolver and a placeholder combat screen.
- Define the first enemy, starting deck, and sample reward buckets for a playable vertical slice.

## Troubleshooting
- Twelve Arathos EditMode test cases passed in the running Unity Editor. Unity's recompile command reported that it could not read the Editor console, so its diagnostic report may be incomplete.
- No scene or UI is connected to the new calculations. No commit was made.


## Overview
- Date: 2026-12-05
- Prompt: 3
- Investigated a reported Unity Pipeline `ObjectDisposedException` when serving an Editor command.

## Mechanical Changes
- None.

## Architectural Changes
- None. Added a Pipeline troubleshooting flag in `Docs/FLAGS.md`.

## Questions
- What are the energy cap, starting energy, and energy reset rules?
- How large is a hand, how many plays are allowed per turn, and do poker combinations matter?
- What happens to club bonus when no other suit is played? Is it split between effect types or individual cards, and what determines trigger order?
- After encounters, does the player choose one of the three preset buckets, receive all three, or select individual cards within them?

## Recommendations for Next Steps
- Continue the combat prototype after the basic hand and turn rules are defined.
- If the Pipeline error recurs, record the command being run and whether Unity was recompiling, then investigate the reproduction.

## Troubleshooting
- Pipeline 1.0.1 is reachable and is the latest version reported by the CLI. A live console status request succeeded and reports no active compilation failure; Unity's console still reports one error.
- The stack trace shows an attempt to send an error response after the HTTP response had been disposed. The cause and any connection to the earlier incomplete CLI diagnostic report are unconfirmed.
- No game code or Pipeline package files were changed, and the Unity console was not cleared.


## Overview
- Date: 2026-12-05
- Prompt: 4
- Changed the combat direction to Slay the Spire-style hands, cards and health, retaining the superhero-versus-kaiju setting and first-person encounter framing.

## Mechanical Changes
- Removed the cancelled playing-card suits, numeric values and club-energy/bonus calculations. Card definitions have a configurable energy cost again.
- Deck draw, discard and shuffle building blocks remain; no playable combat, hands, health or effects are implemented yet.

## Architectural Changes
- Removed the unused suit-specific runtime code and its tests. Updated `Docs/ARCHITECTURE.md`, the phased plan and revisit flags for the new direction.

## Questions
- How closely should energy, hand size, draw and discard rules follow Slay the Spire, and what starting health should the player have?
- Should enemies still use their own decks and preferred moves under the revised combat system?
- Are money and the three preset card-reward buckets still intended, and how should bucket selection work?

## Recommendations for Next Steps
- Define a small first encounter and implement health, energy, hands, basic card effects and an enemy action loop.
- Keep the requested setting, reward structure and presentation in view while the new combat rules are developed.

## Troubleshooting
- Unity recompiled without reported diagnostics, and all three remaining Arathos EditMode tests passed after recompilation.
- The previously reported Pipeline response error remains flagged for investigation if it recurs. No commit was made.


## Overview
- Date: 2026-12-05
- Prompt: 5
- Built a standalone superhero-versus-kaiju encounter prototype. Confirmed the direction that enemies have their own decks and preferred moves.

## Mechanical Changes
- The hero begins with 50 health, a shuffled ten-card deck, a five-card hand and three energy each turn. Strike costs 1 and deals 6; Guard costs 1 and grants 5 block; Heavy Strike costs 2 and deals 11.
- End turn discards the hand, resolves the kaiju's visible intent, resets the hero's block and energy, then draws five. Empty draw piles recycle and shuffle discards.
- The 55-health kaiju has a separate move deck. It draws two candidates, favors the stronger attack, discards the other and shows its selected intent. Its block lasts until its next action. Victory, defeat and restart are implemented. Values and AI are placeholders.

## Architectural Changes
- Added a standalone `Encounter` state model and temporary immediate-mode `EncounterView`, wired into `Assets/Arathos/Scenes/PrototypeEncounter.unity`. The prototype uses hardcoded moves rather than production card assets; see `Docs/ARCHITECTURE.md`.
- Updated the plan and flags with progress, the confirmed enemy direction and prototype limitations.

## Questions
- Are money and the three preset card-reward buckets still intended, and how should bucket selection work?
- What should the first hero's theme, signature powers and visual direction be?
- Which prototype combat values and enemy preference rules should change after playtesting?

## Recommendations for Next Steps
- Play the prototype, tune the combat loop, then connect encounters to data-driven cards, enemy definitions and production UI.
- Add encounter transitions, animations and a reward screen after the core interaction is approved.

## Troubleshooting
- Open `Assets/Arathos/Scenes/PrototypeEncounter.unity` in Unity and press Play. Click a card to play it, then use End Turn; Restart begins a fresh encounter.
- Six Arathos EditMode tests passed. A Unity Game view capture showed the hand, enemy intent and health bars. Automated simulated pointer input did not change the capture, so actual mouse interaction still needs manual verification.
- The Pipeline response error recurred during a domain reload; the Editor recovered. No commit was made.


## Overview
- Date: 2026-12-05
- Prompt: 6
- Reworked the prototype encounter into a first-person-facing layout and recorded the intended monster card strategy system.

## Mechanical Changes
- No combat rules changed. The current enemy still plays one chosen move; the requested multi-card, energy-limited, class-specific AI is planned, not implemented.
- The layout shows hero energy and health at left, enemy health and intent above the centered enemy sprite space, draw and discard counts at right, and the hand below.

## Architectural Changes
- `EncounterView` now has optional Inspector fields for a background texture, enemy idle sprite frames and frame rate. With no art assigned it displays a placeholder. Player action and enemy state animations are not yet wired.
- Updated `Docs/ARCHITECTURE.md`, `Docs/PLAN.md` and `Docs/FLAGS.md` with the layout boundary and the intended per-monster strategies.

## Questions
- Are money and the three preset card-reward buckets still intended, and how should bucket selection work?
- What should the first hero's theme, signature powers and visual direction be?
- What starting energy and hand size should monsters have, and should their planned cards be visible?

## Recommendations for Next Steps
- Implement monster energy, hands and per-class strategies, including previous-turn player behavior, then test multi-card turns.
- Supply the background and enemy sprites; add player and enemy action animations when the artwork and states are defined.

## Troubleshooting
- In the `PrototypeEncounter` scene, select `EncounterPrototype` and assign Background and Enemy Idle Frames in its Inspector. Sprite frames loop at the configured rate; use a regular rectangular sprite rather than a tightly packed atlas sprite.
- Unity recompiled with no reported diagnostics. The Game view capture showed the revised placeholder layout; the artwork slots and actual mouse clicks have not been independently tested with assets.
- No Slay the Spire files were used or copied. No commit was made. The earlier Pipeline response error remains flagged.


## Overview
- Date: 2026-12-05
- Prompt: 7
- Extended the encounter prototype with pile inspection, an artifact bar, rewards and a connected city route.

## Mechanical Changes
- Draw and discard buttons open scrollable card lists; draw cards are grouped by type so their order is hidden. Artifact positions are placeholders with no effects.
- Victory credits 25 placeholder money once, animates the displayed amount and offers three randomized buckets of three basic cards. Choosing one adds all three to the persistent run deck.
- The city map has three rows and three districts, with movement limited to the next row in the same or neighboring district. Selecting an available location starts a fresh encounter with the run deck and remaining health. All locations currently use the same kaiju; the sample route ends after three map encounters.

## Architectural Changes
- `PrototypeRun` owns the run deck, money, rewards and route state, while `Encounter` exposes read-only piles and accepts a starting deck and health. `EncounterView` hosts the temporary pile, reward and map screens. See `Docs/ARCHITECTURE.md`.
- Updated the plan and flags. The run exists only in memory and resets when restarted.

## Questions
- What should determine the final contents of each bucket and the amount of money gained?
- What should the first hero's theme, signature powers and visual direction be?
- What starting energy and hand size should monsters have, and should their planned cards be visible?
- How should the full city's districts, branch locks and stage ending work?

## Recommendations for Next Steps
- Replace the schematic city and random basic-card rewards with designed routes, encounter types and bucket data.
- Implement monster energy and individual strategies; add artifact effects, shops and persistent saves in later stages.

## Troubleshooting
- Open `Assets/Arathos/Scenes/PrototypeEncounter.unity` and press Play. Win a fight, select a bucket, then select an unlocked city location.
- Eight EditMode tests passed, including reward idempotence, deck and health carryover, and route restrictions. Unity recompiled with no reported diagnostics; the initial combat screen was visually inspected. Actual mouse interaction and the reward/map screens were not independently verified in the Game view.
- The previous Pipeline error remains flagged. No commit was made.


## Overview
- Date: 2026-12-05
- Prompt: 8
- Moved the start of the prototype to the city map and replaced the route layout with a single start, four separate lanes and two side-specific bosses.

## Mechanical Changes
- The player chooses one of four opening encounters, follows that same lane through a second encounter, then faces the boss on that side. The west and east sides cannot be crossed. Bosses currently differ in name and health only.
- The map displays health and money and opens a full-deck viewer. An inventory panel provides head, body, hands, legs and accessory slots. Two placeholder items can be equipped and removed; they have no combat effect.
- Health, deck, money and equipment remain in memory across the run; starting a new run resets them.

## Architectural Changes
- `PrototypeRun` begins on the map, validates its four fixed lanes and side-specific bosses, and owns simple in-memory equipment and inventory state. `Encounter` supports configurable enemy names and health. See `Docs/ARCHITECTURE.md`.
- Updated the plan and flags with the placeholder inventory, bosses and route constraints.

## Questions
- What should determine final bucket contents, money rewards and boss identities?
- What items, equipment slots and gameplay effects should the first hero have?
- What starting energy and hand size should monsters have, and should their planned cards be visible?

## Recommendations for Next Steps
- Replace placeholder map and boss content with a city layout and distinct boss abilities, then add real item definitions and effects.
- Implement monster energy and individual strategies, and add persistence for the run.

## Troubleshooting
- Open `Assets/Arathos/Scenes/PrototypeEncounter.unity` and press Play; select an opening encounter, or inspect the deck and inventory from the map first.
- Nine EditMode tests passed, including map restrictions, rewards and equipment transfers. Unity compiled; a Game view capture confirmed the starting map layout. Mouse interactions and inventory visuals were not independently verified in the Game view.
- One recompile reported incomplete console diagnostics; a later recompile completed without reported diagnostics. The earlier Pipeline response error remains flagged. No commit was made.


## Overview
- Date: 2026-12-05
- Prompt: 9
- Investigated a merge already in progress between local `master` and `origin/master`, whose histories diverged after a common commit.

## Mechanical Changes
- None; retained the newer map, inventory and encounter prototype.

## Architectural Changes
- None. Compared both sides of the conflicts and retained the later local implementation and documentation, which include the earlier remote prototype and log entries.

## Questions
- What should determine final bucket contents, money rewards and boss identities?
- What items, equipment slots and gameplay effects should the first hero have?
- What starting energy and hand size should monsters have, and should their planned cards be visible?

## Recommendations for Next Steps
- Review and complete the merge commit, then push it. Before starting work on another computer, fetch and fast-forward pull; commit and push completed work before switching machines.
- Continue with distinct boss content, item effects and monster strategies when ready.

## Troubleshooting
- Unity recompiled without reported diagnostics and all nine Arathos EditMode tests passed after resolving the conflicted files.
- The merge commit is left to the user. The earlier Pipeline response error remains flagged.


## Overview
- Date: 2026-12-07
- Prompt: 10
- Converted the player prototype cards to editable Unity assets and prepared a provisional art handoff guide.

## Mechanical Changes
- Strike, Guard and Heavy Strike are card assets. Each defines name, description, art, cost, damage or block amount, starting copies and reward eligibility. The run loads these assets for its starting deck and reward buckets; encounters use their configured cost and effect.
- Artwork is displayed on a card when assigned. Descriptions are authored separately, so they must be kept consistent with effect values. Existing monster intent remains visible and still uses one hardcoded move per turn; multi-card enemy strategies are not implemented.

## Architectural Changes
- Player hand, piles, run deck and rewards now carry shared `CardDefinition` references instead of prototype `Move` enum values. Enemy moves and the separate `Cards.Deck` are unchanged. Prototype cards are loaded from `Assets/Arathos/Resources/PrototypeCards`; see `Docs/ARCHITECTURE.md`.
- Added `Docs/ART_GUIDE.md` with provisional illustrated and pixel-art workflows, sample dimensions, animation handoff and Unity import guidance. Updated the plan and flags.

## Questions
- Is the intended art style illustrated, pixel art, or another approach? Which platforms and screen resolutions are targeted?
- What should determine final bucket contents, money rewards and boss identities?
- What items, equipment slots and gameplay effects should the first hero have?
- What starting energy and hand size should monsters have, and should their planned cards be visible? The player has confirmed planned cards should be visible; exact presentation and values remain open.

## Recommendations for Next Steps
- Choose an art style and test one background, enemy animation and card illustration in the game before commissioning a full set.
- Implement monster card assets, energy-limited multi-card turns and per-monster strategies with visible planned actions.
- Expand card effects and add validation to keep descriptions and gameplay values consistent.

## Troubleshooting
- In Unity, select an asset in `Assets/Arathos/Resources/PrototypeCards` to edit it. New prototype cards must be placed in that folder, and the catalog must contain at least one starting card and one reward-eligible card.
- Unity compiled and ten EditMode tests passed, including a test that changing asset effect and cost changes combat. The card artwork path and full mouse interaction have not been independently verified with real art.
- An attempted Editor-side inspection script had a command-quoting compilation error; it did not alter the project. The previous Pipeline response error remains flagged. No commit was made.


## Overview
- Date: 2026-12-07
- Prompt: 11
- Added rarity, lootable status and multiple card effects; recorded the illustrated art direction and requests for city-map layers, hover interactions and icons.

## Mechanical Changes
- Cards have Common, Uncommon, Rare or Special rarity and a Lootable setting. Only lootable cards enter the prototype reward pool; rarity is displayed but does not yet affect drop chances.
- Cards can resolve an ordered list of damage, block and Weakness effects. Weakness reduces enemy attack damage by 25%, rounded down, for the chosen number of enemy turns. Applications add duration; a defensive enemy turn also consumes one turn. Player-side Weakness is not implemented.
- Existing card assets were migrated to the new effect list without changing their values.

## Architectural Changes
- `CardDefinition` stores rarity and serialized effect entries. `Encounter` resolves them and tracks enemy Weakness; see `Docs/ARCHITECTURE.md`.
- Updated `Docs/ART_GUIDE.md` for classic illustrated art, four-pose animation limitations, layered city sections and icon/tooltip handoff. Updated the plan and flags with future map and interface behavior.

## Questions
- How should rarity affect reward chances, and which rarity categories should be final?
- What should determine final bucket contents, money rewards and boss identities?
- What items, equipment slots and gameplay effects should the first hero have?
- What starting energy and hand size should monsters have, and how should multiple planned cards be shown?

## Recommendations for Next Steps
- Implement monster card assets and energy-limited strategies with visible planned actions, including player-side status effects.
- Test one illustrated enemy and a layered map-area mockup before full art production. Build hover scaling, encounter information, keyword tooltips and a legend when their art and interaction design are ready.

## Troubleshooting
- In the card Inspector, set Rarity, Lootable and an Effects list; each Weakness amount is a duration in enemy turns. Keep the text description consistent with configured effects.
- Unity compiled without reported diagnostics, and twelve EditMode tests passed, including multiple effects, Weakness and non-lootable reward exclusion. The visual presentation and art slots have not been independently tested with final assets.
- Current map hover, info panels and legend are documented but not implemented. No commit was made.


## Overview
- Date: 2026-12-07
- Prompt: 12
- Added biome-filtered cards and encounters, streamlined card authoring, multiple-enemy targeting, core combat effects and a more card-like prototype presentation. The user selected Slay the Spire 2 as the reference and requested simultaneous enemies.

## Mechanical Changes
- West and East biome assets filter reward cards and eligible encounter assets. Empty biome lists mean unrestricted. If no cards qualify, the reward screen offers Continue; unavailable encounter routes are disabled.
- Encounter assets can specify multiple enemies. The east normal encounter has two placeholder enemies. Click to select an enemy and Shift-click to select a group; effects can target the player, one selected enemy, the selected group or all enemies.
- Added Heal, Draw, Energy, Vulnerable, Frail, Strength, Dexterity, Poison, Artifact, Thorns, Intangible, Regen, Doom, Strength Down and Dexterity Down alongside Damage, Block and Weakness. Statuses apply to either side where relevant. These are prototype implementations and do not constitute the full Slay the Spire 2 effect library.
- Cards have framed, rarity-coloured prototype visuals and lift on hover. Recovery and Shockwave are example assets excluded from starting decks and rewards until enabled.

## Architectural Changes
- Added `BiomeDefinition`, `EncounterDefinition` and multiple `Combatant` state objects. Cards hold per-effect targets and biome restrictions; encounter selection and rewards filter by biome. Updated `Docs/ARCHITECTURE.md`.
- Added an Editor menu and Inspector guidance for creating prototype cards, plus `Docs/CARD_AUTHORING.md` explaining the workflow, biome and target setup, supported effects and limitations.

## Questions
- How should rarity influence reward chances? What should final biome names and encounter contents be?
- What starting energy and hand size should monsters have, and how should they select and show multiple cards?
- How should the remaining Slay the Spire 2-specific mechanics map to Arathos? Many depend on systems such as exhaust, retain, powers, companions and orbs.

## Recommendations for Next Steps
- Continue implementing and validating the requested remaining effect library, with explicit behavior and tests for each mechanic and supporting system.
- Implement enemy multi-card turns and strategies, richer target selection, card artwork and production UI. Add status icons and validate timing and rounding against the reference.

## Troubleshooting
- In Unity use Assets > Create > Arathos > Playable Prototype Card, then set name, effects, per-effect targets, starting copies, Lootable and optional biome restrictions. See `Docs/CARD_AUTHORING.md`.
- Unity compiled and 17 EditMode tests passed, including biome filtering, single/group/all targeting, healing, draw and core status interactions. A Game view capture showed the two-enemy encounter and card layout; live pointer interaction and all effect combinations were not independently tested.
- An earlier test attempt was interrupted by a Play-mode/domain-reload issue; after Play mode stopped, the Editor recovered and tests passed. No commit was made.


## Overview
- Date: 2026-12-07
- Prompt: 13
- Consolidated the artist's suggested dimensions into one table and added prototype hand movement and reordering.
- Inspected the local Slay the Spire 2 XML documentation for hand layout and insertion behavior. It describes positioning based on hand size and keeping visual order consistent with the underlying hand; no source code or assets were copied.

## Mechanical Changes
- New cards visually travel from the draw-pile area to the hand, with staggered starts. Remaining cards move toward their new positions as the hand changes.
- Drag a card and release it over the desired horizontal position to reorder the hand; click a card to play it. Reordering also works for cards the player cannot currently afford. Dragging to an enemy to play is not implemented.

## Architectural Changes
- `Encounter.ReorderHand` updates the actual hand. `EncounterView` tracks transient visual positions and synchronizes them with card occurrences; see `Docs/ARCHITECTURE.md`.
- Updated `Docs/ART_GUIDE.md` with a row for each artwork category and its suggested pixel size or an explicit indication that its size is not fixed.

## Questions
- How should rarity influence rewards, and what are the final biome and encounter designs?
- What energy, hand size and strategy should enemies use for their multi-card turns?
- What should determine final bucket contents, money rewards, boss identities and equipment effects?

## Recommendations for Next Steps
- Implement enemy card decks, energy-limited multi-card turns and per-monster decision making with visible planned actions.
- Continue the remaining Slay the Spire 2-inspired effect library and test the card presentation with real art and player input.

## Troubleshooting
- Unity compiled without reported diagnostics and all 18 EditMode tests passed, including hand-order validation. A Game view capture showed the hand, and a live position check confirmed a drawn card moved from the pile area to its hand slot.
- Dragging and clicking have not been independently verified with real mouse input; the interface remains a prototype and the feel needs playtesting. No commit was made.


## Overview
- Date: 2026-12-07
- Prompt: 14
- Added a Unity enemy-authoring tool with configurable card pools and priority-based moves, informed by Slay the Spire 2 enemy pattern concepts.

## Mechanical Changes
- Enemy assets specify health, optional artwork, biomes, energy per turn, cards drawn and a card pool with copy counts. Enemies choose affordable cards from the cards actually drawn and show the planned order before the player's turn.
- Rules can prefer cards based on health percentage, turn number, player attacks on the preceding turn or defeated allies. Rules also support cooldowns, consecutive-use limits and once-per-combat behavior. A committed plan stays fixed until the enemy acts.
- Enemy card effects use the enemy as their source; opponent effects target the player. Enemy Draw and Energy effects are accounted for when the visible plan is built. Debuffs applied to the player during the enemy phase no longer expire immediately.
- The prototype encounters now use sample enemy assets and enemy-only card assets. Each sample has placeholder health, three energy, three draws and conditional Guard priorities; the east normal encounter contains two enemies.

## Architectural Changes
- `EnemyDefinition` holds authoring data and rules; each `Combatant` owns its runtime enemy card piles, planned cards and rule history. Encounter assets reference enemy assets, and biome restrictions and valid pools are checked before allowing a route. See `Docs/ARCHITECTURE.md`.
- Added Unity creation menus for prototype enemies and enemy-only cards and an Inspector with setup guidance. Added `Docs/ENEMY_AUTHORING.md`; updated the card guide, plan and flags.

## Questions
- What enemy health, energy, hand sizes, card pools and behaviors should the first actual kaiju have?
- How should rarity influence rewards, and what are the final biome and encounter designs?
- Which additional Slay the Spire 2-inspired conditions and mechanics should be prioritized, including fixed sequences and compound conditions?

## Recommendations for Next Steps
- Playtest and balance the sample enemies, then create the first designed kaiju and its card pool. Add more move conditions and richer intent presentation as needed.
- Continue implementing and validating the remaining requested Slay the Spire 2-inspired effect library.

## Troubleshooting
- In Unity use Assets > Create > Arathos > Playable Prototype Enemy, add card pool entries and optional rules, then assign it to an encounter's Enemies list. See `Docs/ENEMY_AUTHORING.md` for detailed steps and limits.
- Unity compiled without reported diagnostics and all 25 EditMode tests passed, including health and previous-attack conditions, energy use, debuff timing, cooldown, once-per-combat and invalid pools. A Game view capture showed a sample enemy's card plan; pointer interaction and overall balance still need playtesting.
- The rule set borrows common pattern ideas, not the complete Slay the Spire 2 condition or state-machine library. No commit was made.


## Overview
- Date: 2026-12-07
- Prompt: 15
- Added prototype run checkpoint saving, a dedicated map inventory screen, enemy money and rarity pools, and a basic deck-style profile for reward selection.

## Mechanical Changes
- A Continue/New Run menu loads or starts the local run. Checkpoints retain deck, health, money, map position, placeholder bag/equipment, relic IDs, random-state history, selected encounter and pending reward buckets. Combat reloads at encounter entry; battle state and money earned during an interrupted fight are not retained. Restart Fight uses the same checkpoint.
- The map's upper-right Inventory button opens a full-screen paper doll, scrollable bag, relic list and money display. Placeholder items can be equipped or removed and are saved.
- Enemies have fixed money rewards and Common, Uncommon, Rare, Epic and Legendary weighted card pools. Money is credited once per enemy death. The prototype samples three-card buckets from eligible enemy pools and modestly weights cards matching the run's attack, heavy-attack and debuff composition. Sample enemy pools currently contain Common cards only.

## Architectural Changes
- Added versioned `RunSaveData`, atomic file replacement with a previous-checkpoint backup, card and encounter persistent IDs, save validation and restore. Added a project instruction to include future persistent state in the schema and tests. See `Docs/ARCHITECTURE.md` and `Docs/SAVING_AND_REWARDS.md`.
- Added `DeckProfile` and enemy reward pool configuration. Updated the plan, flags and enemy authoring guide.

## Questions
- Is restarting the same encounter from its entry checkpoint the desired behavior after closing the game mid-fight? This is the current implementation.
- What should final rarity weights, build tags, item/relic rules and shop economy be?

## Recommendations for Next Steps
- Reminder: author the actual reward buckets by hand in a script or data assets, with rarity and synergy tags. Consider tracking cards actually played as well as deck composition.
- Build real item/relic definitions and effects, a shop, version migrations and broader save/load playtests. Continue the remaining Slay the Spire 2-inspired effect library.

## Troubleshooting
- Saves use Unity's local `Application.persistentDataPath` and do not sync across computers. The menu offers the prior backup after a load error. Duplicated or missing card IDs stop saving/loading instead of silently losing data.
- Unity compiled and 34 EditMode tests passed during implementation, covering encounter-entry restore, pending rewards, random continuity, inventory, relic IDs and money. Additional failure/recovery tests were added afterward; the latest runtime and test sources compiled against Unity assemblies, and repeated file replacement was checked separately, but the final Unity test run could not be completed because the Editor was reconnecting.
- A Game view capture showed the inventory layout; real pointer interactions and a complete save/restart playthrough still need manual verification. No commit was made.

## Overview
- Date: 2026-12-07
- Prompt: 16
- Added an equipment authoring workflow and researched Knock on the Coffin Lid inventory features.

## Mechanical Changes
- Authored equipment can grant maximum HP and ordered combat-start card effects to the player or all enemies. Health adjusts by the change in maximum HP on equip or removal, clamped to at least 1. Hovering over equipment shows its description and effects.
- Starting Copies puts an authored item in new-run bags. Equipment-linked cards, consumables, sets, item acquisition and event-triggered effects remain future work; the two original training items remain placeholders.

## Architectural Changes
- Added ItemDefinition and a Unity creation menu, reusing the prototype card effect engine. Save version 2 stores stable item IDs, validates references and restores version 1 placeholder items. See Docs/ARCHITECTURE.md and Docs/ITEM_AUTHORING.md.
- Updated the plan, flags and saving guide with research findings and remaining scope.

## Questions
- Is restarting the same encounter from its entry checkpoint the desired behavior after closing the game mid-fight? This is the current implementation.
- Should equipment max-HP changes adjust current HP as implemented, or should another rule apply? Which consumable, equipment-card and set mechanics should Arathos eventually use?
- What should final rarity weights, build tags, item/relic rules and shop economy be?

## Recommendations for Next Steps
- Reminder: author the actual reward buckets by hand in a script or data assets, with rarity and synergy tags. Consider tracking cards actually played as well as deck composition.
- Add item acquisition, equipment-linked cards, event triggers, consumables or sets after deciding their rules; continue the remaining Slay the Spire 2-inspired effect library.

## Troubleshooting
- In Unity use Create > Arathos > Playable Prototype Item. Set a name and Starting Copies above zero to test it in a new run. Effects trigger at combat start; item artwork is not displayed yet. See Docs/ITEM_AUTHORING.md.
- Unity compiled and all 38 EditMode tests passed, including authored item effects, version 1 migration, missing-item rejection and encounter checkpoint restoration. Manual pointer interactions and a complete playthrough still need verification. No commit was made.

## Overview
- Date: 2026-12-07
- Prompt: 17
- Added three map-managed consumable slots and combat controls; confirmed equipment and slot changes remain locked throughout combat, including after reload.

## Mechanical Changes
- Select an active consumable slot in the map inventory, then choose a consumable from the bag to assign or swap it. X returns it to the bag. Only active consumables can be used in combat; use consumes one copy.
- Consumables use ordered effects targeting the player or all enemies. Restarting or reloading a fight restores the encounter-entry consumables; victory saves the remaining slots.

## Architectural Changes
- Item definitions now distinguish equipment from consumables. Consumables reuse the card effect resolver, while PrototypeRun enforces map-only equipment and slot management.
- Save version 3 records active slots and snapshots them at encounter entry. Versions 1 and 2 load with empty active slots. See Docs/ARCHITECTURE.md and Docs/SAVING_AND_REWARDS.md.

## Questions
- Is restarting the same encounter from its entry checkpoint, including restoring used consumables, the desired behavior after closing the game mid-fight? This is the current implementation.
- Should equipment max-HP changes adjust current HP as implemented, or should another rule apply?
- What should final rarity weights, build tags, item/relic rules and shop economy be?

## Recommendations for Next Steps
- Reminder: author actual reward buckets by hand in a script or data assets, with rarity and synergy tags. Consider tracking cards actually played as well as deck composition.
- Add consumable acquisition and targeted single-enemy effects when needed, and continue the remaining Slay the Spire 2-inspired effect library.

## Troubleshooting
- In Unity create an item, set Kind to Consumable, add Use Effects and set Starting Copies above zero to test it in a new run. Assign it from the map inventory before entering combat; see Docs/ITEM_AUTHORING.md.
- Unity compiled and all 41 EditMode tests passed, including slot locking, encounter-entry restoration, older-save migration, item use and victory persistence. Manual UI interaction still needs verification. No commit was made.

## Overview
- Date: 2026-12-13
- Prompt: 18
- Reviewed prototype readiness, indexed reference effects and added tagged original starter cards and items for adaptation. The game is not mechanically complete or publication-ready.

## Mechanical Changes
- Added 24 original placeholder cards in Mutant, Agent and General sets and 12 original placeholder equipment/consumable items. They are outside the live catalogues and do not affect existing runs or rewards.
- Card set and placeholder fields are authoring metadata; class selection and set-specific rewards are not implemented. The user confirmed that combat reloads should restore encounter-entry consumables and keep equipment locked until the map.

## Architectural Changes
- CardDefinition now exposes a set and placeholder marker; ItemDefinition exposes a placeholder marker. All starter assets also carry a Unity Placeholder label and are grouped under Assets/Arathos/Placeholders.
- Docs/EFFECTS_REFERENCE.md indexes 260 reference status names and distinguishes the existing prototype effects from unsupported or unverified behavior. Docs/PLACEHOLDER_CONTENT.md covers research, limitations and asset activation. Architecture, plan and flags were updated.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- What should final rarity weights, build tags, item/relic rules and shop economy be?

## Recommendations for Next Steps
- The complete STS2 card collections and KOTC items were not reproduced; the original starter assets are an incomplete alternative. Complete the missing card and item behavior, class selection and content authoring before implementing authored reward buckets and shops.
- Reminder: author actual reward buckets by hand in a script or data assets, with rarity and synergy tags. Consider tracking cards actually played as well as deck composition.
- Validate effect timing, implement exhaust/retain and event-driven rules, add art and conduct full release testing.

## Troubleshooting
- Search Unity for l:Placeholder or open Assets/Arathos/Placeholders. Move an asset into the corresponding Resources catalogue and configure starting copies or reward eligibility before testing it. Deleting assets referenced by a save can prevent that save loading.
- Unity compiled and all 42 EditMode tests passed, including placeholder labels, unique IDs and separation from live rewards. Individual placeholder cards and items have not been manually playtested. No commit was made.

## Overview
- Date: 2026-12-13
- Prompt: 19
- Began numerical reference inventories for STS2 cards and KOTC items after the user clarified that art, descriptions and flavor are not needed.

## Mechanical Changes
- None. The CSV research inventories are not playable cards or items and do not alter rewards.

## Architectural Changes
- Added partial reference balance CSVs and documented their source, limitations and required verification. See Docs/PLACEHOLDER_CONTENT.md and Docs/FLAGS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- What should final rarity weights, build tags, item/relic rules and shop economy be?

## Recommendations for Next Steps
- Manually verify reference versions, costs, numeric effects, timing, conditions and item variants; create tagged playable assets and implement or explicitly flag unsupported effects. The requested full catalogue is not complete.
- Reminder: hand-author reward buckets with rarity and synergy tags after the card sets are ready, then build shops.

## Troubleshooting
- The card inventory has 281 rows and the item inventory 240; automated extraction recognizes only a few patterns and may miss or misrepresent conditions and variants. Blank values are unknown, not zero. Source card data may not match the user's v0.107.1 build.
- The referenced local game directory was not available. No Unity gameplay code changed and no tests were run. No commit was made.

## Overview
- Date: 2026-12-13
- Prompt: 20
- Added initial player card lifecycle keywords and researched a design for the remaining requested card and item systems. The request is not complete.

## Mechanical Changes
- Player cards support Exhaust, Retain, Ethereal, Innate and Unplayable. Exhausted cards move to an inspectable combat pile and return next encounter; Ethereal takes precedence over Retain. Innate cards are prioritized in the opening draw, subject to the existing ten-card hand limit.
- Card Type is editable metadata only. Enemy keyword handling and power-specific behavior are not implemented.

## Architectural Changes
- Encounter owns a temporary exhaust pile and card definitions contain keyword flags and card type. The run deck and save schema are unchanged.
- Docs/CARD_SYSTEM_DESIGN.md recommends per-copy identity, temporary combat state, explicit event triggers, item ownership and versioned save migration for the remaining features.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?

## Recommendations for Next Steps
- Implement and test per-copy run state and save migration before permanent banish, upgrades and persistent card creation. Then add temporary costs, conditional/repeated effects, powers and item event triggers.
- Reminder: hand-author reward buckets with rarity and synergy tags after the card sets are ready, then build shops.

## Troubleshooting
- Unity compiled and all 45 EditMode tests passed, including exhaust reset, retain/ethereal precedence, unplayable and innate. Manual UI verification remains.
- Banish, upgrades, card generation, temporary costs, conditions, repeated effects, ongoing powers and item interactions are not implemented. No commit was made.

## Overview
- Date: 2026-12-13
- Prompt: 21
- Continued the card systems with basic conditional and repeated effects, combat-scoped powers and equipment triggers. The broader request remains incomplete.

## Mechanical Changes
- Effects can check target Weakness, Vulnerable, Poison or target/source health percentage and repeat separately. Power cards can register effects for turn start, card played and card exhausted. Equipped items can register the same triggers.
- Triggered effects target the player or all enemies and resolve in registration order. A power registers after its own play. Equipment triggers are recreated from the encounter-entry checkpoint.

## Architectural Changes
- Added typed conditions, repeat counts, a limited combat event dispatcher, power tracking and item trigger definitions. Existing effect entries default to unconditional single resolution. See Docs/ARCHITECTURE.md and Docs/CARD_AUTHORING.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?

## Recommendations for Next Steps
- Implement per-copy run state and save migration before permanent banish, upgrades and persistent card creation. Temporary costs, expanded conditions/events, enemy power support and equipment-granted cards also remain.
- Reminder: hand-author reward buckets with rarity and synergy tags after the card sets are ready, then build shops.

## Troubleshooting
- Unity compiled and all 48 EditMode tests passed, including conditional repeated damage, power registration order and item trigger checkpoint restoration. Manual editor and gameplay verification remains.
- Triggers currently support only turn start, card played and card exhausted, without nested event dispatch. No commit was made.

## Overview
- Date: 2026-12-13
- Prompt: 22
- Continued card systems with per-copy run IDs, version 4 saves, run-level upgrade and banish operations, combat-only card generation and a one-turn hand discount. The overall request remains incomplete.

## Mechanical Changes
- Individual map deck copies can be upgraded to a configured catalogue definition or permanently removed through run operations; no player controls or combat effects invoke these operations yet.
- Card effects can create temporary copies in hand, draw or discard piles, or discount the current hand until the next turn. Cards drawn later are not discounted. Combat-only generated cards do not enter the run deck.

## Architectural Changes
- Run decks now track unique copy IDs and save version 4 migrates version 1–3 decks. Validation rejects missing, duplicate or inconsistent IDs. Combat piles still hold shared card definitions, so run identity is not yet available during combat.
- Hand costs are tracked per hand position and travel with reordering. See Docs/ARCHITECTURE.md and Docs/CARD_SYSTEM_DESIGN.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?

## Recommendations for Next Steps
- Complete per-copy identity through combat and add player-facing or effect-driven upgrade and banish, persistent generation, broader temporary costs, expanded event/condition support and item-granted cards.
- Reminder: hand-author reward buckets with rarity and synergy tags after the card sets are ready, then build shops.

## Troubleshooting
- Unity compiled and all 52 EditMode tests passed, including version 3 migration, distinct-copy upgrades and removal, combat-only creation and temporary discount expiry. Manual gameplay verification remains.
- Upgrade/banish are not yet exposed to players; enemy generation, enemy powers, trigger recursion and additional item interactions remain. No commit was made.

## Overview
- Date: 2026-12-13
- Prompt: 23
- Added developer-assigned single-use Banish and confirmed permanent card creation is not currently needed.

## Mechanical Changes
- Playing a Banish card removes that exact copy from combat; victory commits its permanent removal from the run deck. Restarting or reloading an encounter restores its entry deck.
- Map event code can remove a selected deck copy using BanishCard; event UI does not yet exist. Generated combat-only cards marked Banish disappear without removing a permanent copy. Empty run decks can be saved and loaded.

## Architectural Changes
- Encounter draw, discard and hand track run copy IDs alongside card definitions. Generated cards have no run ID. Banish-on-play records the ID and the run removes it on victory; existing version 4 saves already store the needed IDs.
- Updated authoring, saving, architecture, flags and plan documents.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?

## Recommendations for Next Steps
- Add event selection UI, card upgrade interactions, broader temporary costs, expanded conditions/events, enemy power support and equipment-granted cards.
- Reminder: hand-author reward buckets with rarity and synergy tags after the card sets are ready, then build shops.

## Troubleshooting
- Enable Banish in the card Inspector. Unity compiled and all 55 EditMode tests passed, including individual-copy removal, checkpoint restore, generated cards and empty-deck saves. Manual gameplay verification remains.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 24
- Added a map upgrade interface and continued item and enemy card foundations. Actual upgrade definitions are deferred until near completion as requested.

## Mechanical Changes
- From the map, open Deck then Upgrade, select a card copy, preview its linked upgrade and confirm. The prototype upgrade is free; no actual upgrade definitions were added.
- Equipment can grant temporary cards to combat; equipped item definitions reconstruct them on encounter reload. Active consumables can target a selected enemy.
- Enemy cards now support Exhaust, Retain, Ethereal, Innate, Unplayable and combat-only Banish; enemy powers and card creation remain unsupported.

## Architectural Changes
- Upgrade UI uses existing run-copy upgrade and checkpoint saving. Equipment-granted cards are combat-only with no run-deck ID, so they cannot remove a permanent card when banished. See Docs/ARCHITECTURE.md, Docs/CARD_AUTHORING.md and Docs/ITEM_AUTHORING.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- What should final upgrade access and costs be? Upgrades are currently free in the prototype.

## Recommendations for Next Steps
- Continue broader temporary costs, conditions/events, enemy powers, item set effects and event selection UI. Defer specific upgrade definitions until near completion.
- Reminder: hand-author reward buckets with rarity and synergy tags after the card sets are ready, then build shops.

## Troubleshooting
- Unity compiled and all 58 EditMode tests passed, including equipment-granted cards across checkpoint restore, targeted consumables and enemy card exhaustion. The upgrade screen and pointer interaction still need manual verification.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 25
- Flagged the requested upgrade UI access change and verified equipment-card shuffle and encounter reload behavior.

## Mechanical Changes
- No production gameplay change. Equipment cards already join the ordinary combat deck before shuffle and draw.
- The current free map upgrade button remains temporarily. The requested future behavior is to open the interface only when called by a battle effect or event.

## Architectural Changes
- Added a regression assertion that encounter reload restores the opening hand, copy IDs and remaining draw order with equipped cards. The encounter seed reconstructs the order; the order itself is not serialized. See Docs/SAVING_AND_REWARDS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- What should upgrade costs and battle/event invocation rules be?

## Recommendations for Next Steps
- Implement explicit event or battle upgrade calls, then remove unrestricted map access. Continue enemy powers, broader combat triggers and equipment set effects.
- Reminder: hand-author reward buckets after card sets are ready, then build shops.

## Troubleshooting
- Unity compiled and the targeted equipment-card checkpoint test passed. The previous full suite had 58 passing tests; it was not rerun for this documentation and test-only change.
- The same shuffle is reconstructed while deck, equipment assets and shuffle logic are unchanged; cross-version order is not guaranteed. No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 26
- Reviewed the remaining work and recorded the user's instruction to leave upgrade access and specific upgrades until near completion.

## Mechanical Changes
- None. The temporary map upgrade button remains.

## Architectural Changes
- None.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- What should upgrade costs and battle/event invocation rules be when that work resumes?

## Recommendations for Next Steps
- Prioritize missing combat effects and triggers, enemy powers, item interactions, and verifying the reference card/item inventories. Then build hand-authored reward buckets and shops.
- Leave upgrade effects and moving the interface to battle/event calls until near project completion.

## Troubleshooting
- Documentation-only change; no tests were run. No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 27
- Expanded the combat effect foundation and added a detailed implementation and gaps document. The request to implement every listed system remains incomplete.

## Mechanical Changes
- Player powers and equipment can react to turn end, cards drawn or discarded, player HP damage, block gained and enemy defeat in addition to existing triggers; card events support a card-type filter.
- Effects can check player energy, pile and hand sizes, cards played and source/target block. Hand costs can increase temporarily. Cards can be retrieved from the top of discard or exhaust piles while preserving copy identity.

## Architectural Changes
- Added typed conditions and events, guarded trigger dispatch, enemy-defeat tracking and exhaust copy IDs. Detailed semantics, ordering and limitations are in Docs/COMBAT_EFFECTS.md; the effects reference and authoring guides were updated.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete choice-driven card movement and selected-card cost changes, richer nested trigger behavior, enemy powers and creation, and equipment set interactions. Audit the reference catalogue card by card.
- Reminder: hand-author reward buckets once card sets are ready; leave upgrade effects and battle/event-only upgrade access until near completion.

## Troubleshooting
- Unity compiled and all 62 EditMode tests passed, including card-type-filtered draw triggers, enemy defeat, hand-count conditions and identity-preserving exhaust retrieval. Manual gameplay verification remains.
- Trigger events produced while another trigger resolves are suppressed. Choice-driven movement, enemy powers and several other requested systems remain incomplete; see Docs/COMBAT_EFFECTS.md. No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 28
- Continued combat effects with card selection, chained triggers, limited enemy powers and creation, and equipment set bonuses.

## Mechanical Changes
- Single-effect player cards can select another hand card to discard, exhaust or change its cost, or select a discard/exhaust card to return to hand. Selection preserves card-copy identity and can be cancelled before playing.
- Player trigger events queue in order instead of being suppressed; a 256-event bound stops loops. Enemy powers support selected turn and card triggers; enemy cards can create specified combat-only cards.
- Equipment set assets provide piece-count tiers of combat-start effects and triggers. Every qualifying tier stacks while pieces are equipped.

## Architectural Changes
- Added choice action handling and a prototype selection dialog, FIFO player trigger dispatch, limited enemy power listeners and temporary card creation, and ItemSetDefinition assets. Set counts derive from equipped items and require no new save state. See Docs/COMBAT_EFFECTS.md and Docs/ITEM_AUTHORING.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete multi-effect and multi-card choices, broader enemy power events and conditions, additional cost durations, status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 70 EditMode tests passed, including card choices and copy identity, trigger chaining/loop protection, enemy power/creation and equipment set thresholds. The selection dialog still requires manual pointer verification.
- Choices are currently limited to one unconditional effect on a non-Power card; enemy power events and set effects are limited as documented. No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 29
- Continued status and curse support with end-of-turn card effects and block-bypassing health loss for player and enemy hands.

## Mechanical Changes
- Cards remaining in a player's or enemy's hand can resolve configured end-of-turn effects before Ethereal, Retain and discard processing. Lose Health bypasses block and is limited by Intangible.
- Enemy hand effects currently support combat-stat effects only; draw, energy, creation and card-selection effects are not supported there.

## Architectural Changes
- Added ordered end-of-turn effect lists to card definitions and resolve them from each combatant's hand snapshot. No persistent run state or save schema changed. See Docs/COMBAT_EFFECTS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete multi-effect and multi-card choices, broader enemy power events and conditions, additional cost durations, richer status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 72 EditMode tests passed, including block-bypassing health loss and Ethereal status cleanup for player and enemy hands. Manual gameplay verification remains.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 30
- Extended choice cards to support additional effects after their initial selection.

## Mechanical Changes
- A non-Power card may now choose one card as its first effect and then resolve additional non-choice effects in order. Other choice restrictions remain.

## Architectural Changes
- Updated choice validation, the selection dialog and Inspector guidance. See Docs/COMBAT_EFFECTS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete choices after earlier effects and multiple choices, broader enemy power events and conditions, additional cost durations, richer status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 72 EditMode tests passed, including a selection followed by a block effect. Manual selection-dialog interaction remains unverified.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 31
- Added seeded random combat-card generation for player and enemy effects, including supported conditions.

## Mechanical Changes
- Create Card can use a specific card or sample each copy independently from an authored non-empty pool. Enemy Self-targeted creation now supports the available effect conditions.
- Generated cards remain combat-only. Encounter restart restores the seeded random stream; matching subsequent actions produce the same choices.

## Architectural Changes
- Card effect entries now include a generation mode and card pool. Player, triggered and enemy creation use validated definitions and the encounter RNG. See Docs/COMBAT_EFFECTS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete choices after earlier effects and multiple choices, broader enemy power events, additional cost durations, richer status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 73 EditMode tests passed, including deterministic random generation and rejection of an empty generation pool. Manual gameplay verification remains.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 32
- Continued player pile manipulation with deterministic shuffle and copy-preserving movement.

## Mechanical Changes
- Effects can shuffle the discard pile into the draw pile, discard cards from the top of the draw pile, or move cards from the top of discard to the top of draw. Discarding from draw fires discard triggers.
- The played card enters discard before its effects resolve, so ordinary played cards can be included in these actions.

## Architectural Changes
- Pile operations move card-copy IDs alongside definitions and use the encounter RNG for shuffling. See Docs/COMBAT_EFFECTS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete choices after earlier effects and multiple choices, broader enemy power events, additional cost durations, richer status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 74 EditMode tests passed, including draw-to-discard pile movement. Manual selection-dialog and gameplay verification remain.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 33
- Extended combat card selection to multiple individual card copies.

## Mechanical Changes
- Choice effects can select multiple cards from hand, discard or exhaust, up to the configured Selection Count and available candidates or hand space. The selection dialog requires confirmation and can be cancelled.
- Duplicate or invalid selections are rejected before the card is played. Selected copies retain their identities; discard and exhaust triggers run after all selected cards have moved.

## Architectural Changes
- Added Selection Count to card effects and multi-selection validation and UI. See Docs/COMBAT_EFFECTS.md for ordering and remaining limits.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete choices after earlier effects and multiple choice effects, broader enemy power events, additional cost durations, richer status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 75 EditMode tests passed, including multiple-card selection and duplicate rejection. Manual selection-dialog and gameplay verification remain.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 34
- Added a combat effect to remove all active powers from a target.

## Mechanical Changes
- Remove All Powers clears a combatant's active Power cards and listeners but leaves equipment and set listeners and ordinary status stacks intact.
- Listener lists are snapshotted for the current event; removal affects later events, including queued events.

## Architectural Changes
- Power removal works for player and enemy combatants and uses safe listener snapshots. See Docs/COMBAT_EFFECTS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete choices after earlier effects and multiple choice effects, broader enemy power events, additional cost durations, richer status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 76 EditMode tests passed, including power removal and listener behavior. Manual gameplay verification remains.
- No commit was made.

## Overview
- Date: 2026-12-14
- Prompt: 35
- Added encounter-duration cost changes for individual selected card copies.

## Mechanical Changes
- Choice effects can discount or increase selected card costs for the rest of the encounter. Costs follow the selected copies through hand and piles, and reset at the next encounter or encounter-entry reload.
- Generated and equipment-granted cards can have individual combat costs without becoming run-owned.

## Architectural Changes
- Combat cost overrides use per-copy identities, including temporary identities for generated and equipment-granted cards. Banish checks run ownership before removing a copy. See Docs/COMBAT_EFFECTS.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Complete choices after earlier effects and multiple choice effects, broader enemy power events, other cost durations, richer status/curse behavior, noncombat set bonuses and the card-by-card effects audit.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 77 EditMode tests passed, including a combat-cost change following a copy through exhaust and retrieval and resetting in a new encounter. Manual gameplay verification remains.
- No commit was made.

## Overview
- Date: 2026-12-15
- Prompt: 36
- Continued the combat-effect work with sequential card choices and equipment-set maximum health.

## Mechanical Changes
- Non-Power cards may have multiple card-selection effects and can resolve other effects before a selection. Conditional choices are evaluated when reached; after play begins, choices must be completed before other combat actions.
- An unconditional first choice can still be cancelled before the card is played. Selected card copies keep their identities as they move between piles.
- Equipment-set tiers can add maximum health; changing equipment adjusts current health by the change in maximum, consistent with individual equipment bonuses.

## Architectural Changes
- The encounter resolver pauses and resumes a card's ordered effects around pending selections. The prototype interface presents each selection in sequence. See Docs/ARCHITECTURE.md and Docs/COMBAT_EFFECTS.md.
- Set health is derived from saved equipped item definitions on restore; no save schema change is required. See Docs/ITEM_AUTHORING.md.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Continue the remaining combat effects: choices in triggers/items/enemies, broader enemy power events, other cost durations, richer status/curse behavior, and the card-by-card effect audit. See Docs/COMBAT_EFFECTS.md for details.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity compiled and all 80 EditMode tests passed, including sequential and conditional card choices and a set-health checkpoint round trip. The selection interface still needs manual gameplay verification.
- The set-asset test saves its temporary assets before subsequent imports to avoid an intermittent Unity asset refresh issue.
- No commit was made.

## Overview
- Date: 2026-12-15
- Prompt: 37
- Continued the card and status effect foundation with more cost durations, pile actions, status cleanup and targeted power removal.

## Mechanical Changes
- Selected card copies can gain a discount or cost increase until they are successfully played; this follows the copy across turns and piles and resets at encounter restart.
- Cards can exhaust cards from the top of draw or discard, shuffle the draw pile, remove a specified Power definition, or clear the documented prototype groups of buffs and debuffs.
- Enemy status cards can draw or generate combat-only cards through end-of-turn effects.

## Architectural Changes
- Until-played costs are transient encounter state keyed by card-copy identity; pile exhaustion preserves identities and emits exhaust events. Specified power removal unregisters matching power listeners. See Docs/ARCHITECTURE.md and Docs/COMBAT_EFFECTS.md.
- No persistent run state or save schema changed.

## Questions
- Should equipment maximum-HP changes adjust current HP as implemented?
- How should more than ten Innate cards in the opening hand be handled?
- Which companion/orb equivalents, if any, belong in Arathos?

## Recommendations for Next Steps
- Continue the remaining card and status behaviors, including additional cost stacking and durations, card movement choices, richer statuses, and interactive power selection. Audit the reference catalogue card by card before claiming effect coverage.
- Reminder: hand-author reward buckets after card sets are ready, then shops. Leave upgrade access and specific upgrades until near completion.

## Troubleshooting
- Unity EditMode tests cover the until-played cost across turns and retrieval, pile exhaustion, status cleanup, specific-power removal and enemy end-of-turn card creation. Manual gameplay verification remains.
- No commit was made.
