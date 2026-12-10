# 09 · Audio direction

## What we have now
- Sounds are **assets**: each `SoundEffect` (`Player/Audio/`, `Combat/Audio/`) holds one or more clips (picked at
  random) plus volume and pitch variation. **Swapping a sound = changing the clips in its asset**, no code.
- Which event plays which sound: `Player/Data/PlayerSounds` and `Combat/Data/CombatSounds`.
- **Sound slots that exist today** (all have placeholder clips):

  | Slot | Plays when |
  |---|---|
  | Swing | every attack swing |
  | Dodge | dodging |
  | Guard Up | raising the guard (empty) |
  | Skill Launch | a spinning-top skill launches |
  | Cone Fire | the cone blast |
  | Ricochet Beat | every ricochet hit (the beat) |
  | Ricochet Perfect / Good / Early / Miss | each timed-press result |
  | Enemy Hit | you hit an enemy |
  | Player Hurt | you get hit |
  | Block | a hit is blocked |
  | Perfect Guard | a perfect guard |
  | Death | something dies |
  | Explosion | Exploder blasts |
- **Not there yet:** music, ambience, UI sounds, footsteps, enemy telegraph sounds, pinball / spin specific sounds,
  wall-bank sound, a volume menu.

## Decide
- **Music style** (instruments, mood, tempo): ___
- **Should the music follow the ricochet's beat?** (the chain has its own rhythm; slow motion during the chain would
  drift from synced music): ___
- **Music per area** (fill per room or region): ___
- **Sound style** (realistic kitchen foley · cartoon · chiptune · ___): ___
- **Where sounds come from:** our own recordings · free packs (Kenney, Sonniss GDC bundles) · a sound designer · ___

## Sound list template (add a row per sound we need)

| Sound | When it plays | Feel / reference | Priority (demo / later) | Have it? |
|---|---|---|---|---|
| ___ | ___ | ___ | ___ | no |
| ___ | ___ | ___ | ___ | no |

## Music cue template

```
### Track: ___
- Where / when: ___
- Mood: ___      Tempo (BPM): ___      Loops? yes / no
- Reference tracks: ___
- Layers (e.g. calm → combat): ___
```

## Ideas
- 
- 
