# 04 · Enemies and boss

In code, assets and chat the enemies keep plain mechanical names (Charger, Shield...). **What they *are*** (which food,
why they fight, their name in the game) is the team's to decide: fill in the blanks.

## What we have now
Numbers come from `Enemies/<Name>/Data/<Name>Config` and `<Name>Stats` (size in tiles; 1.2 = the player).

| Enemy | HP | Size | What it does | Weak spot / counterplay |
|---|---|---|---|---|
| **Charger** | 60 | 1.1 | Walks in; at about 6 tiles winds up 0.7 s (red aim line that tracks, then locks), charges up to 12 tiles at 12 tiles/s, 20 damage. Ricochets off 1 wall, then crashes and is dazed 1 s. Stands still 0.8 s after a charge. | Dodge sideways, punish the recovery, lure it into walls |
| **Shield** | 100 | 1.3 | Guards a 140° front arc (blocked hits do nothing), turns slowly (90°/s), protects a nearby ally by standing between you. Shield bash: 0.5 s windup, 12 damage. | Get behind it; a full-charge cone breaks the guard (stunned 1.5 s) |
| **Lobber** | 30 | 0.8 | Keeps 3–6 tiles away (backs off if you get close), lobs a projectile at where you stood (0.9 s flight, warning circle) that leaves a damage puddle for 3 s. | Close the gap; don't stand still |
| **Exploder** | 25 | 0.6 | Fast (3.6 tiles/s). Near you (1.4 tiles) it lights a 0.7 s fuse; hitting it lights a 0.9 s fuse. Blast radius 1.75: 18 to you, 30 to enemies, breaks guards, sets off other Exploders. | Hit it and get away; use it against groups |
| **Swarmer** | 20 | 0.45 | Small, fast, comes in numbers. Short red line, then a quick lunge (6 damage). The boss throws these. | Area attacks, spin, cone |
| **Boss** (stationary) | 600 | many times the player | Never moves. Cycles attacks with a coloured "cast" tell: **Add Wave** (throws 4 adds; immune until they're dead), **Meteor Rain** (6 telegraphed circles, 2 aimed at you), **Crusher** (a circle follows you, locks, drops). Solid base blocks movement and line of sight. | Kill adds fast (ricochet), read the circles |

Shared behaviour: every enemy pauses with a "!" when it first sees you, and enemies **take turns** attacking (a group
doesn't all attack at once). Pacing settings: `Enemies/Shared/Data/EncounterPacing`.

## Enemy × player tool (how each enemy plays against each tool)
Fill with: **good** (this tool is the answer), **ok**, **bad** (it's countered), plus a note.

| Enemy | Attack | Dodge | Guard / perfect guard | Cone | Ricochet | Pinball | Spin |
|---|---|---|---|---|---|---|---|
| Charger | ___ | ___ | ___ | ___ | ___ | ___ | ___ |
| Shield | ___ | ___ | ___ | full charge breaks guard | front hits blocked but still count as a bounce | ___ | ___ |
| Lobber | ___ | ___ | ___ | ___ | ___ | ___ | ___ |
| Exploder | ___ | ___ | ___ | ___ | lights the fuse; the bounce carries you clear | ___ | ___ |
| Swarmer | ___ | ___ | ___ | ___ | ___ | ___ | ___ |
| Boss | ___ | ___ | ___ | ___ | immune while adds live: clear adds | bank shots off the base? ___ | ___ |

## Decide
- For every enemy, fill in the template below.
- **New enemies we want** (describe the behaviour, not the look): ___
- **Boss phases:** does the boss change at ___ % health? What does each phase test? ___
- **Which enemies appear in the demo, and in which rooms** (see 03): ___

## Enemy template (copy one per enemy)

```
### Enemy: ___  (code name: Charger / Shield / ... / new)
- What it is (food / kitchen thing): ___
- Name in game: ___
- Personality in one line: ___
- What it tests the player on: ___
- Behaviour, step by step: ___
- Telegraph (how you see it coming): ___
- How to beat it: ___
- Where it appears: ___
- Sounds it needs: ___
- Art notes (size, silhouette, animations): ___
```

## Boss template

```
### Boss: ___
- What it is: ___        Name: ___
- Arena (size, shape, hazards): ___
- Phase 1 (100%–___%): attacks ___, tests ___
- Phase 2 (___%–___%): ___
- Phase 3: ___
- How the player wins: ___
- Story beat before / after: ___
```

## Ideas
- 
- 
