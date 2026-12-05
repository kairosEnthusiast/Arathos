# Flags to revisit

- **Combat baseline:** decide initial and per-turn energy, hand size, draw/discard behavior, health and defense timing, and how closely to match Slay the Spire's rules.
- **Card effects:** define card types, targets, upgrades, and effect ordering.
- **Enemy rules:** confirmed: monsters use their own decks, can play multiple cards up to their energy, and have class-specific strategies, including card ordering and reactions to the player's previous turn. Design exact energy, hand size, action visibility and strategy interfaces; the existing prototype still plays only one move.
- **Prototype rules and content:** 50 player HP, 55 enemy HP, five cards per turn, three energy, and current card values are placeholders. The opponent's visuals, enemy intent system and immediate-mode UI are temporary. Actual player clicking has not yet been verified through an automated input test.
- **Rewards:** one of three buckets is chosen, adding all three cards; money is collected automatically. Current bucket contents and 25-money reward are random placeholders; define final buckets and economy.
- **City map:** four fixed lanes split between west and east bosses; lanes cannot be switched. Bosses currently share enemy logic and visuals but have different names and health. Define actual city art, route content, boss identities and end-of-stage behavior.
- **Inventory:** paper-doll slots and two equip/unequip placeholder items work in memory. Define item types, stats, effects, capacity, visual presentation and persistence.
- **Artifacts:** the top bar reserves space only. Define artifact acquisition, presentation and effects.
- **Encounter flow:** define turn order, win/loss, transitions, bosses versus stage bosses, and friendly encounters.
- **Presentation:** assign background and enemy idle frames in the encounter component; implement sprite states and player action animations when assets exist. Settle art direction, target resolution, accessibility, and whether arms are visible.
- **Card identity:** decide whether individual copies have mutable upgrades or other state; the current deck stores shared definitions.
- **Reference material:** identify mechanics to study case by case; do not copy proprietary assets or implementation into Arathos.
- **Unity Pipeline response error:** an `ObjectDisposedException` was reported while Pipeline tried to reply to a command. The server remained reachable and compilation was not flagged as failed; the precise trigger is unknown. Revisit if it recurs, especially during recompilation or command timeouts.
