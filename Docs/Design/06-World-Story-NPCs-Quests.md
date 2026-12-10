# 06 · World, story, NPCs and quests

## What we have now
- **NPC prefabs** (`Prefabs/NPCs/`): **Villager**, **Guard**, **Merchant** (the Merchant runs the shop).
- **Speakers** (name + portraits, `Story/Data/Dialogue/Speakers/`): Garlic (the player), Villager, Guard,
  Merchant. In dialogue, `[Name]` or `[Name:expression]` switches who's talking.
- **Dialogue** (`Story/Data/Dialogue/`): each NPC has a list of conversations. Which one plays depends on quest
  state and story flags. A conversation can start a quest, take or give items and coins, and set a flag.
  **No player choices yet** (an open item), so write linear dialogue for now.
- **Current lines** (placeholder):
  - Villager, after the quest: "Thanks again. Those scraps are already patching my roof."
  - Villager, hand-in: "You found them! Three pieces, just what I needed. Here, for your trouble."
  - Guard, after the quest: "Word travels fast. Nice work in the arena."
  - Guard, report back: "You cleared it? And in one piece. Here. You've earned this."
- **Quests** (`Story/Data/Quests/`):

  | Quest | Steps | Reward |
  |---|---|---|
  | Gather Materials | find 3 Common Material → bring them to the Villager | 25 coins |
  | Prove Yourself | defeat 3 Chargers → clear the arena → report to the Guard | 60 coins |

  Step types available: defeat X of an enemy, collect X of an item, talk to someone, reach a story flag. Quests can
  chain (a follow-up quest). The journal screen lists them.
- After writing content, run **GarlicGame > Validate Content** in Unity.

## Decide
- **Setting** (where is this? a kitchen, a market, a fridge, a whole food world?): ___
- **Regions / areas** (and what makes each one different): ___
- **The garlic's goal** (why it's adventuring): ___
- **Main conflict / villain:** ___
- **Story told through:** NPC dialogue · signs / notes · cutscenes · item descriptions · ___
- **Writing tone** (punny? earnest? deadpan?): ___  Example line in that tone: ___
- **Does the garlic talk?** yes / no / only in ___
- **Demo story beat** (what happens from the first room to the boss): ___

## NPC template (copy one per NPC)

```
### NPC: ___
- What they are (food / kitchen thing): ___
- Name: ___       Code prefab: Villager / Guard / Merchant / new
- Personality in one line: ___
- Where they are: ___
- What they want from the player: ___
- What they give: ___ (info, quest, shop, upgrade)
- Portrait expressions needed: neutral, ___
- Sample line: "___"
```

## Quest template

```
### Quest: ___
- Given by: ___      Where: ___
- Why (in story terms): ___
- Steps:
  1. ___ (defeat / collect / talk / reach flag)
  2. ___
- Reward: ___ coins, ___ items
- Follow-up quest: ___
- Lines: start "___", in progress "___", done "___"
```

## Ideas
- 
- 
