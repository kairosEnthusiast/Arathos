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
