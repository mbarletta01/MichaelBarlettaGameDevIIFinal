# Design docs (paper design)

Everything that isn't mechanics: what the game is, how it looks, where you go, what you fight, what you collect and why.
How the systems work lives in [../SYSTEMS_GUIDE.md](../SYSTEMS_GUIDE.md); these docs decide what we build *with* them.

Start with **[00 · Game Design Document](00-Game-Design-Document.md)**: the one-page-ish master overview. Each of its
sections links to a detailed doc below.

Every detailed doc has the same parts:
- **What we have now:** facts from the project today (asset and file names, so you can find them).
- **Decide:** questions and checklists with blanks (`___`). Fill them in, or cross them out.
- **Templates:** copy-and-fill blocks (one per room, enemy, boss, item, upgrade, NPC, quest, puzzle, screen, sound,
  music track, playtest). Copy the block, paste it below, fill the blanks.
- **Ideas:** a scratchpad. Anything goes.

Names, story and flavour are the team's call. These docs leave blanks rather than inventing them.

| # | Doc | Settle it... |
|---|---|---|
| 00 | [Game design document](00-Game-Design-Document.md) | fill as the others get decided; the summary of everything |
| 01 | [Pitch and pillars](01-Pitch-and-Pillars.md) | first: every other doc leans on it |
| 02 | [Art direction](02-Art-Direction.md) | **before the artist starts** (view size and tile size change everything) |
| 03 | [Demo dungeon](03-Demo-Dungeon.md) | now: it's the current goal |
| 04 | [Enemies and boss](04-Enemies-and-Boss.md) | alongside 03 |
| 05 | [Items, economy, progression](05-Items-Economy-Progression.md) | after 03 has a room list |
| 06 | [World, story, NPCs, quests](06-World-Story-NPCs-Quests.md) | any time; feeds 03 and 05 |
| 07 | [Ability puzzles](07-Ability-Puzzles.md) | alongside 03 |
| 08 | [UI, controls, settings](08-UI-Controls-Settings.md) | before the real UI is built |
| 09 | [Audio direction](09-Audio-Direction.md) | any time |
| 10 | [Scope and playtesting](10-Scope-and-Playtesting.md) | now, and revisit after every playtest |

Tips:
- Keep each doc short. A decision in one line beats a page of maybes.
- When a decision is made, note the date next to it, e.g. `(decided 2026-11-02)`, so nobody re-argues it by accident.
- Sketches, mood boards and room drawings can live in `Docs/Design/Images/` and be linked from these docs.
