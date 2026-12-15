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
