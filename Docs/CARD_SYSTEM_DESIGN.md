# Card system follow-up

## Recommended approach

Keep CardDefinition assets as shared templates. Represent every physical card copy with a separate run-owned instance containing a stable instance ID, definition ID and upgrade state. Combat creates temporary state for each copy: current pile, temporary cost and temporary changes. This permits one of several identical cards to be upgraded or permanently banished without affecting the others. Generated combat-only cards receive fresh combat instance IDs and are removed after the fight; permanently generated cards explicitly enter the run deck. Item-granted cards need an ownership link so removing equipment only removes the copies that item granted.

Before enabling persistent upgrade, creation or banish, version the save schema, migrate older definition-only decks into distinct instances, validate IDs and ownership, and test old-save migration, interrupted encounter restore and backup failure paths. A combat restart should restore the entry snapshot as the user requested; a completed victory should commit persistent deck changes exactly once.

Use ordered, typed effect definitions with explicit target, conditions and repetition. Dispatch combat events such as card played, card exhausted, damage taken, turn started and enemy defeated to registered powers and equipped items. Define a deterministic ordering and recursion limits, and test triggering and removal. Do not model a passive power as a one-time effect: it must register its listener and cease when the combat ends or the power is removed. Temporary costs should belong to card instances with an explicit expiry, rather than modifying the shared asset.

## Scope and sources

Exhaust removes a card for the rest of that combat; Retain and Ethereal both affect the end-of-turn hand, and Ethereal still exhausts a retained card. See [STS2 Exhaust](https://sts.wiki/keywords/exhaust) and [STS2 Retain](https://sts.wiki/keywords/retain). Arathos's prototype uses a ten-card hand limit, including Innate opening cards, pending a decision on overflow behavior.

This document is a design recommendation. Basic conditions, repeats, combat-scoped player powers, equipment triggers, combat-only card creation and turn-limited hand discounts now exist. Version 4 run decks have distinct IDs, which now follow cards through draw, discard and hand. Banish-on-play is committed at victory, and map event code can remove a copy; upgrading has a temporary map UI. Permanent creation is not currently needed. Broader temporary costs, expanded conditions and events, power removal, and expanded enemy powers remain unimplemented; equipment can grant combat-only cards.
