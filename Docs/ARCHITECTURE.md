# Architecture

## Project baseline

- Unity 6000.3.6f1, 2D project using the Universal Render Pipeline. `Assets/Arathos` holds project-specific code; Unity packages and project settings remain at the project root.
- `Arathos.Runtime` contains gameplay code. `Arathos.EditModeTests` is an Editor-only test assembly that references it.
- `CardDefinition` is a shared ScriptableObject asset containing presentation data and an energy cost. It does not contain mutable encounter state or executable effects.
- `Deck` owns draw and discard piles for an encounter. It accepts repeated card definitions, draws from the end of its list, and exposes explicit shuffle and discard recycling operations. It does not automatically recycle or shuffle: the future combat rules will decide when to do so. The caller owns cards after drawing and is responsible for valid transitions; hand, card instances, and ownership validation are not implemented.
- `Arathos.Prototype.Encounter` owns a standalone prototype's health, block, energy, hand, separate player/enemy decks and combat flow. Enemy intent is chosen from two drawn moves using a fixed attack preference. It is deliberately separate from `CardDefinition`/`Deck` and hardcodes its content; unify the models as the card system is designed.
- `EncounterView` draws a temporary immediate-mode interface in the `PrototypeEncounter` scene. It delegates actions to the encounter model and draws health bars from state. Its Inspector accepts an optional background texture and enemy idle sprite frames. It is a test interface, not final game presentation; action animations and player arms are not wired.
- `PrototypeRun` owns the run deck, money, placeholder equipment, three randomized reward buckets and the city route. It starts on the map: four separate lanes lead through two encounters to one of two side-specific bosses. Victory credits money once; choosing a bucket appends all three moves. Subsequent encounters retain health and deck. The sample route ends after the boss; no persistence across restarts exists.
- Equipment uses named placeholder items with compatible paper-doll slots; equipping and removing items changes the in-memory inventory only, without combat effects. The two prototype bosses differ in name and health but share enemy logic.
- Draw and discard pile lists are exposed read-only for inspection; the interface groups draw cards by type rather than revealing their order. The artifact bar is a placeholder without effects.
- Planned enemy architecture: per-monster strategies choose and order cards using available energy and encounter history. The current one-move enemy prototype does not implement these rules yet.
- Production progression and saves remain unimplemented. See `Docs/PLAN.md` and `Docs/FLAGS.md` for the intended direction and unresolved rules.
