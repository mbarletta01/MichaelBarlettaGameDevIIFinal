# 08 · UI, controls and settings

All current UI is **placeholder** (Unity's simple debug-style drawing). A real, gamepad-friendly UI is still to be
chosen and built: this doc is the spec for it.

## What we have now
**Screens** (code in `Assets/_Project/UI/Scripts/`):

| Screen | What it does today |
|---|---|
| MainMenu | picks a scene from the SceneCatalog (starts a new game) |
| PauseMenu | pauses the game |
| InventoryScreen | the bag and coins |
| MerchantShop | buy / sell with the Merchant |
| QuestJournalScreen | current and finished quests |
| NpcDialogue | dialogue box with speaker name and portrait |
| GameOverScreen | when health hits 0 |
| HUD (PlayerHudView) | top-left: health bar, energy bar, one pip per spinning-top skill (bright = ready, filling = cooldown, blue-grey = not enough energy) |
| Damage numbers | pop up over whatever got hit |
| Interaction prompt | "[E] Talk / Trade" near NPCs |

**Controls** (`Assets/Settings/InputSystem_Actions.inputactions`):

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD / arrows | left stick |
| Aim | mouse | right stick |
| Attack | left click, J, Enter | X / Square (west) |
| Dodge | Space | A / Cross (south) |
| Guard | C, K | B / Circle (east) |
| Interact | E | Y / Triangle (north) |
| Skill (cone) | Left Shift, L | RB / R1 |
| Skill2 (ricochet) | F, right click, ; | LB / L1 |
| Skill3 (pinball) | G, I, mouse forward | RT / R2 |
| Skill4 (spin) | V, O, mouse back | LT / L2 |
| Previous / Next | 1 / 2 | D-pad left / right |
| Pause | Escape | **none yet** (needs a Start / Options binding for gamepad-only play) |

Debug only (not for players): **F1** live values overlay, **F2** debug text in the world, **[ ] \\** game speed.

## Decide
- **UI look** (see 02): font ___, panels ___, icons ___
- **HUD contents:** health · energy · skill cooldowns · coins · combo counter · minimap · objective · ___
- **Button layout:** happy with the table above? Changes: ___
- **Skill loadout** (see 05) and how it shows on the HUD: ___
- **Menus needed for the demo:** title · pause · settings · inventory · shop · journal · game over / retry · credits · ___
- **Settings menu:** volume (master / music / effects) · fullscreen / window · resolution · vSync · rebind keys ·
  ___
- **Accessibility wishlist:** screen shake on/off · flashing reduced · timing assist / auto-press for skills · text
  size · colour-blind safe signals · hold-vs-toggle for guard · ___
- **Onboarding:** how does the player learn the controls? (prompts in the first rooms, a tutorial room, ___)

## Screen template (copy one per screen)

```
### Screen: ___
- When it opens: ___       How it closes: ___
- What's on it: ___
- Gamepad navigation: ___
- Pauses the game? yes / no
- Sketch: Docs/Design/Images/___.png
```

## Ideas
- 
- 
