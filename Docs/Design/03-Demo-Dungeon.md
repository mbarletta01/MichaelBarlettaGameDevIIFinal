# 03 · Demo dungeon (level design)

The current goal: several rooms ending in a boss, playable by someone else from a build.

## What we have now
- **Rooms** (`Assets/_Project/Scenes/Rooms/`, hand-edited levels):
  - **Room_Social:** villagers, quests and a merchant. Its east door leads to the Arena.
  - **Arena_01:** room bounds 46 × 30 tiles. The **ArenaDirector** runs 4 waves, then the boss:
    1. chargers
    2. a zoner behind a wall
    3. exploders vs the wall
    4. all three

    Clearing it sets the story flag `Arena_01_Cleared` (the "Prove Yourself" quest uses it).
- **Dev scenes** (sandboxes, not levels): Gym_Movement, Gym_Enemies, Gym_Boss.
- **Moving between rooms:** a `SceneDoor` in one room leads to a `SceneEntry` in the next. The session (health, bag,
  coins, quests) carries over.
- **A new room** = floor and walls + one `GameSystems` prefab (set its camera's Room Bounds) + `Player` + whatever
  else. Pickups use `ItemPickup`. The main menu's list of scenes is `Core/Data/SceneCatalog`.
- **Numbers that shape rooms:**
  - one screen shows 20 × 11 tiles (see 02 for a possible change to about 30 × 17);
  - ricochet chains reach the next enemy within **4.5 tiles** (edge to edge), and need line of sight;
  - the Charger charges up to 12 tiles in a straight line;
  - the Lobber stays 3–6 tiles away.
- **Not built yet:** room-building kit (tilemaps), checkpoint / retry, enemy pathfinding (enemies walk straight at you,
  so walls block them).

## Decide
- **How many rooms in the demo:** ___ **How long should it take?** ___ minutes
- **Shape:** a straight line · a hub with branches · a loop back to the start · ___
- **Where the skills are first taught** (one room each, safe):

  | Skill | Room | How the room teaches it |
  |---|---|---|
  | Basic attack / dodge / guard | ___ | ___ |
  | Charged cone | ___ | ___ |
  | Ricochet | ___ | enemies spaced within 4.5 tiles, ___ |
  | Pinball | ___ | walls to bank off, ___ |
  | Spin | ___ | ___ |
- **Checkpoints:** where, and what happens on death? ___
- **Secrets:** how many, and what do they reward? ___

## Room list (the flow)
Each room has one **job**: *teach* (one new thing, safe) · *test* (use it under pressure) · *combine* (two things
together) · *breather* (shop, NPC, story, heal) · *boss*.

| # | Room | Job | One-line purpose | Leads to |
|---|---|---|---|---|
| 1 | ___ | ___ | ___ | ___ |
| 2 | ___ | ___ | ___ | ___ |
| 3 | ___ | ___ | ___ | ___ |
| 4 | ___ | ___ | ___ | ___ |
| 5 | ___ | boss | ___ | end |

## Room template (copy one per room)

```
### Room: ___
- Job: teach / test / combine / breather / boss
- Purpose in one line: ___
- Size (tiles): ___ x ___      Screens wide/tall: ___
- Sketch: Docs/Design/Images/___.png
- Doors: in from ___, out to ___ (locked until ___?)
- Enemies / waves:
  1. ___
  2. ___
- Hazards / terrain: ___
- Ability used or taught: ___
- Puzzle (see 07): ___
- Pickups / secrets: ___
- Checkpoint: yes / no
- NPCs / story beat: ___
- What should the player feel leaving this room? ___
```

## Ideas
- 
- 
