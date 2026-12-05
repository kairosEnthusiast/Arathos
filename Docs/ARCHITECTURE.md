# Architecture

## Project baseline

- Unity 6000.3.6f1, 2D project using the Universal Render Pipeline. `Assets/Arathos` holds project-specific code; Unity packages and project settings remain at the project root.
- `Arathos.Runtime` contains gameplay code. `Arathos.EditModeTests` is an Editor-only test assembly that references it.
- `CardDefinition` is a shared ScriptableObject asset containing presentation data and an energy cost. It does not contain mutable encounter state or executable effects.
- `Deck` owns draw and discard piles for an encounter. It accepts repeated card definitions, draws from the end of its list, and exposes explicit shuffle and discard recycling operations. It does not automatically recycle or shuffle: the future combat rules will decide when to do so. The caller owns cards after drawing and is responsible for valid transitions; hand, card instances, and ownership validation are not implemented.
- `Arathos.Prototype.Encounter` owns a standalone prototype's health, block, energy, hand, separate player/enemy decks and combat flow. Enemy intent is chosen from two drawn moves using a fixed attack preference. It is deliberately separate from `CardDefinition`/`Deck` and hardcodes its content; unify the models as the card system is designed.
- `EncounterView` draws a temporary immediate-mode interface in the `PrototypeEncounter` scene. It delegates actions to the encounter model and draws health bars from state. It is a test interface, not final game presentation.
- Progression and saves remain unimplemented. See `Docs/PLAN.md` and `Docs/FLAGS.md` for the intended direction and unresolved rules.
