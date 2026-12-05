# Flags to revisit

- **Combat baseline:** decide initial and per-turn energy, hand size, draw/discard behavior, health and defense timing, and how closely to match Slay the Spire's rules.
- **Card effects:** define card types, targets, upgrades, and effect ordering.
- **Enemy rules:** confirmed: enemies have tailored decks and preferred moves. Revisit the prototype's draw-two, attack-preference selection and whether enemies should have their own hands, energy and health rules.
- **Prototype rules and content:** 50 player HP, 55 enemy HP, five cards per turn, three energy, and current card values are placeholders. The opponent's visuals, enemy intent system and immediate-mode UI are temporary. Actual player clicking has not yet been verified through an automated input test.
- **Rewards:** confirm whether the three preset buckets remain in the new design, and whether the player picks one, receives all three, or chooses cards within them; define money and contents.
- **Encounter flow:** define turn order, win/loss, transitions, bosses versus stage bosses, and friendly encounters.
- **Presentation:** settle art direction, target resolution, accessibility, and whether arms are visible.
- **Card identity:** decide whether individual copies have mutable upgrades or other state; the current deck stores shared definitions.
- **Reference material:** identify mechanics to study case by case; do not copy proprietary assets or implementation into Arathos.
- **Unity Pipeline response error:** an `ObjectDisposedException` was reported while Pipeline tried to reply to a command. The server remained reachable and compilation was not flagged as failed; the precise trigger is unknown. Revisit if it recurs, especially during recompilation or command timeouts.
