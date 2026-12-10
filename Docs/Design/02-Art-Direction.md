# 02 · Art direction

**Settle this before the artist starts.** The view size and tile size decide how big every room, character and effect
needs to be. What to draw: [10 · Art checklist](10-Art-Checklist.md).

## What we have now
- **Camera view:** 640×360 reference at 32 pixels per tile, so **20 × 11.25 tiles** on screen
  (`Camera/Data/CameraConfig`, *Reference Resolution*). It scales to fit any window the same way
  (*Window Fit = Fixed View*).
- **Placeholder art:** the Ninja Adventure pack (`Assets/ThirdParty/`). It's **16-pixel art drawn at 2×** on our 32 px
  tiles, so it reads like a 320×180 game: chunky, "8-bit". That's a big part of why things feel big and blocky today.
- **Sizes** (in tiles; 1 tile = 32 px): player **1.2**, Swarmer 0.45, Exploder 0.6, Lobber 0.8, Charger 1.1,
  Shield 1.3, Boss many times taller. Each is the *Size* on the character's Stats asset
  (`Enemies/<Name>/Data/*Stats`, `Player/Data/PlayerStats`).
- **Animations** the code already asks for, per character: Idle, Walk, Attack, Dodge, Charge (holding a skill),
  Spin (a spinning-top skill), Hurt. Each in four facings (down, up, left, right). Defined in
  `Anim_*` SpriteAnimationSets in each system's `Graphics/` folder.
- **Colours already used as signals** (placeholders, but players learn them):

  | Colour | Means |
  |---|---|
  | red | an enemy attack is coming (warning lines, circles) |
  | orange / purple / green | boss casts |
  | **green** | press now (ricochet ring, pinball next-bounce ring, spin whip zone) |
  | gold | PERFECT |
  | light blue | immune / invulnerable |
  | white flash | blocked |
  | yellow | perfect guard |
- **Look:** 2D lights and lit sprites, soft blob shadows under characters, a light vignette and bloom
  (`Camera/Data/GamePostProcessing`).
- **HUD:** placeholder bars and pips, top-left (`UI/Data/HudConfig`).

## Decide
- **View size:** 20×11 tiles (close, chunky) · about 25×14 (800×450) · about 30×17 (960×540, common in modern
  top-down pixel games) · ___
  *Try it live: change Reference Resolution in CameraConfig during Play mode.*
- **Art pixel density:** ___ px per tile (16 = retro / chunky, 32 = more detail).
- **Player height:** ___ px (examples: 24, 32, 48).
- **Palette:** ___ colours, mood ___. Link or paste the palette: ___
- **Outlines:** none · dark outline · coloured outline · ___
- **Signal colours:** keep the table above? Changes: ___
- **Reference board** (games, illustrations, food photography): ___
- **Enemy readability rule** (e.g. "every attack has a 0.4 s+ telegraph in red"): ___
- **UI style** (font, panel shapes, icon style): ___
- **Effects style** (hit sparks, trails, explosions): ___

## Ideas
- 
- 
