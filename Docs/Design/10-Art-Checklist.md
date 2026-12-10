# 10 · Art checklist

Every piece of art the game's systems use today, plus the ones already decided and on the way. Today almost everything
is greybox: code-drawn shapes, tinted squares and the Ninja Adventure placeholder pack.

**How to read it**
- ★ = what the playtest route (`PT_00` to `PT_07`) shows. Do these first.
- *Later* = for systems that are decided but not built yet. Don't draw these until the system exists.
- Sizes are in **tiles**. Pixels = tiles × your pixels per tile (32 today, or 16 drawn at 2×; still undecided in
  [02 · Art direction](02-Art-Direction.md)). Keep draw sizes to multiples of 0.5 tile.
- **States** = the separate images (or animation) each thing needs.
- **Goes in** = where to plug it in once drawn. Art files go in that system's `Graphics/` folder. The Presets set
  Point filter and no compression on import. Put pivots at the feet (or the base, for objects).

> Many world objects are "one sprite + the code tints it" today (switch goes yellow, plate darkens). Real art can
> keep that (draw one neutral sprite) or replace it with a sprite per state. Per-state sprites need a small view
> change. Ask when you get there.

---

# Part 1 · Systems art (everything that isn't a character)

## 1. Room tiles (environment)
Painted with the Tile Palette on a `RoomTiles` object. Goes in: `World/Graphics/Tiles/` + the `Greybox` palette
(or a new one).

- [ ] ★ **Floor**: base tile + 2–3 variants so big rooms don't look like wallpaper (today: `Tile_Floor`, `Tile_FloorAlt`)
- [ ] ★ **Wall, top face**: what you see from above (today: `Tile_Wall`)
- [ ] ★ **Wall, front face**: the side facing the camera. Needed for the 3/4 view; it's what makes walls look tall
- [ ] ★ **Wall edges and corners**: inner / outer corners, ends. These become a **Rule Tile** once real art exists
- [ ] ★ **Out-of-bounds fill**: the dark beyond the walls (today: `Tile_WallDark`)
- [ ] ★ **Door frame / doorway**: where `SceneDoor`s sit, so exits read as exits
- [ ] **Floor details**: cracks, stains, tile seams, scattered crumbs. Optional second tilemap on top
- [ ] **Props** (kitchen theme): counters, crates, jars, cans, sacks. Tall ones get `OcclusionFade` (fade when you walk behind)
- [ ] *Later* **Pits**: edge tiles all round + the dark inside (pits are decided; no jumping)
- [ ] *Later* **Grate wall**: see-through wall the whip can pull through

## 2. Soft ground (dig areas)
Goes in: `World/Graphics/` + the `SoftGround` palette.

- [ ] ★ **Diggable dirt** tile (today: `Greybox/SoftGround.png`), plus edges if it sits next to floor
- [ ] ★ **Sealing dirt**: visibly different from normal dirt (it closes behind you)
- [ ] **Dug tunnel / hole** look (today: the tile simply disappears)
- [ ] **Refill warning ghost**: today a fading copy of the tile. Fine to keep
- [ ] **Dirt specks** sprayed while digging: today plain squares in a colour from `SoftGroundConfig`. Optional 2–3 speck sprites

## 3. Puzzle pieces (world objects)
Goes in: each prefab's sprite child (`Prefabs/World/`).

- [ ] ★ **HitSwitch** (~1 tile): off, on. Hit = a quick pop (code). A timed switch also needs a "running out" look:
  a draining ring or blinking (today: colour only)
- [ ] ★ **Gate** (1 tile wide per segment, any length): closed, open. It sinks into the floor today. Art can do the
  same, or an animation (bars lowering)
- [ ] ★ **Signal light** (~0.5 tile): off, on. Shows a switch / gate is powered
- [ ] **Pressure plate** (1 tile): up, pressed down
- [ ] **Push block** (1 tile): one sprite. Optional dust puff when it slides
- [ ] **Weapon hint marks**: a small symbol on switches and breakables that only one weapon works on:
  Cut (sword), Lash (whip), Pierce (bow), Smash (hammer). Players need to see *why* a switch ignored them
- [ ] *Later* Countdown / best-time display for dig races (could be UI instead, see §7)

## 4. Breakables
Goes in: `Prefabs/World/Breakable_*`. Decided: every weapon breaks basic things; special walls keep their weapon;
breaking drops loot, plays a sound and throws fading debris.

- [ ] ★ **Pot** (~0.8 tile): whole, broken (shards left on the floor, or nothing)
- [ ] ★ **Bush** (~1 tile): whole, cut stump
- [ ] ★ **Cracked wall** (1 tile, matches the wall tiles): cracked, broken rubble. Today a hit darkens it (`Crack Darken`)
- [ ] **Debris pieces**: 3–5 small chunks per breakable type that fly and fade (pot shards, leaves, stones)
- [ ] *Later* Special walls for other weapons, if the world needs them (e.g. something only the whip or bow opens)

## 5. Items and pickups
One image per item does two jobs: its **Icon** in the Bag / Shop / HUD and its **sprite on the ground**.
Goes in: the item's asset, field *Icon* (`Items/Data/`, `Weapons/Data/`), files in `Items/Graphics/` (new folder).

- [ ] ★ **Weapons**: Sword, Hammer, Bow, Whip. Icons (~0.75 tile), and a world pickup that looks special
  (pedestal, glow, Zelda-style)
- [ ] ★ **Heals**: Small Heal, Large Heal
- [ ] ★ **Coins**: ground sprite (a spin or shine animation is nice) + a HUD / shop icon
- [ ] **Material, Token, Trinket**: today's sample items (`Item_Material`, `Item_Token`, `Item_Trinket`). Draw only if they stay
- [ ] **Pullable pickup** (`Pickup_Pullable`): uses the item's own icon; maybe a hook-point glint so players know the whip grabs it
- [ ] **Drop icon** in the Bag (BagScreen *Drop Sprite*)
- [ ] *Later* **Energy shard** (collect N for more max energy)

## 6. Combat effects (VFX)
Today these are code-drawn lines and squares. Sprite sheets can replace them one at a time.

**Every fight**
- [ ] ★ **Hit sparks**: today code streaks (`SparkBurst`, colours in `CombatFeedbackConfig`). A 3–5 frame impact burst
- [ ] ★ **Kill burst**: an enemy pops / falls apart
- [ ] ★ **Explosion**: warning ring, blast, smoke (`Blast`, used by the Exploder)
- [ ] ★ **Damage numbers font**: a small pixel digit font. White dealt, red taken, pale blue chip, green damage over time
- [ ] ★ **Blob shadow** under everything that moves (today `Greybox/ShadowBlob.png`; fine to keep)
- [ ] **Hit flash**: white flash on the struck sprite. Already a material; keep it
- [ ] **Status marks**: something on a character taking damage over time (bubbles, sizzling)

**Weapon swings**: today an outline of the area each hit covers (`PlayerWeaponView`, `Weapons/Data/WeaponView`)
- [ ] ★ **Sword**: slash arc (light), lunge streak (heavy)
- [ ] ★ **Hammer**: swing arc (light), ground slam ring + cracks (heavy)
- [ ] ★ **Whip**: lash line (light), crack spark at the tip (heavy)
- [ ] ★ **Bow**: arrow sprite (~0.5 tile), beam (heavy: a laser that swells and snaps)
- [ ] **Charge ring**: fills as you hold for a heavy, flashes when full

**Guard and dodge**
- [ ] ★ **Guard**: shield arc in front of the player (today a blue line), brighter on the perfect-guard window
- [ ] ★ **Perfect guard** flash (yellow)
- [ ] **Dodge**: afterimages or a dust puff

**Spinning-top skills**: these previews teach the moves, so they matter
- [ ] ★ **Ricochet**: target ring, path dots + ghost, "no target" red line, hit-number badges, rhythm beat marker,
  afterimages while flying
- [ ] ★ **Spin result words**: GOOD / EARLY / MISS / NO TARGET / FLIP / WHIP / PERFECT. Today plain text. Sprite words read much better
- [ ] ★ **Spinning ring** around the garlic while a skill runs
- [ ] **Pinball**: bank-shot line, bounce rings (green = press now, red = too late), bounce counter
- [ ] **Spin**: launch arrow, spin meter with the whip zone

## 7. UI (canvas)
Built from prefabs in `Prefabs/UI/`. Colours and font come from one asset: `UI/Data/UITheme`. Most frames should be
**9-slice** sprites so they stretch to any size.

**Shared pieces** (every menu uses them)
- [ ] ★ **Font**: a pixel font with upper / lower case, digits, punctuation and accents if you'll translate.
  Made into a TextMeshPro font asset, then set on `UITheme`
- [ ] ★ **Panel frame** (9-slice)
- [ ] ★ **Button** (9-slice): normal, selected (gamepad focus), pressed, disabled
- [ ] **Selection cursor**: arrow or hand next to the focused button (optional but very "RPG")
- [ ] **Slider**: track, fill, handle
- [ ] **Toggle**: box, tick
- [ ] **Scrollbar**: track, handle
- [ ] **Tab** (Options): normal, selected

**HUD** (top left, `UI/Data/HudConfig`)
- [ ] ★ **Health bar**: frame + fill (or hearts, if you prefer)
- [ ] ★ **Energy bar**: frame + fill
- [ ] ★ **Skill icons**: Ricochet, Pinball, Spin. Each needs ready, recharging and not-enough-energy looks
- [ ] ★ **Weapon-in-hand slot**: frame for the weapon's icon. The HUD row exists (name + icon under the skill pips); it shows each weapon's *Icon* once drawn
- [ ] **Coin counter** icon

**Menus and screens**
- [ ] ★ **Title screen**: logo + background (main menu)
- [ ] ★ **Dialogue box**: frame, name plate, "next" arrow (blinks when the line is done)
- [ ] ★ **Portraits**: Player, Guard, Merchant, Villager. Default face each, plus expressions as the writing needs them
  (`[Guard:angry]`). Goes in: `Story/Data/Dialogue/Speakers/`
- [ ] ★ **Interact prompt**: button glyph + text ("Talk", "Open")
- [ ] ★ **Game Over** and **Victory** screens: title art or banner
- [ ] **Pause** menu frame
- [ ] **Bag**: row frame, selected row, equipped mark
- [ ] **Shop**: price / coin tag, can't-afford look
- [ ] **Journal**: quest active, quest done marks
- [ ] **Notice banner** ("Saved.", "Quest complete")
- [ ] *Later* Dig race timer and best time

**Button glyphs** (the playtest asked for these)
- [ ] ★ **Keyboard keys** and **mouse buttons**
- [ ] ★ **Xbox**: A B X Y, LB RB LT RT, sticks, d-pad, View, Menu
- [ ] **PlayStation**: ✕ ○ □ △, L1 R1 L2 R2, sticks, d-pad, Share, Options
- [ ] **Steam Deck** (often the Xbox set is enough)

**Other**
- [ ] **Mouse aim reticle**, if you want one while aiming skills with the mouse
- [ ] **Screen fade / room transition**: today a plain black fade. Fine to keep
- [ ] *Later* **App icon**, store capsule art, trailer key art

---

# Part 2 · Characters (everything that is a character)

Character art goes on the prefab's `Visual/Body` child, played by a `SpriteAnimationSet` (`Anim_*` in the system's
`Graphics/` folder).

**The animation set every fighter can use**, each in 4 facings (down, up, left, right). A missing facing uses down;
a missing clip uses Walk / Idle, so you can start small:
`Idle · Walk · Attack · Dodge · Charge (holding a skill) · Spin (spinning-top skill) · Hurt`

## Player (garlic, 1.2 tiles)
- [ ] ★ All 7 clips × 4 facings (Spin can be one facing: it's a top)
- [ ] ★ **Defeated** (death or collapse). No clip for it yet: needs a new clip key in code
- [ ] Attack per weapon, if the swings should differ (today one Attack clip for all weapons)
- [ ] Holding each weapon, if the weapon should show in hand
- [ ] ★ Portrait (dialogue)

## Enemies
Each one: Idle, Walk, Attack (the wind-up / tell is the important frame), Hurt, plus a death.

- [ ] ★ **Charger** (1.1): plus a charging pose and the red warning line before it charges
- [ ] ★ **Swarmer** (0.45): small, comes in groups. Few frames are fine
- [ ] ★ **Lobber** (0.8): plus its **projectile** (`LobberEnemy`, *Projectile Sprite*) and landing marker / puddle (hazard zone)
- [ ] ★ **Shield** (1.3): plus the shield itself, shield up, shield broken
- [ ] ★ **Exploder** (0.6): plus a fuse / blinking state before it goes off
- [ ] **Telegraphs** shared by all enemies: red warning line, red circle (today code-drawn)

## Boss (many times taller than the player)
- [ ] ★ Body: idle, hurt, defeated
- [ ] ★ Each attack's tell + strike (`TelegraphedStrike`)
- [ ] ★ Cast colours: orange, purple, green (one per attack type)
- [ ] ★ Hazard zones on the floor
- [ ] A **boss health bar** (UI)

## NPCs
Idle + Walk, 4 facings. No combat clips.
- [ ] ★ **Merchant** (+ a stall or counter prop)
- [ ] **Villager**
- [ ] **Guard**

## Training dummies (Gym and tutorial only)
- [ ] ★ **Training dummy**: idle, hit wobble
- [ ] **Dummy attacker**: plus its tell

---

## Not art, but on the same list
Sounds are swapped the same way (`SoundEffect` assets, never code): see [09 · Audio direction](09-Audio-Direction.md).
