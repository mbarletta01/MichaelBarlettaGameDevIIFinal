# 07 · Ability puzzles

Puzzles that use the spinning-top skills, so the abilities matter outside combat too.

## What we have now
No puzzle pieces are built yet. What the skills can already do that puzzles could use:
- **Ricochet:** targets anything with a **Hurtbox** on another team, chains within **4.5 tiles** with line of sight,
  lands one hit per beat (about 1 s first, speeding up to 0.55 s). A normal attack can't hit things that fast.
- **Pinball:** flies in straight lines and bounces off walls and enemies at real angles; a timed "flip" bends the bounce
  toward where you aim. Anything with a Hurtbox is bounceable.
- **Spin:** a steerable spin that hits everything it touches and rebounds off walls and enemies.
- **Cone:** a full charge breaks guards.

**Idea already discussed (ricochet nodes):** puzzle nodes that must all be hit within a short time to open a door. Too
spread out to reach with normal attacks in time, but chainable with the ricochet. How it would be built:
- `PuzzleNode`: a node with a Hurtbox that lights up when hit;
- `NodeSequence`: opens a door when all its nodes are hit within ___ s (optionally in order);
- optionally, a "which skill did this hit come from" field on hits, if a puzzle should only accept the ricochet.

## Decide
- **How many puzzles in the demo:** ___
- **Puzzle style:** quick and in-combat · separate rooms · optional secrets only · ___
- **Can you fail a puzzle?** What resets it? ___
- **Rewards:** progress (door) · secrets · coins / items · ___

## Puzzle template (copy one per puzzle)

```
### Puzzle: ___
- Skill it uses: ricochet / pinball / spin / cone / combo
- What the player sees: ___
- The trick (what they have to realise): ___
- Pieces needed: ___ (nodes, switches, moving targets, hazards)
- Timing / numbers: ___ (e.g. 4 nodes, all within 2 s, 3–4 tiles apart)
- Success: ___ opens / appears
- Failure / reset: ___
- Where (room in 03): ___
- Teaches the player: ___
```

## Starter ideas (keep, change or delete)
- **Ricochet nodes:** 3–5 nodes, all within 4.5 tiles of each other, that must be hit within a short window.
- **Pinball bank shot:** a switch you can only reach by bouncing off walls (no straight line to it).
- **Spin through hazards:** steer the spin through a lane of ___ before it runs out.
- **Shield gate:** a Shield guarding a switch; break its guard with a full cone, or get behind it.
- 
