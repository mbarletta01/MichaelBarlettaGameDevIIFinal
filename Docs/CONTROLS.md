# Controls

Every button can be changed in **Options > Controls** (keyboard / mouse and gamepad separately). These are the
defaults, from `Assets/Settings/InputSystem_Actions.inputactions`.

## Playing

| Action | Keyboard / mouse | Gamepad (Xbox / PlayStation) |
|---|---|---|
| Move | WASD or arrow keys | Left stick |
| Aim skills | Mouse cursor | Right stick if tilted, else the left stick / facing |
| Attack (tap = light, hold = charge heavy) | Left click, J, Enter | X / □ |
| Dodge | Space | A / ✕ |
| Guard (hold; press just before a hit to parry) | C, K | Right bumper (RB / R1) |
| Interact (talk, doors, pick up) | E | Y / △ (shared with ability slot 2, see below) |
| Ricochet (hold to wind up, tap on each hit) | F, right click, ; | Left bumper (LB / L1) |
| Ability slot 1 (default: Gather) | G, I | B / ○ |
| Ability slot 2 (default: Pinball) | V, O | Y / △ |
| Consumable (use the item set in the bag) | Left Shift, L | Right trigger (RT / R2) |
| Pinball fine aim, while winding up (tap = tiny step, hold = keep turning) | A / D or ← / → | D-pad left / right |
| Change weapon | Bag (Tab), Weapons tab | Bag (View), Weapons tab |
| Change abilities | Bag (Tab), Abilities tab | same, in the Bag (View) |

**Shared Y:** while an interact prompt is showing ("Talk", "Open"), Y interacts and the ability in slot 2 doesn't
start. No prompt: Y is the ability. The rule follows the control, not the letter: after a remap it applies to
whichever button Interact and slot 2 share (`SharedButtonRules`). On the keyboard nothing is shared (E vs V).

Ability slots: Gather, Pinball and Spin go in two slots (`PlayerLoadout`); whatever is in a slot uses that slot's
button. Pinball fine aim (A / D, d-pad) works in either slot. On a face button the right thumb is busy, so aim with
the left stick.

Free for future actions: R (testing only: arena restart), mouse side buttons, left trigger (LT / L2),
d-pad down. J / K / ; / I / O / L are a right-hand layout for playing without a mouse.

**Layout changes reset old gamepad remaps once.** `ControlRemapping.BindingsVersion` (now 2, 2026-11-18): when a
player's saved version is older, their saved gamepad remaps are cleared once (keyboard remaps stay) and GameLog
says how many. Bump it whenever the shipped gamepad layout changes.

## Menus and co-op

| Action | Keyboard | Gamepad |
|---|---|---|
| Pause (Resume, Options, Save, Load, Restart, Main menu, Quit) | Esc | Start / Options |
| Bag (Items / Weapons / Abilities: use, equip, drop, set as consumable, choose ability slots) | Tab | View / Share |
| Bag, on a highlighted ability: put it straight in a slot | G (slot 1), V (slot 2) | Y / ▲ (slot 2; B / ○ is Back, so slot 1 goes through A) |
| Bag, "Press the button for ...": bind / cancel | slot key / Esc | slot button (B and Y both bind) / View / Share |
| Quest journal | Q | D-pad up |
| In menus: move / press / back | Arrows or WASD, Enter, Esc | D-pad or stick, A / ✕, B / ○ |
| Join as player 2 (local co-op) | - | Start / Options on a second gamepad |
| Cancel a button remap | Esc | View / Share |

Every menu works with a gamepad, keys or the mouse.

## Testing only (Editor, Development and Internal Playtest builds; never in the Public Playtest)

| Action | Key |
|---|---|
| Live values overlay | F1 |
| Debug text in the world | F2 |
| Cheat: auto-PERFECT ricochet presses (toggle) | F3 |
| Quick save / quick load | F5 / F9 |
| Cycle player 2's element on the weapon in hand (the lead's when alone) | F7 |
| Restart the arena fight | R |
| Game speed slower / faster / normal | [ / ] / \ |

No testing tool is on a gamepad button.
