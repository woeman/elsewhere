# Elsewhere — shared AI development instructions

Read this file and docs/CANON.md before making changes.

- Preserve all seven original realm HTML files verbatim in `realms/original/`; never overwrite an original with a refactor.
- Canon is explicitly separated from proposals. No assistant may independently canonize new lore.
- Build the first playable vertical slice around the later Sepia Gloaming prototype, with autonomous knight, journal, persistent state, and seamless player takeover.
- Prioritize dark, credible, non-cartoon gothic fantasy, mobile performance, and accessibility.
- Use feature branches and pull requests for substantive changes. Record design decisions in docs/DECISIONS.md.
- Realm integration requires a manifest covering scene lifecycle, movement, collision, camera, controls, transitions, assets, and performance.
- Never claim an autonomous offline simulation runs continuously on GitHub Pages: use timestamp-based catch-up when returning.
