# Project working notes

Before making changes, read `Docs/CHANGE_TEMPLATE.md` and the current `Docs/SYNOPSIS.md`. After each change, replace the synopsis with a new entry and append the same entry to `Docs/LOG.md`. Record architectural decisions and changes in `Docs/ARCHITECTURE.md`. Continue the prompt numbers from the latest synopsis. Do not commit unless the user asks.

Keep `Docs/FLAGS.md` current with decisions and issues to revisit, and update progress in `Docs/PLAN.md` as work advances. Recommend a commit message at the end of every response, without committing unless asked.

When adding or changing persistent run state, update the versioned save, restore and validation paths, migrations if needed, and meaningful round-trip tests. Keep existing saves safe on failure.
