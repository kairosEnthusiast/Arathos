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
