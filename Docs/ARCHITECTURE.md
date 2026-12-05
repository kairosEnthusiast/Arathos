# Architecture

## Project baseline

- Unity 6000.3.6f1, 2D project using the Universal Render Pipeline. `Assets/Arathos` holds project-specific code; Unity packages and project settings remain at the project root.
- `Arathos.Runtime` contains gameplay code. `Arathos.EditModeTests` is an Editor-only test assembly that references it.
- `CardDefinition` is a shared ScriptableObject asset containing presentation data, suit and a positive numeric value. It does not contain mutable encounter state or executable effects. Standard face-card values are decided, but rank identity and automatic standard-deck construction are not implemented.
- `Deck` owns draw and discard piles for an encounter. It accepts repeated card definitions, draws from the end of its list, and exposes explicit shuffle and discard recycling operations. It does not automatically recycle or shuffle: the future combat rules will decide when to do so. The caller owns cards after drawing and is responsible for valid transitions; hand, card instances, and ownership validation are not implemented.
- `ClubEnergy.Apply` fills a supplied energy cap and returns overflow immediately. `ClubBonus.Split` distributes those bonus points across distinct effects supplied in trigger order, with the remainder on the first. The future encounter resolver must determine effect order, handle plays without other effects, and enforce the five-card play limit.
- Encounter state, effect execution, progression, saves, and user interface are not implemented. See `Docs/PLAN.md` and `Docs/FLAGS.md` for the intended direction and unresolved rules.
