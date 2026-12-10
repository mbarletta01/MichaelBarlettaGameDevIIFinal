# GarlicGame — Systems Guide

How the vertical-slice code works, where everything lives, and what to touch when you want to change something.
Written for the whole team, including people who don't write much code.
Paper design (pitch, art direction, levels, enemies, items, story, puzzles, UI, audio, scope) lives in
[Design/](Design/README.md), starting with the [Game Design Document](Design/00-Game-Design-Document.md).

> **Status:** greybox. Everything is placeholder shapes. Code lives in each system folder's `Scripts/` under `Assets/_Project/` (see §3).
> 2026-11-20: **layers put to first use.** A few layer pairs no longer touch (Sensor and Pickup pairs; enemies walk
> through weapon / element pickups) and five queries skip layers they never wanted (§12, Layers).
> 2026-11-19 (later): **physics and sorting layers.** Everything had been on layer Default. Characters, walls, pickups,
> projectiles and trigger areas now each have a physics layer, and drawing uses named sorting layers (Ground → Effects).
> Nothing played or looked different at that point (matrix all-on until 2026-11-20).
> 2026-11-19: **weapon tiers, elements, fire torches.** Each weapon has 3 tiers (damage only), bought with one shared
> upgrade material at an **upgrade station** (§6.4a). **Elements** are found key items set on any weapon in the bag;
> fire is built (fire damage + burn, §6.4b). **Torches light from fire damage only**; hits that don't count now say
> "no" (smoke puff, shake, sound slot) on every switch and breakable (§9c). Save v9. Test room `Gym_Upgrades`.
> 2026-11-18 (overnight): **HUD and bag revamp.** New gamepad layout (slots on B / Y, guard RB, a **Consumable**
> button on RT; keyboard unchanged; Y is shared by Interact and slot 2, §5). The HUD is squares with button badges:
> bars + ricochet square + coins top right, a face-button diamond + consumable bottom right, a canvas boss bar top
> centre, the interact prompt over the thing (§13). Ricochet "ready" cue: pulse, glint, sound slot. Consumable slot
> saved (save v8, §9b). The bag has Items / Weapons / Abilities tabs, an equipped strip and a bind pop-up (§12.3).
> 2026-11-17 (combat punch): the sword has a **three-hit light combo** (§6.4, `LightCombo`); kills get an extra freeze
> and a camera punch, a room's last kill a longer freeze + slow motion (§7.5a); new **Feel** log lines, menu open times
> and a per-room summary (§13). Tuning pass on the sword, heavy, kill shake and ricochet perfect freeze (§6.4, §7.5a).
> 2026-11-17 (daytime): measured PT_02 (24 enemies) with the new **Measure Frame Cost** tool; all IMGUI now goes through
> one `ImmediateGui` (§13); public builds log less (§13); the charged cone skill is **deleted** (§6.6); running buffs
> are **saved** (save v7, §9b); pots and bushes placed in PT_01 / 03 / 04 / 06; the boss drops nothing; common
> ingredients drop half as often.
> 2026-11-17 (overnight): **coins and hearts drop** from enemies and breakables (pieces of 1 / 5 / 20 that pop out,
> blink and vanish; hearts heal on touch), **you start with 0 coins**, **cooking** at a Stove (two ingredients → an
> item; recipes in one `RecipeBook`), **timed buffs** from brews (energy gain, damage dealt, damage taken, ricochet
> auto-perfect) — all §9b. Saves are written safely (temp file + backup, §12.3). Every number is a placeholder.
> 2026-11-05 (later): **ground warnings** are real effects now, not debug lines: lobbed shots, boss meteors, crusher,
> add landings and lobber puddles all draw through one shader (`GroundWarning.shader`) and one view on GameSystems,
> tuned in `Combat/Data/GroundWarningStyle` (§7.5f). Falling things cast a growing shadow; impacts flash.
> **Boss:** no longer fades when you walk behind it (OcclusionFade removed); in PT_07 it stands against the top
> wall (5, 5.5) so you can't get behind it.
> **Charger:** winds up longer (1.0 s), charges shorter (7 tiles), skids early once it has run past you, and keeps
> chasing after a long charge (new **Chase Range** on every enemy, §8.1).
> 2026-11-05: **skill unlocks + found weapons + story flag triggers.** Pinball and spin start **locked**
> (*Unlocked When* on each skill, §6.9); a locked skill ignores its button and hides from the HUD, and a notice pops
> up when it unlocks. Weapons are **found**: `Pickup_Weapon` (§9b) puts one in the bag and in your hand. In the
> playtest you start with nothing, find the sword in PT_01, the other three in PT_04, and pinball unlocks when you
> walk up to the merchant. `StoryFlagTrigger` (§9c) raises story flags on room start or walk-in; dev gyms, Arena_01
> and Room_Social use one to unlock every skill. Push block's light-hit nudge is now **eased** (§9c).
> 2026-11-04: **canvas UI** — every menu now scales with the screen and works on a gamepad: Main menu, Pause, Options,
> Bag (equip weapons on a pad), Journal, Shop, Game Over / Victory, plus the HUD, notices, the interact prompt and a
> dialogue box that types letter by letter. Theme asset, Menu and text size option (§12, "Canvas UI").
> Same day: **whip pull** — a whip crack pulls blocks until they're next to you and yanks pullable items
> (`Pickup_Pullable`) straight to you. Sword lunge toned down (1 → 2.5 tiles, slower). Pull station in the Weapons
> Gym (§9c).
> Same day: **PushBlock + PressurePlate** — the hammer's tap nudges a block one tile, its charged slam slides it
> until something stops it (and hurts an enemy it hits); plates turn on under blocks. Push station in the Weapons
> Gym (§9c).
> Same day: **Breakable** (cracked walls, pots, bushes; broken by the right tag) and the **Weapons Gym**, one
> station per weapon (§9c).
> Same day: **one weapon in hand, weapons are items** — found / owned like items, changed in the bag (Tab →
> Equip), saved (save v5); 1 / 2 switching removed. Weapon moves carry ability tags `Cut` / `Lash` / `Pierce` /
> `Smash` for world objects (§6.4).
> Same day: **pinball Fine Aim** — cursor / stick for the direction, A / D, ← / → or d-pad nudge it; the mouse
> no longer snaps the aim away (§6.9).
> Same day: **weapons are their own system** — moves, settings and weapon assets moved from `Player/` to `Weapons/`
> (namespace `GarlicGame.Weapons`); the swing's settings class is now `SwingMoveSettings` (was `PlayerAttackConfig`).
> Nothing about how they play changed (§3, §6.4).
> Same day: **rooms can be painted with tiles** — `RoomTiles` prefab + **Greybox** tile palette (§12, "Painting
> rooms with tiles"). **Dirt challenges:** a gate race in `Gym_Dig`, built from existing pieces (§9c, SoftGround).
> The ricochet wind-up preview no longer shows the closing timing rings or beat flash (switches to bring them back,
> §6.10).
> 2026-11-02: **ricochet puzzle timing split from fights** — puzzle segments have their own press windows and are
> hit or miss (no PERFECT); the config's headers say *Fight:* / *Puzzle:* (§6.10). A fight PERFECT also refunds
> energy (`Energy On Perfect`).
> Same day: **folders reorganised by system** (Player, Enemies, World, Combat, ... each with Scripts / Graphics /
> Audio / Data; Prefabs and Scenes stay shared). Nothing about how the game plays changed (§3).
> 2026-10-28: **presentation pass 1** — debug text hidden by default (F2), a placeholder HUD, a fixed
> camera view at any window size, camera lookahead, 2D lighting with blob shadows, and post-processing (§10, §13).
> Same day: the ricochet's trip is now **travel → hang → strike** (no more crawling in tight spaces),
> with a random **wall-bank** flourish, and its wind-up preview is an osu-style **rhythm preview** (§6.10).
> 2026-10-26: the spinning-top skills no longer draw anything themselves — their visuals moved to views
> (`SpinningTopView` + one view per skill) with one shared `SpinningTopViewConfig` (§6.9, Views).
> Before that (2026-10-04): skill energy, cancel windows and the three spinning-top skills — ricochet, pinball,
> spin (§6.1, §6.8–6.12).

---

## Contents

1. [The big picture](#1-the-big-picture)
2. [Unity basics used everywhere](#2-unity-basics-used-everywhere)
3. [Folder map](#3-folder-map)
4. [Config assets (ScriptableObjects) and auto-assign](#4-config-assets-scriptableobjects-and-auto-assign)
5. [Input](#5-input)
6. [The player](#6-the-player)
7. [The combat core (how a hit works)](#7-the-combat-core-how-a-hit-works)
8. [Enemies](#8-enemies)
9. [The boss](#9-the-boss)
9b. [Inventory, items and interaction](#9b-inventory-items-and-interaction-non-combat-systems)
9c. [World mechanics: switches, gates, remembered state](#9c-world-mechanics-switches-gates-remembered-state)
10. [Camera and visibility](#10-camera-and-visibility)
11. [Sizes and proportions](#11-sizes-and-proportions)
12. [Scenes and prefabs: building the game](#12-scenes-and-prefabs-building-the-game)
13. [Placeholder visuals and debug text](#13-placeholder-visuals-and-debug-text)
14. [Recipes: common changes](#14-recipes-common-changes)
15. [Rules, gotchas and known limitations](#15-rules-gotchas-and-known-limitations)
16. [Glossary](#16-glossary)

---

## 1. The big picture

The game is a top-down action game. Everything in combat is built from a few small, reusable pieces:

```
            INPUT                     CONFIG ASSETS (all tuning numbers)
              │                                  │
              ▼                                  ▼
   ┌──────────────────────┐          ┌────────────────────────┐
   │ Player action scripts│          │ Enemy / Boss scripts   │
   │ move, dodge, attack, │          │ (phase machines on top │
   │ guard, skills        │          │  of EnemyBase)         │
   └──────────┬───────────┘          └───────────┬────────────┘
              │ build a HitInfo, find Hurtboxes  │
              └───────────────┬──────────────────┘
                              ▼
                   ┌────────────────────┐
                   │      Hurtbox       │  ← the single gate every hit passes through
                   │ ignore? guard?     │
                   │ damage → events    │
                   └─────────┬──────────┘
          ┌──────────────────┼───────────────────┬───────────────────┐
          ▼                  ▼                   ▼                   ▼
       Health        KnockbackReceiver       HitFlash      PlayerHitReaction / AI
   (HP, died event)  (shove + stun)       (red tint)       (react to being hit)
```

Three design ideas explain most of the code:

- **Numbers live in config assets, not in code.** Anything that affects feel (speeds, timings, damage, sizes) is a
  field on a ScriptableObject asset you can edit in the Inspector, even while the game runs.
- **Every hit goes through one door: the Hurtbox.** Attacks never subtract HP directly. They describe the hit
  (`HitInfo`) and hand it to a Hurtbox, which decides what happens.
- **Actions don't talk to each other directly.** The player's actions coordinate through `PlayerStateController`;
  reactions to hits listen to events on the Hurtbox. You can add or remove a piece without editing the others.
- **A broken listener can't break the thing it listens to.** Every event is raised with `SafeEvent.Raise`, which calls
  each listener on its own. If one fails (a sound with a missing clip, a view with a missing sprite), its error shows in
  the Console and everything else carries on: the skill keeps going, the enemy still dies, the other listeners still
  hear about it. So sounds, effects and UI can never stop gameplay. New events should be raised the same way.
  The same goes for quests: enemies announce `EnemyBase.AnyDefeated` and `GameSession` counts kill objectives from it,
  so enemy code doesn't know quests exist.

---

## 2. Unity basics used everywhere

If you're new to Unity code, these are the concepts you'll see in almost every file.

| Concept | What it means here |
|---|---|
| **GameObject / Component** | A GameObject is a "thing" in the scene; components are the scripts and parts attached to it (SpriteRenderer, Rigidbody2D, `PlayerDodge`...). |
| **MonoBehaviour** | A script that can be attached to a GameObject. Unity calls certain methods on it automatically (below). |
| **Awake** | Called once when the object is created. Used to grab references to other components. |
| **OnEnable / OnDisable** | Called when the component turns on/off. Used to subscribe/unsubscribe from events (always in pairs). |
| **Update** | Called every rendered frame. We **read input** here so no key press is missed. |
| **FixedUpdate** | Called every physics step (a fixed 50× per second). We **change velocities and run AI** here so behaviour is identical at any frame rate. |
| **OnValidate** | Editor-only: runs when a component is loaded or edited in the Inspector. We use it to auto-fill config slots. |
| **OnGUI** | Draws the temporary debug text (HP numbers, AI state). |
| **`[SerializeField] private`** | "Other scripts can't touch this, but it shows in the Inspector and is saved." |
| **Rigidbody2D + velocity** | The physics body. Characters move by setting `linearVelocity`, never by teleporting, so walls and collisions work. |
| **Collider2D / Trigger** | A shape for physics. A *trigger* collider detects overlaps but doesn't block movement. |
| **Physics overlap query** | `Physics2D.OverlapBox/OverlapCircle` asks "which colliders are inside this shape right now?" — that's how every attack finds what it hit. |
| **Event (`event Action`)** | A list of functions to call. `hurtbox.Hit += OnHit` means "call my OnHit whenever a hit lands". We raise them with `SafeEvent.Raise(Hit, hit, this)` rather than `Hit?.Invoke(hit)`, so one failing listener can't stop the rest. |
| **Interface** | A promise that a class has certain members (e.g. `IHitInterceptor.Intercept`), so code can use it without knowing its exact type. |
| **Inheritance** | `ChargerEnemy : EnemyBase` means the Charger gets all of EnemyBase's code and adds its own. `abstract` / `override` are the mechanics of that. |
| **Coroutine** | A method that can pause and continue on a later frame (used by HitStop). |
| **Prefab** | A saved, reusable GameObject (e.g. the Swarmer add). `Instantiate` makes a live copy. |
| **Time.timeScale** | Game speed. 0 freezes gameplay — that's how hitstop works. |

---

## 3. Folder map

Folders are **by system**. Each system has the same subfolders: `Scripts/` (code), `Graphics/` (sprites,
animation sets), `Audio/` (sound assets), `Data/` (config and stats assets — where you tune). A subfolder only
exists once it has something in it. **Prefabs** and **Scenes** are shared, one folder each, so you can grab
anything quickly.

```
Assets/_Project/
  Player/
    Scripts/    PlayerStateController (+IPlayerAction), PlayerMovement, PlayerDodge, PlayerAttack,
                PlayerGuard, PlayerHitReaction, BodyPassThrough (+EnemyPassThrough,
                RicochetPassThroughBodies, SoftGroundPassThrough), CoopJoin,
                spinning-top skills: PlayerWindUpSkill (shared base), PlayerRicochetSkill (+RicochetRules),
                PlayerPinballSkill (+PinballRules), PlayerSpinSkill (+SpinRules),
                RicochetTripMotion + RicochetFlowRules (hop and beat maths), RicochetPreview,
                and the player's config classes (PlayerMovementConfig, RicochetSkillConfig, ...)
      Views/    PlayerBodyView, GuardView, SpinningTopView, RicochetSkillView,
                RicochetCameraView, PinballSkillView, SpinSkillView, PlayerSoundsView, PlayerWeaponView
    Graphics/   Anim_Player
    Audio/      Sound_Swing, Sound_Dodge, Sound_Ricochet*, Sound_SkillLaunch, Sound_ConeFire
    Data/       PlayerMovementConfig, PlayerDodgeConfig, PlayerGuardConfig, skill configs,
                SpinningTopViewConfig (what the three spinning tops look like), PlayerEnergyConfig, PlayerStats,
                PlayerSounds, RicochetCamera (the ricochet's zoom / punch / shake), RicochetBulletTime, AttackInput
  Weapons/      what any fighter could wield (namespace GarlicGame.Weapons; nothing in it knows about the player)
    Scripts/    AttackMove + the moves (SwingMove, LungeMove, SweepMove, ConeSlamMove, ShotMove, PierceShotMove),
                MoveHits, AttackShape, AttackContext (what a move needs from its user), Arrow, LightCombo (which light
                step plays next), WeaponHitBonus (tier x + element), WeaponUpgradeRules, WeaponElementRules,
                WeaponElementChoices, UpgradeStation
      Settings/ AttackMoveSettings, ChargedMoveSettings, one per move (SwingMoveSettings, ...), WeaponDefinition
                (+ WeaponTier), WeaponUpgradeConfig, ElementDefinition, WeaponViewConfig
      Views/    ArrowView, UpgradeStationView
      Views/    ArrowView
    Data/       Sword / Whip / Bow / Hammer (+ _Light, _Heavy), WeaponView
      Weapons/  Sword, Whip, Bow, Hammer (+ their _Light / _Heavy moves), AttackInput, WeaponView
  Enemies/      one folder per enemy, each with Scripts/ (enemy + its config class), Graphics/ (Anim_*),
                Data/ (its Config + Stats assets)
    Charger/  Lobber/  Shield/  Swarmer/  Exploder/ (+ ExploderBlast)  Splitter/  Caster/
    Boss/       StationaryBoss (+ .Adds), TelegraphedStrike, StationaryBossConfig / Stats
    Dummies/    TrainingDummy, DummyAttacker, DummyAttackConfig, TrainingDummyStats
    Shared/     what every enemy uses: EnemyBase, EnemyConfigBase, AttackTurns, EncounterPacing (config + asset),
                ArenaDirector, and attack pieces used by more than one (LobbedProjectile, HazardZone)
  NPCs/
    Scripts/    NpcBase, NpcDialogue, MerchantShop
    Graphics/   Anim_Villager, Anim_Guard, Anim_Merchant
  World/
    Scripts/    signals (WorldSignal, SignalInput, SignalGroup), HitSwitch, Gate, Breakable (+BreakCounter),
                PushBlock (+PushRules), Pullable, PressurePlate (+PlateTimer), WorldDebugList (what F1 lists nearby),
                SoftGround, Surface (+SurfaceContact, SurfaceRules), GustZone (+WindReceiver, WindRules), RoomEncounter,
                WorldId, SceneDoor, SceneEntry,
                OcclusionFade, RicochetPassThrough;
                Views/ = their views
    Graphics/   Greybox/ (WhiteSquare, FloorChecker, ShadowBlob, Shapes/), Tiles/ (greybox floor + wall tiles),
                Palettes/ (tile palettes: Greybox, SoftGround)
    Data/       HitSwitch (+ HitSwitch_Race, HitSwitch_Bow), Gate, Breakable, PushBlock, PressurePlate, SoftGround
                configs, Surface_* (Sticky, Hot, Mat), Burn_HotFloor, Gust_Freezer / Gust_Draft, GreyboxProportions
  Combat/       shared combat rules every character uses
    Scripts/    HitInfo, Hurtbox, Health, KnockbackReceiver, Energy (+EnergyPool), HitStop (+ImpactRules),
                HitFlash, CombatTarget, BodyScale, Blast, CombatFeedback, damage + stats config classes,
                buffs (BuffDefinition, BuffSet, BuffReceiver)
      Views/    CharacterView, SpriteAnimatorView, DamageNumbersView, CombatSoundsView
    Audio/      Sound_EnemyHit, Sound_PlayerHurt, Sound_Block, Sound_PerfectGuard, Sound_Death, Sound_Explosion
    Data/       CombatFeedbackConfig, CharacterViewConfig, DamageNumbersConfig, CombatSounds, AttackTags/, Buffs/
  Camera/
    Scripts/    GameCamera, CameraEffects (zoom holds / punches), CameraShake, CameraConfig
    Data/       CameraConfig, GamePostProcessing
  Story/
    Scripts/    QuestDefinition, QuestLog, DialogueDefinition, SpeakerDefinition; Quests/ = quest conditions
    Data/       Quests/ (quest assets), Dialogue/ (dialogue assets, Speakers/ = name + portraits)
  Items/
    Scripts/    ItemDefinition, ConsumableItem (+ ItemEffect: HealEffect, BuffEffect), ItemStack, InventoryModel,
                PlayerInventory, Wallet, ItemPickup; drops: LootTable, LootRules, LootDrop, LootSettings, CoinPickup,
                CoinSplitRules, HealthPickup, DropPlacement; cooking: RecipeBook, CraftingRules, Stove
      Views/    DropPopView (hop out), CoinView (look by value, blink)
    Data/       ItemDefinition assets (Item_SmallHeal, Item_Material, ingredients, brews, ...), Loot_* tables,
                RecipeBook, Effects/
  UI/
    Scripts/    canvas UI (namespace GarlicGame.UI): UIRoot, UIScreen, UITheme, UIStyle, UINav, UIScrollFollow;
                screens MainMenuScreen, PauseScreen, OptionsMenu (+.Rows), BagScreen (+.Details, .Actions;
                BagBindPopup, EquippedStripView), JournalScreen, ShopScreen, EndScreen; views HudView (+.TopRight,
                .Diamond, .Consumable; HudMeter), BossBarView, PromptView, NoticeView, DialogueBox, GameOverView;
                Slots/: SlotView + SlotStyle (one square), ButtonBadge + ButtonBadgeRules (+ ButtonGlyphSet hook),
                PlayerSquares (what each equipped square shows);
                rows UISliderRow, UIToggleRow, UIButtonRow. GameOverScreen = the death / victory flow (draws nothing).
                CRT filter (CrtOverlay, CrtRendererFeature, CrtSettings).
                Replaced old IMGUI screens: PauseMenu, InventoryScreen, MainMenu (class), QuestJournalScreen. Still
                used by the stray old scenes at the Assets/ root (GarlicGameSave*.unity, Assets/MainMenu.unity, not in
                Build Settings); delete those scenes first, then these four scripts. PlayerHudView deleted 2026-11-17.
    Graphics/   CRT.shader + CRT.mat
    Data/       UITheme, HudConfig, SlotStyle, GameOverConfig
  Core/         things the whole game runs on
    Scripts/    GameSession, SaveData, GameFlow + SceneFade (scene changes), SoundPlayer + SoundEffect,
                PlayerOptions, ControlRemapping, Interaction (IInteractable), GameLog, DebugTools,
                DebugOverlay (F1), DebugShapes, DebugGUI, ContentAsset + ContentCatalog, ConfigAutoAssign
    Data/       SceneCatalog, Frictionless (physics material)
    Resources/  ContentCatalog, DamageRules, ImpactSettings, SoundSettings, CrtSettings, CoopSettings,
                SceneFadeSettings (loaded by name while playing)
  Editor/       ContentCatalogBuilder (automatic catalog refresh), ContentValidator, ReadOnlyDrawer, BuildProfileSetup
  Prefabs/      Characters/ (Player, dummies), Enemies/, NPCs/, Systems/ (GameSystems), World/ — see §12
  Scenes/Rooms/ Arena_01, Room_Social      (the game's levels)
  Scenes/Rooms/Playtest/ PT_00 … PT_07     (the playtest demo, one room per beat)
  Scenes/Dev/   Gym_Movement, Gym_Enemies, Gym_Boss, Gym_World, Gym_Dig, Gym_Surfaces, Gym_Wind, Gym_Shaders, Gym_Dark, Gym_Weapons   (testing sandboxes)
  Scenes/       MainMenu
Assets/ThirdParty/Ninja Adventure - Asset Pack/   placeholder art (CC0), 16 px per tile
Assets/Settings/Presets/   PixelArt_16px / PixelArt_32px import Presets (applied per folder by the Preset Manager)
Assets/Settings/InputSystem_Actions.inputactions   (input bindings)
Assets/_Project/Tests/EditMode/   automated tests for the rules code (damage, energy, ricochet / pinball / spin
                                  rules, inventory, quests, saves). Run them with GarlicGame > Run Tests.
Assets/_Project/Tests/PlayMode/   tests that play a real scene with a pretend gamepad (FuzzPad).
                                  GarlicGame > Run Play Mode Tests (~1 min): e.g. focus lost while holding X.
                                  GarlicGame > Run Lockup Fuzz (5 min): random mashing in PT_01_Tutorial; every
                                  few moves it checks X still attacks. A failure prints the seed, the last inputs,
                                  the recent log and the player's F1 values. Keep the Unity window in front.
```

Namespaces: `GarlicGame.Player`, `GarlicGame.Combat`, `GarlicGame.Enemies`, `GarlicGame.Systems`,
`GarlicGame.Data`, `GarlicGame.EditorTools`. They still follow the old folders (the 2026-11-02 reorg only moved
files), so a config class in `Player/Scripts/` is still in `GarlicGame.Data`.

---

## 4. Config assets (ScriptableObjects) and auto-assign

### What they are
A **ScriptableObject** is a data file saved in the project (`.asset`). Each script that needs tuning numbers has a
`config` slot pointing at one. All enemies of a type share one config, so editing it changes all of them — including
live, during Play mode (changes made in Play mode to *assets* are kept when you stop).

Pattern used in every config class:
- Fields are `[SerializeField] private` with a `[Tooltip]` explaining the number (hover it in the Inspector).
- Read-only properties at the bottom (`public float MaxSpeed => maxSpeed;`) are how code reads them, so nothing
  changes a tuning value by accident.
- `[CreateAssetMenu]` adds it to **Right-click → Create → GarlicGame → ...**.
- Enemy configs inherit `EnemyConfigBase` (move speed, acceleration, turn speed, detection range). Each enemy config
  class sets its own starting defaults in its constructor.

### Stats vs config
- **Config** (e.g. `ChargerConfig`) = behaviour: timings, ranges, damage dealt.
- **Stats** (`CombatantStats`) = survivability: Max Health, Knockback Multiplier, Knockback Deceleration, Hitstun Duration.
  Used by `Health` and `KnockbackReceiver`. The player, dummies, every enemy type and the boss each have a Stats asset.

### Auto-assign (`ConfigAutoAssign`)
You shouldn't have to drag configs into slots. Every component with a config/stats slot calls
`ConfigAutoAssign.Fill(ref config, this)` in `OnValidate` (Editor) and `Awake` (Play). If the slot is empty or Missing:

1. Exactly **one** asset of that type exists → it's used.
2. **Several** exist (e.g. many `CombatantStats`) → it picks the one whose name contains the GameObject's first word
   (before `_`, space or `(`): `Player` → `PlayerStats`, `Charger` → `ChargerStats`, `Dummy_A` → `TrainingDummyStats`.
3. No match → it leaves the slot empty and warns in the Console with the candidates.

An asset you assigned by hand is never replaced. **This only works in the Editor**; slots filled there are saved into
the scene/prefab, which is what the built game uses. If you rename things, keep the first word shared
(`Charger_02` ↔ `ChargerStats`) or assign by hand.

---

## 5. Input

Bindings live in `Assets/Settings/InputSystem_Actions.inputactions` (the project-wide actions, New Input System).
Double-click it to edit bindings. Action map **Player**:

| Action | Keyboard / Mouse | Gamepad | Used by |
|---|---|---|---|
| Move | WASD / Arrows | Left stick | `PlayerMovement` |
| Attack | Left click, J, Enter | West (X / □) | `PlayerAttack` |
| Dodge | Space | South (A / ×) | `PlayerDodge` |
| Guard | K, C | Right bumper (RB / R1) | `PlayerGuard` (held) |
| Interact | E | North (Y / ▲), shared with Skill4 | `PlayerInteractor` |
| Consumable | Left Shift, L | Right trigger (RT / R2) | `ConsumableSlot` (uses the item set in the bag, §9b) |
| Skill2 | F, Right click, ; | Left bumper | `PlayerRicochetSkill` (hold to wind up, tap on each hit) |
| Skill3 | G, I | East (B / ○) | ability slot 1 (`PlayerLoadout`, §6.14) |
| Skill4 | V, O | North (Y / ▲) | ability slot 2 |
| Aim | (the mouse cursor aims instead) | Right stick | aiming the spinning-top skills (`AimInput`) |

Gamepad layout changed 2026-11-18 (HUD revamp): slots moved from RT / LT to B / Y, guard from B to RB, the new
Consumable action took the old cone skill's empty `Skill` action (renamed, same id) and RT. Keyboard unchanged.

**Shared Y (Interact + slot 2).** While the interact prompt is up, the press interacts and the slot-2 ability does
not start; no prompt = the ability. Decided by *control*, not by the letter Y (`SharedButtonRules.InteractTakesPress`,
read in `PlayerWindUpSkill.SharedButton.cs`), so a remap that moves either one keeps the rule right. Logged as
"<Skill> press went to Interact (shared button, prompt showing)".

**Old remaps.** `ControlRemapping.BindingsVersion` (now 2). A player whose saved version is older gets their saved
*gamepad* remaps cleared once on start (keyboard remaps stay), logged "Controls: bindings version 0 -> 2, cleared N
saved gamepad remap(s)". Bump it whenever the shipped gamepad layout changes.

**Aiming on a face button:** with slots on B / Y the right thumb is on the button, so aimed skills fall back to the
left stick (`PlayerWindUpSkill.UpdateAim`: aim stick if tilted, else the move stick / facing). Pinball's Fine Aim
does the same: right stick, else left stick, plus d-pad nudges. Checked 2026-11-18; nothing needed changing.

**Controllers:** every combat action works on a gamepad (Xbox, DualSense, Steam Deck: anything the Input System
recognises as a gamepad). Aimed skills take the right stick (**Aim**, with a dead zone on the binding), falling back
to the left stick. Menus are on the pad too (Start = pause, View = bag, d-pad up = journal); only the testing tools (F1, save / load
keys, arena restart) stay keyboard-only. New inputs should always be an action here with a gamepad binding, never a direct
`Keyboard.current` / `Gamepad.current` read, so they stay rebindable.

Each player script has an optional `InputActionReference` slot. If it's empty, it finds the action by name
(`"Player/Attack"` etc.) — so renaming an action breaks that fallback. Either way it goes through
**`PlayerControls.Find`**, which hands each player their OWN buttons (co-op, below). Never read
`InputSystem.actions` directly in player code: player 2 would end up with player 1's buttons.

### Local co-op (groundwork)
- **Joining:** press **Start on a second gamepad** and player 2 drops in beside player 1 (`CoopJoin`, which creates
  itself). Player 1 can be on keyboard / mouse or on a gamepad: the pad player 1 last used never makes a new player.
  Unplugging player 2's pad drops them out. They come along through every door, appearing beside player 1.
- **Buttons:** player 1 keeps the project-wide actions and every device, minus the joined pads. Player 2 gets a copy
  of the actions limited to their pad, with player 1's remapped buttons. Player 1's mouse never aims player 2's skills.
- **Who's who:** `CombatTarget` keeps the list of players. Enemies chase the **nearest player still standing**; rooms
  start their encounter when **any** player walks in; walls fade if **any** player is behind them; the arena won't
  spawn next to **any** player; **game over** only when **every** player is down.
- **Player 1 ("Lead")** is still the one whose health, position and save carry between scenes, and the one the HUD
  shows. Player 2 arrives at full health in every room.
- **Camera:** one player, followed directly (exactly as before); two or more, it follows the group and sits between
  them. It doesn't zoom out, so players can walk apart off screen; how to keep them together is still to decide.
- **Ricochet relay (co-op): removed 2026-10-31.** It only worked in the old Live mode (planned near a chain's end,
  which the current open-ended chain doesn't have). Git history has it (`PlayerRicochetSkill.Relay.cs`,
  `RicochetRelayRules`) if a co-op ricochet move is designed later.
- **Deliberately not built yet** (waiting on design, see `Docs/plans/COOP_NOTES.md`): menus, inventory and shops per
  player (everything is shared today: one bag, one wallet), a HUD for player 2, revives, a leash, slow motion rules.
- **Tune:** `Core/Resources/CoopSettings`: the Join button, the player prefab, most players (2), and where a joining
  player appears. F1 shows who's in and on which pad.
Skill buttons are named by slot (`Skill`, `Skill2`...), not by skill, so a loadout can later decide which skill sits
on which button.

**Input buffering:** Dodge, Attack, Guard and both skills remember a press for a short time (`Input Buffer` in their
configs). Pressing slightly early — e.g. near the end of an attack, or mid-dodge — still triggers the action the moment
it's allowed. That's what makes chains like ricochet → dodge → attack → cone flow.

---

## 6. The player

The player GameObject carries: SpriteRenderer, Rigidbody2D (Dynamic, gravity 0, rotation frozen, Frictionless
material), a CircleCollider2D at the **feet**, and these scripts.

### 6.1 PlayerStateController — the referee
Only one action runs at a time. States: `Normal, Dodging, Attacking, Guarding, Charging, Ricocheting, Pinballing,
Spinning, Hitstun, Interacting, Dead`.

- An action starts with `state.Enter(PlayerState.X)` and finishes with `state.Exit(PlayerState.X)`.
  `Exit` only returns to Normal if you're *still* in that state, so a late Exit can't cancel a newer action.
- Every action subscribes to `StateChanged` and **cancels itself** if a different state takes over. That's how getting
  hit cancels an attack, or a dodge cancels a charge, without those scripts knowing about each other.
- `CanMove` is true in Normal, Guarding and Charging — `PlayerMovement` only drives velocity then — unless the
  current action sets `ActionOwnsVelocity` (the cone's recoil slide), which also resets on every state change.
- `MoveSpeedMultiplier` and `FacingLocked` are set by the current action (guard walk speed, strafing) and reset on
  every state change.
- **Invulnerability** is a set of "sources" (dodge, post-hit, ricochet). The player is invulnerable while any source is
  active. `Hurtbox` checks `IsInvulnerable` through the `IInvulnerable` interface.

**Cancels — who may interrupt whom.** Before starting, every action asks `state.CanStart(PlayerState.X)`:
- From **Normal**: always yes.
- Otherwise the referee finds the action that owns the current state (every action implements `IPlayerAction`) and
  asks it: `CanBeCancelledBy(next)`. The action being interrupted answers from its own phase and config. The referee
  itself knows nothing about any particular action.
- Hitstun, Interacting and Dead have no owner, so nothing can start during them.

**Safety nets — the player can't get locked.** Added after a playtest where the attack button stopped working.
- **The cause, found:** holding X (charging a heavy) on a DualSense, then fullscreening the Unity editor (green button).
  Losing window focus makes Unity reset the controller; the release of X got lost, so Unity's Attack button stayed
  "held": the charge hung (preview up, walking around), and after another skill cancelled it X was dead, because Unity
  thought it was still down. A mouse click un-stuck it (the mouse shares the Attack button).
- **The fix: `InputFocusGuard`** (`Core/Scripts`, installs itself, nothing to place). When the window loses or gets back
  focus, every held button is let go. When a controller drops out, is switched off or comes back, buttons it was
  holding are let go. Logged: "Input: window lost focus: let go of Attack". A heavy being charged fires when you
  leave the window, as if you let go. Buttons only (sticks and the mouse pointer re-read themselves). In the Editor,
  clicking from the Game view to another panel (Inspector, Console) counts as losing focus too.
  Test: `FocusLossTests` (GarlicGame > Run Play Mode Tests).
- **Stuck state watchdog** (`PlayerStateController`): if the player sits in an action's state (Attacking, Guarding,
  Ricocheting...) while no action is actually running it for *Stuck State Grace* (0.25 s, on the Player prefab), it frees
  them back to Normal. It logs a yellow warning, "WATCHDOG: stuck in X". F1 counts how often it happened. **If you
  ever see that warning, write down what you were doing.** It means a real bug path exists.
- **Attack out of sync** (`PlayerAttack`): if the attack thinks it's still swinging while the player is in another state,
  it resets. Yellow warning: "Attack was still ... while the player was ...".
- **Dropped presses are logged**: an attack press that couldn't start says why: "Attack press dropped: Dodging didn't
  allow an attack in time", or "no weapon in hand".
- **F1 > Player attack, "attack button"**: `on`, or `OFF` if something (a menu, a remap) switched the button off.
  "Limited to some devices" = co-op has split the controllers. If X does nothing and the console is silent, check this
  line first: the press never reached the game.

| Running now | Dodge can cut in | Attack can cut in | A skill can cut in |
|---|---|---|---|
| Attack | in recovery (`Dodge Cancels Recovery`, `Dodge Cancel After`) | no (combo chaining is the attack's own `Chain After`) | in recovery (`Skill Cancels Recovery`, `Skill Cancel After`) |
| Guard | always | no | if `Skills Cancel Guard` |
| Charged cone | while charging; in recovery after `Dodge Cancels Recovery After` | no | no |
| Ricochet | during the wind-up; in the pause after a hit; during a stumble if allowed | in the pause after a hit | in the pause after a hit |
| Pinball | during the wind-up; right after a bounce (or any time, with `Cancel Only After Bounce` off) | same | same |
| Spin | during the wind-up; any time while spinning; during the topple if allowed | any time while spinning | any time while spinning |

Each "can" above is a switch or timing in that action's config (the spinning-top skills' are under **Cancels**, plus
`Dodge Cancels Wind Up` under **Wind-up**). `PlayerStateController.IsSkill` lists which states count as skills.

### 6.2 PlayerMovement — walking
- Reads Move in `Update`, applies velocity in `FixedUpdate` using `Vector2.MoveTowards` toward
  `direction × MaxSpeed × MoveSpeedMultiplier`.
- Acceleration rate depends on the situation: **Deceleration** when no input, **Turn Acceleration** for turns of 90°+,
  otherwise **Acceleration**. It starts from the body's *actual* velocity, so walls naturally stop you.
- 8-way movement (Allow Diagonals). **Facing** is always one of 4 directions; with two keys held the most recently
  pressed one wins.
- Stands down while `!CanMove` or while being knocked back.
- `FaceInputDirection()` / `SetFacing()` let actions re-aim the player when they start.
- **Config:** `PlayerMovementConfig` — Max Speed, Acceleration, Deceleration, Turn Acceleration, Allow Diagonals,
  Input Deadzone, Axis Tie Threshold.

### 6.3 PlayerDodge
- **Timeline:** `Moving` (dash) → `Recovering` (stuck) → Idle, then `Cooldown`.
- **Direction:** held direction, else Facing.
- **Speed shape:** `Speed Curve` (AnimationCurve). The curve is scaled with `CurveUtility.SpeedScaleForDistance` so the
  dash always covers exactly `Distance`, whatever shape you draw.
- **I-frames** between `I Frame Start` and `I Frame End` (seconds after the dodge starts); sprite tints light blue.
- Can start from Normal or Guarding, from a Charge, from an attack's recovery if that attack allows it, and out of the
  spinning-top skills where their cancel switches allow (see the cancel table in §6.1).
- `Exit Speed Fraction`: if you're holding a direction at the end, you resume walking at that fraction of max speed.
- **Passing through enemies:** with `Pass Through Enemies` on, the player's body stops colliding with enemy bodies
  during the i-frames (or the whole dodge with `Pass Through Whole Dodge`) using `Physics2D.IgnoreCollision`.
  Collision is only turned back on once the player is no longer overlapping that enemy (turning it on while overlapping
  would cause a violent physics shove). Enemies opt out with `Can Be Dodged Through`; the boss always stays solid.
  The collision bookkeeping lives in its own small class, `EnemyPassThrough` (a kind of `BodyPassThrough`), which
  PlayerDodge owns and drives.
- **Config:** `PlayerDodgeConfig`.

### 6.4 Weapons: PlayerAttack, PlayerWeapons — light and heavy attacks
**Four weapons**, each an asset in `Weapons/Data/` made of move assets: a list of **light steps** (the tap combo) and a heavy:

| Weapon | Light (tap) | Heavy (hold, release) |
|---|---|---|
| **Sword** | three-hit combo: two quick swings and a finisher (`Sword_Light_1`, `_2`, `_3`) | charged **lunge**: dash through enemies, farther with charge (`Sword_Heavy`: 1 → 2.5 tiles over its 0.22 s *Active*; longer Active = slower dash). Breaks guards at full charge only |
| **Whip** | long thin crack in a line (`Whip_Light`) | charged **whirl**: hits all round you in the order the whip reaches (`Whip_Heavy`) |
| **Bow** | an **arrow** that flies until it hits (`Bow_Light`) | **piercing shot**: stand still, aim, a beam through every enemy to the wall (`Bow_Heavy`) |
| **Hammer** | slow, wide, heavy swing (`Hammer_Light`) | **ground slam**: the old cone skill's shockwave, breaks guards at full charge (`Hammer_Heavy`) |

- **One weapon in hand, no quick switching.** Weapons are **items** (`WeaponDefinition` is an `ItemDefinition`):
  owning one = it's in the bag. Change weapon in the bag: **Tab → Equip**, only while free to act. Weapons can't be
  sold or dropped, and equipping doesn't use them up.
  - `PlayerWeapons` (on the Player prefab): **Starting Weapons** go in the bag once per new game. The prefab
    keeps all four so dev gyms have everything; **PT_00's Player overrides it to none**, so a playtest run (which
    starts in PT_00) finds its weapons instead. Starting a later room from the menu still gives all four.
    **Starting Equipped** = in hand at first (Sword). **Equip Found Weapons** (on): a weapon picked up goes
    straight into your hand (once you're free to act). A "Found the Hammer!" notice shows (`PlayerUnlockNoticesView`).
  - The lead player's weapon in hand is **saved** (save v5). Saves from before v5 get the starting weapons on load.
  - Anyone can hold weapons through `IWeaponHolder` (an enemy or mirror boss later).
  - Rules (which weapon is in hand: saved → Starting Equipped → first owned): `WeaponLoadoutRules`, tested in
    `WeaponLoadoutTests`. GameLog **State**: "Weapon: Bow in hand (equipped from the bag)". F1 **Weapon** block.
- **What weapons do in the world = their Attack Tags** (one per move, set on the move asset):
  Sword `Cut`, Whip `Lash`, Bow `Pierce`, Hammer `Smash` (light and heavy alike). A switch with *Only Attacks =
  Pierce* only reacts to the bow; a `Smash`-only cracked wall (`Breakable`, §9c) only to the hammer. Tags
  name the ability, not the weapon, so a later weapon can share one.
- **Tap / hold** (`AttackInput` asset):
  - A tap is the light attack; keep tapping to combo.
  - Keep holding (`Hold For Heavy`, 0.25 s) and the heavy starts charging after the light attack. You walk slowly
    while charging (`Charge Move Speed Multiplier`; the bow's is 0, so you stand still).
  - Let go to fire. Before `Min Charge Time` it fizzles; at `Full Charge Time` it's at full power.
  - **Full charge** is announced (`PlayerAttack.ChargeFull`, logged "full charge after X s"): the body flashes once
    (`WeaponView` › `Full Charge Flash Color / Time`, dimmed by Reduce Flashing via `Full Charge Flash Reduced`) and the
    `Heavy Full Charge` slot in `PlayerSounds` plays (empty = silent).
- **Guard** (enemy shields, §8.4a): every move has `Guard Damage` (starts equal to its damage); heavies also
  `Guard Damage At Full Charge`, plus `Breaks Guard` + `Guard Break Min Charge` (on for the hammer and sword heavies at 1).
  - `Heavy Start = Hold Instead Of Light` changes this: a tap waits for the release, and a hold goes straight to the charge.
- **Light combo** (`WeaponDefinition` *Light Steps*, rules in `LightCombo`, tested in `LightComboTests`): a tap that
  chains (inside the current light's recovery after its `Chain After`, buffered by `Input Buffer`) plays the **next step**;
  a tap within *Combo Reset Time* (`AttackInput`, 0.3 s) after the light ended also continues. After the last step it
  wraps to step 1. A longer gap, a heavy, a dodge, a skill or a hit = back to step 1. Bow, Hammer and Whip have one
  step each (same as before). The sword's steps 1 and 2 are the tuned swing (10 dmg, knockback 10, freeze 0.08 s,
  lunge 0.4); step 3 is the **finisher**: 16 dmg, knockback 13, freeze 0.11 s, lunge 0.7, recovery 0.4 s (walk off
  after 0.2, chain after 0.15). GameLog **Skills**: "Sword light step 2/3 (Sword_Light_2)". F1 > Attack: current
  step and what the next tap would play; F1 > Weapon: the step list. Validate Content warns about weapons with no or
  empty steps. A heavy's recovery chains into light **step 1**, so heavies sit inside combos. Dodges and skills cancel recoveries (`... Cancels Recovery`) and
  charges (`Dodge / Skill Cancels Charge`).
- **Aim:** a mouse click aims at the cursor. Otherwise the right stick, then the movement keys, then your facing.
  A heavy follows the aim the whole time you charge.
- **Aim assist:** when a light attack starts, it bends toward the enemy you most likely meant.
  - That's the one closest to your aim line within `Assist Angle` (30°) and `Assist Range` (3.5 tiles), nearness
    breaking ties.
  - `Assist Strength` (1) is how far it bends: 1 = straight at the enemy.
  - A move can reach further than that with its own **Assist Range / Assist Angle** (on the move's asset; 0 = use
    the Attack Input numbers). The bow's light shot assists out to its full arrow range (9 tiles), so far targets get
    help too.
  - Enemies only: never switches or other world objects.
  - Heavies aren't bent unless `Assist Heavies` is on, since you aim those by their preview.
  - **Who gets it is the player's setting:** pause menu > **Aim assist: Off / Controller only / Always**. The default
    is *Controller only*, like Hades: controllers and keyboard aim, not the mouse. *Always* includes mouse and
    trackpad. It's remembered on that computer (`PlayerOptions`), not in the save file.
  - F1 shows what it did on the last attack ("bent 12° toward Charger", or why it didn't).
  - The maths is in `AimAssistRules`, tested in `AimAssistTests`.
- **Numbers live in each move asset:**
  - shared by every move: damage, knockback, freeze, timeline, cancels, energy per hit
  - added by heavies: charge times, `Charge Curve`, full-charge damage and knockback, charge walk speed
  - plus each move's own section (lunge distance, whirl radius, cone angle, beam width, arrow speed...)
  - a new weapon = a new Weapon asset made from move assets, no code
- **No lunge:** `Lunge Distance` and `Momentum Carry` are 0 on Sword / Whip / Hammer Light. The automatic forward step
  carried you into enemies' attacks. Raise them on a swing asset to bring a step back.
- **Moving while attacking** (each move asset, *Moving while attacking*):
  - **Walk Speed While Attacking:** you keep steering during the move at this fraction of walking speed, still
    facing the way you attacked. Sword 0.5, Whip 0.4, Bow 0.6, Hammer 0.25. Heavies are 0: they move you themselves
    (the lunge, the bow's recoil).
  - **Move Cancels Recovery After:** that many seconds into recovery, pushing a direction ends the move and you walk
    off. Lights 0.05–0.15 s, heavies 0.12 s. Negative = sit out the whole recovery.
  - A tap for the next combo hit, or holding for a heavy, wins over walking away.
- **Energy:** each fighter hit (not world objects) gives the move's `Energy On Hit`.
- **Seeing it:**
  - `PlayerWeaponView` flashes the area each attack covers, draws a ring that fills while you charge (orange when
    full), and shows the heavy's area at the current charge so you can aim it. `ArrowView` draws arrows.
    Colours are in the `WeaponView` asset.
  - F1: weapon in hand, move, phase, charge %.
  - GameLog **Skills**: charging, fizzled, released with power and damage.
- **Code:**
  - The player side (`Player/Scripts/`): `PlayerAttack` decides which move plays and when (+ `.Aim.cs`, input numbers
    in `AttackInputConfig`); `PlayerWeapons` holds the carried list.
  - The weapon side (`Weapons/Scripts/`, its own system): the moves (`SwingMove`, `LungeMove`, `SweepMove`,
    `ConeSlamMove`, `PierceShotMove`, `ShotMove`, `Arrow`) on a shared `AttackMove` timeline; `MoveHits` lands hits the
    same way for all of them; `Settings/` holds the settings classes (`AttackMoveSettings`, `ChargedMoveSettings`, one
    per move). A move only gets an `AttackContext` (owner, body, energy, team), so an enemy or a mirror boss could
    use the same moves.
  - A new kind of move = a settings subclass + an `AttackMove` subclass. Nothing else changes.
- **Looks:** `PlayerWeaponView` (+ `ArrowView`) draws placeholder lines: a fading outline of each area hit, the charge
  ring and heavy preview, and the **bow heavy's laser** (`PlayerWeaponView.Beam.cs`): when the beam fires it swells to
  `Beam Flare` × its hit width, holds, then snaps thin and vanishes. Tune it in the `WeaponView` asset: `Beam Color`,
  `Beam Flare` (1.5), `Beam Grow Time` (0.05 s), `Beam Hold Time` (0.1 s), `Beam Shrink Time` (0.12 s). Looks only:
  the beam's hits land the instant it fires.

### 6.4a Weapon tiers and the upgrade station (`UpgradeStation`, `Prefabs/World/UpgradeStation`)
- **Three tiers per weapon.** Each weapon asset has a **Tiers** list: per tier a *Display Name* (empty = the
  weapon's), an *Icon* (empty = the weapon's), a *Damage Multiplier* and a *Look* slot (weapon art, empty for now).
  Tier 1 = the weapon as it was (x1). Placeholders: x1 / x1.25 / x1.5, names "Sword", "Sword II", "Sword III".
- **A tier changes damage only**, on every light and heavy move of that weapon (arrows and full-charge heavies too).
  Guard damage, knockback, energy gain and the hit freeze stay as authored.
- **Tiers are shared by the group**: one sword tier for every player. The bag and HUD show the current tier's name
  and icon.
- **Cost** (one shared asset, `Weapons/Data/WeaponUpgrades`): *Material* (the item) and *Cost Per Step*:
  [0] = tier 1 -> 2 (3), [1] = 2 -> 3 (5). A short list repeats its last entry. So one weapon to tier 3 = 8 material,
  all four = 32.
- **Material** (`Items/Data/Item_UpgradeMaterial`, key item: never sold or dropped). Hand-placed with
  `Prefabs/World/Pickup_UpgradeMaterial` (4 per pickup; change *Count* per placement). Remembered once taken. The bag
  is shared, so the material is one number for everyone. (The old `Item_Material` "Common Material" is untouched: it
  is a sellable quest item used by `Quest_GatherMaterials`, the villager and Room_Social.)
- **The station**: Interact opens the **Upgrades** window (`UpgradeScreen`, in GameSystems' UIRoot, pauses the game).
  One row per owned weapon: "Sword   T1 -> T2   4/3", button *Upgrade*, *Can't afford* (dimmed) or *Max*. The text
  below shows the selected weapon's damage before -> after for the first light hit and the full-charge heavy (before
  the target's armor), the cost and how much more is needed. Not usable while enemies are fighting (like the Stove).
- **Look / sound**: `UpgradeStationView` pops the station; *Upgrade Sound* slot (empty until the team picks a clip).
- **Saved** (save **v9**): the tiers (shared) as weapon Id + tier. v8 and older saves load with every weapon at tier 1.
- **Seeing it**: GameLog **State** "Upgrade: Sword tier 1 -> 2 (Sword II, x1 -> x1.25 damage) for 3 Upgrade Material,
  29 left"; heavies log their tier-scaled damage. F1 *Weapon*: tier 2/3 (name, x multiplier) and the element.
- **Code**: `WeaponUpgradeRules` (tier, cost, can upgrade; tested in `WeaponUpgradeTests`), `GameSession.Weapons.cs`
  (tiers + the lead player's elements), `WeaponSaveRules` (save v9 in and out, tested). The tier multiplier and element
  reach the moves through `AttackContext.Bonus` (set by `PlayerAttack` as each move starts); `MoveHits` applies them,
  so an arrow keeps what it was fired with.

### 6.4b Elements (`ElementDefinition`, fire built)
- **An element is a found key item, kept forever** (`Weapons/Data/Elements/Element_Fire`). Picked up with
  `Prefabs/World/Pickup_Element` (fire by default; set *Item* per placement). The bag is shared, so the whole group
  owns it.
- **Set it on any weapon, any time, in the bag**: Weapons tab -> Confirm on a weapon -> *Element: none / Fire*
  (each press cycles none -> each owned element -> none). *Equip* sits next to it. One element per weapon; any owned
  element on any weapon, several weapons can carry the same one.
- **Per player**: each player chooses for their own weapons, so a fire bow next to a plain bow works. The lead
  player's choices are saved (v9); other players keep theirs for the session. Until the co-op bag exists, give
  player 2 an element with the debug key **F7** (cycles the weapon in hand of player 2, or the lead's when alone).
- **What it does**: while set, every hit of that weapon's moves takes the element's *Damage Type* (resistances,
  torches) and *On Hit Damage Over Time*, replacing the move's own. **Weapon moves only**: ricochet, pinball, spin and
  gather never carry an element. Same effect on every weapon; fast weapons stack the status faster (on purpose).
- **Weapon moves should be untyped.** Validate Content warns when a weapon move has its own Damage Type or status.
- **Fire**: type `Combat/Data/DamageTypes/Fire`, status `Weapons/Data/Elements/Burn_WeaponFire` (its own, not the hot
  floor's): 1 per tick every 0.5 s, 4 ticks (2 s), up to 5 stacks = at most 10 fire damage a second on top of the
  weapon. Ticks ignore armor.
- **Looks** (views only, never per-combination art): swing outlines, the bow beam and arrows take the element's colour
  (`WeaponView` asset: *Element Tint Strength* 0.65); each element hit makes a small burst whose **shape** is per element
  (fire rises; *Particle Shape*, count, speed, life, size on the element asset; x *Element Burst Amount*, fewer with
  Reduce Flashing: *Element Burst Reduced*). The HUD weapon square and the bag's weapon squares get a corner **mark**:
  the element's icon, else its letter on its colour (`SlotStyle`: *Mark Size / Anchor / Offset*). Colour comes from the
  Damage Type asset. Not built: recolouring the sauce packet by mask (only if tint alone reads badly).
- **Seeing it**: GameLog **State** "Element: Player set Fire on Bow (in hand)". F1 *Weapon*: element, what hits carry,
  how many elements are owned.
- **Balance check**: GarlicGame > **Simulate Weapon DPS** prints damage per second for every weapon, tier 1 and 3,
  plain and with each element, against `TrainingDummy` and `TrainingDummy_Armored` (armor 10), using the real
  `DamageCalculator` and DoT stacking. Perfect play on one standing target: a comparison, not a promise.
- **New element** = a Damage Type asset + a Damage Over Time asset + an `ElementDefinition` (Create > GarlicGame >
  Weapons > Element) with a different *Particle Shape* and an icon or short tag. No code. Cold, poison and shock are
  planned; shock's chain lightning will need code.
- **Code**: `ElementDefinition`, `WeaponElementRules` (owned, set, what a hit carries), `WeaponElementChoices` (one
  player's choices), `PlayerWeapons.Upgrades.cs` (tier + element of the weapon in hand), `PlayerWeaponView.Element.cs`
  (the burst), `SlotView.Mark.cs`. Tested in `WeaponElementTests`.

### 6.5 PlayerGuard — shield and perfect guard
- **Keys:** K or C on keyboard, East (B / ○) on a gamepad.
- Hold Guard (from Normal) to raise; release to lower. Walk at `Move Speed Multiplier`; `Lock Facing` makes you strafe.
- Implements **IHitInterceptor**: the player's Hurtbox asks it about every incoming hit *before* damage.

| Situation | Result |
|---|---|
| Not guarding, hit is `Unblockable`, or it comes from outside `Guard Arc` | **Hit** (normal) |
| Within `Perfect Window` seconds of raising guard | **PerfectBlocked**: 0 damage, 0 knockback, long hitstop, yellow flash, attacker stunned for `Attacker Stun On Perfect` (unless the hit is `NotParryable`) |
| Otherwise | **Blocked**: damage × `Chip Damage Fraction`, knockback × `Block Knockback Fraction`, short hitstop |

- **"From outside the arc"** is judged from the hit's `Origin` point vs your Facing. `Guard Arc` is **360** since the
  first friend playtest (holding the guard toward one side felt useless): the guard blocks from every direction, and
  the perfect guard is purely about timing. Lower it again for a directional shield.
- **Anti-mash:** re-pressing within `Perfect Rearm Time` after releasing gets no perfect window. Guard that comes back up
  automatically (still held after a dodge) is also not perfect.
- **Visual — `GuardView`** (a separate view; `PlayerGuard` only announces `Blocked` / `PerfectGuarded`): a thick arc
  in front of you covering exactly the `Guard Arc`, so you can see what's protected. Blue while raised; brighter and
  thicker during the perfect window; white flash on a block; gold, bigger flash on a perfect guard.
- **Cancels:** a dodge can always come out of a guard; a skill can if `Skills Cancel Guard` is on (it drops the guard).
- **Energy:** a perfect guard gives `Energy On Perfect Guard` skill energy (§6.8) — defense pays for skills.
- **Config:** `PlayerGuardConfig`.

### 6.6 The charged cone skill — DELETED (2026-11-17)
Retired 2026-11-05, deleted 2026-11-17 by team decision (`PlayerChargedConeSkill`, `ChargedConeSkillConfig`,
`ConeSkillView`, its sound slot). Its shockwave lives on as the hammer's heavy (`ConeSlamMove`, §6.4), which never
depended on it. The code is in git history if a charged basic attack ever wants it back. The Skill (L / Right bumper)
button is still in the input asset with nothing on it. `Sound_ConeFire` is kept as a spare clip.

### 6.7 PlayerHitReaction — getting hit
- Listens to the Hurtbox's `Hit` event. Enters **Hitstun** for the player stats' `Hitstun Duration` (cancelling
  whatever you were doing), invulnerable throughout, then `Invulnerable After Hit` extra seconds.
- Hits flagged `NoHitstun` (hazard ticks) only deal damage.
- **On Death:** `Game Over` (real rooms: locks into the Dead state, GameOverScreen shows Retry) or `Refill Health`
  (gyms: instantly back to full). Shows `Player HP x/y [State]` top-left (line 0 of the debug readout).
- `RequireComponent` means adding it pulls in Health, Hurtbox, KnockbackReceiver, HitFlash and CombatTarget.

### 6.8 Energy — what skills cost
A pool of energy that actions spend. It's a general component (`Combat/Energy.cs`), not a player script: the player
uses it for skills today, and a boss could pay for its attacks with one later. It doesn't know who owns it or what the
energy is for — the same way `Health` doesn't know what hit it.

- **Spending:** a skill checks `CanAfford(cost)` before it starts and calls `TrySpend(cost)` when it actually fires,
  so winding up, fizzling and being interrupted are free. Spending pauses regeneration for `Regen Delay` seconds, so
  chaining skills drains you instead of being topped up between casts.
- **Earning:** `Gain(amount)`. For the player: each basic-attack hit (`Energy On Hit` on each move asset) and each
  perfect guard (`Energy On Perfect Guard` in `PlayerGuardConfig`). Gains don't pause regeneration. An energy-gain
  buff (§9b Buffs) multiplies every gain (never a drain, never regen); the Energy log line says "(x1.5 buff)".
- **Regenerating:** `Regen Per Second`, always on except during that pause.
- **Where the numbers live:** the pool (`Max`, `Start Fraction`, `Regen Per Second`, `Regen Delay`) in an
  `EnergyConfig` asset — the player's is `PlayerEnergyConfig`. What things **cost** lives with whatever spends it
  (each skill config's `Energy Cost`); what **refills** it lives with whatever earns it. A boss would get its own
  `EnergyConfig` asset and put costs in its own config.
- **Not saved:** every scene starts at `Start Fraction` of `Max`.
- **No Energy component = free.** Anything that spends energy treats a missing component as "free", so an old scene
  that hasn't been given one still plays.
- **Readout:** `Energy x/y` with a bar, line 1 of the top-left debug text (`Readout`: Screen Corner / Above Head / None).
- The maths is in `EnergyPool`, a plain class with edit-mode tests (`EnergyTests`).

Current numbers: 100 max, **2/s** regen after a 1 s pause; ricochet 35, pinball 30, spin 20 (+8 per whip);
**+10 per basic hit**, +15 per perfect guard. Ricochet and pinball cooldowns are **0.5 s**.

**The loop these numbers make: fight to fill the bar, cash it in on a skill.** Before this, regen was 10/s and a basic
hit gave 4. Waiting refilled a ricochet in ~3.5 s, so the best play was to wait for it and use the basic attack only to
finish enemies off. Now 3–4 basic hits (or a perfect guard and a hit or two) earn a ricochet, and the slow regen just
tops you up between fights. Energy alone paces the skills, which is why their cooldowns are short.
- **Basic hits on world objects** (switches, gates: team World) give **no** energy, so you can't farm a switch.
- **Turn these to tune:** `Energy On Hit` (each move asset in `Weapons/Data/`), `Regen Per Second` (`PlayerEnergyConfig`), and each
  skill's `Energy Cost`. More energy per hit or cheaper skills = more skill use; more regen = less reason to attack.

**Energy shards** (heart-piece style): `Item_EnergyShard` is a key item kept in the bag. Every **Shards Per Upgrade**
(4) shards add **Energy Per Upgrade** (25) max energy, both set on the `Item_EnergyShard` asset. `EnergyShardUpgrades`
(on the Player) counts them; a new upgrade refills the bar and shows "Max energy up!". Place shards with
`Prefabs/World/Pickup_EnergyShard` (walk over to take, remembered once taken). Saved through the bag: nothing new in
the save. F1 > Energy shards: count, upgrades, progress to the next. Rules: `EnergyShardRules` (tested). The real
numbers wait for the world.

**Bosses (agreed direction, not built):** a boss that uses Energy paces its attacks with it **instead of** cooldowns —
regen = how aggressive it is, each attack's cost = how big it is. Not both systems at once.

### 6.9 The spinning-top skills — what they share (`PlayerWindUpSkill`)
The garlic spins like a top in three different ways: **ricochet** (§6.10), **pinball** (§6.11) and **spin** (§6.12).
All three are built on one base class, `PlayerWindUpSkill`, with their configs built on `WindUpSkillConfig`. So
everything up to the launch works the same way for all three, and the shared settings sit at the top of each skill's
config, under **Cost** and **Wind-up**:

0. **Unlocked?** *Unlocked When* (on each skill component, Player prefab) is a story condition asset
   (`Story/Data/Unlocks/`: `Unlock_Pinball` = flag `pinball_unlocked`, `Unlock_Spin` = flag `spin_unlocked`).
   Empty = always unlocked (ricochet). While locked the button does nothing, its HUD square shows empty (dashed) and F1 says
   "locked (needs ...)". Any condition kind works (flag, has item, quest done), and once unlocked it stays unlocked.
   Set the flag from anywhere: a dialogue's *Set Flag*, a quest outcome, a pickup's *Flag On Take*, a
   `StoryFlagTrigger`. A "New skill: Pinball (LB)" notice shows when it unlocks mid-room (not when a room loads
   with it already unlocked, so loading a save stays quiet). If it unlocks with no slot free, the notice says
   "Put it in a slot from the Bag" instead. Unlocks are checked every frame for every skill, equipped or not (before
   2026-11-16 only equipped ones were checked, so unequipped skills showed as unlocked in the Bag from the start).
   Playtest route: pinball on reaching the merchant (PT_04, Room Start: silent), spin when walking into PT_06
   (`Unlock_Spin`: Player Enters, a strip just past the entry, so the Bag notice shows). Code: `.Unlock.cs`,
   `SkillUnlockRules` (tested in `SkillUnlockTests`). GameLog **Skills**: "Pinball locked until flag pinball_unlocked
   is set", "Pinball unlocked", "Pinball pressed but locked".
1. **Press** the skill's button (buffered by `Input Buffer`, so a press mid-dodge or at the end of a swing still counts).
   It needs `Energy Cost` energy and the cooldown to be over.
2. **Hold = wind-up.** You're rooted (sliding to a stop at `Wind Up Deceleration`), time can slow down
   (`Wind Up Time Scale`, easing in over `Slow Motion Ease` along the `Slow Motion Ease Curve` — an S-curve by default,
   so it starts gently and settles softly; 1 = no slow motion), and you **aim**: started with a mouse button → the cursor
   aims; started with a key or the gamepad → the right stick aims, else the keys / left stick, and moving the mouse
   switches to the cursor (`Mouse Aim`). The mouse aims **straight at the cursor**. The stick and keys **turn** the aim
   at `Aim Turn Speed` (540°/s, real time) instead of snapping, so small stick wobbles don't swing it; lower =
   steadier, 0 = instant.
   **Fine Aim** (a switch per skill; on for the pinball only) replaces that with two layers:
   - **Base:** a wind-up started on keyboard or mouse follows the cursor from the first frame. One started on a
     gamepad follows the right stick, else the left stick. The mouse never takes over from a gamepad player.
   - **Nudges:** A / D, ← / → or d-pad left / right turn the aim a little. A tap = `Nudge Step` (1°). Held past
     `Nudge Repeat Delay` (0.25 s) it keeps turning, from `Nudge Hold Speed` (30°/s) up to `Nudge Hold Max Speed`
     (120°/s) over `Nudge Ramp Time` (0.8 s). Left = counter-clockwise, right = clockwise.
   - Moving the mouse or stick moves the base and **keeps the nudges**, so nothing snaps. Each new wind-up starts
     with no nudge. F1 shows the base and the nudge; the launch log line includes them.
   - Code: `PlayerWindUpSkill.FineAim.cs`; the nudge maths is `FineAimRules`, tested in `FineAimRulesTests`.
   Holding longer = more power, from `Min Wind Up Time` to `Full Wind Up Time` — counted in *real*
   seconds, so the slow motion doesn't stretch it. After `Max Slow Motion Time` (2.5 s) the slow motion eases away, so
   it can't be used as a pause button.
   - It eases back over `Slow Motion Release Time` (0.8 s), so you see the enemies speed back up and can react, instead
     of the world snapping to full speed. Enemies can still hit you out of a wind-up.
   - **The ricochet stretches it** (`Slow Motion Covers Preview`): its slow motion lasts at least one full rhythm preview
     of the current route plus `Slow Motion After Preview` (0.75 s), so a long route never runs out mid-preview.

   Each skill draws its own preview while you hold.
3. **Let go = launch.** Pays the energy, starts the cooldown clock once the skill ends. Let go before
   `Min Wind Up Time`, or with nothing to launch at: **fizzle**, nothing spent, no cooldown.
4. **Cancels:** a dodge can cancel the wind-up for free (`Dodge Cancels Wind Up`). Once launched, each skill has its own
   cancel switches (§6.1 table).
5. **While active** you pass through enemy bodies (like the dodge) and a ring spins around you. Each skill shows its
   status on its own line of the top-left debug text (ricochet 2, pinball 3, spin 4) and GOOD / EARLY / ... text over
   your head.

**What you see is drawn by views, not by the skills.** The skills only announce what happens (`Launched`,
`ResultShown` — the text and whether it's Perfect / Good / Early / Miss / plain —, `TimedPressCounted`, and for the
ricochet `Bounced` / `Judged`) and expose read-only values (charge, aim, planned route, next bounce, spin left...).
Four views on the Player prefab draw from those:
- `SpinningTopView` — for all three: the spinning ring, the result text over your head, the top-left status line.
- `RicochetSkillView` — route preview, approach / target rings, beat flash, burst, combo trail, combo counter, hit
  numbers (`.HitNumbers.cs`), timing meter (`.Meter.cs`).
- `PinballSkillView` — bank-shot line with its bounce rings, next-bounce ring, bounce counter.
- `SpinSkillView` — wind-up arrow, spin meter with the whip zone.

Every colour, size and on-screen duration is in **one asset: `Player/Data/SpinningTopViewConfig`**
(sections per skill). Timings that must match the game (the beat, the press windows) still come from the skill
configs. Why: a broken visual (say, a missing material) can now only break its own view — the error shows in the
Console and the skill carries on, instead of the skill's safety net ending it mid-chain.

### 6.9b Charge curves — how holding turns into power
Every hold-to-charge skill (the cone and all three spinning tops) has a **Charge Curve** section in its config. Holding
moves a straight line from 0 to 1 ("hold progress"); the curve turns that into **power**, and power is what the skill
uses (damage, range, number of ricochet hits, pinball launch speed, starting spin, guard break).
- **Default: ease-in** (power = progress²). Half the hold gives about a quarter of the power, so the end of the hold is
  where it pays off and holding to full feels worth it.
- **Shape it in the Inspector:** straight diagonal = even growth (the old behaviour, same as turning `Use Curve` off);
  bowed up = most power early; flat steps (key tangents set to *Constant*) = charge tiers like level 1 / 2 / 3.
  Keep the ends at (0, 0) and (1, 1); "full charge only" rules (guard break at 1) rely on full hold = full power.
- **See it:** the F1 overlay shows `held 0.52s = 60% -> power 36%` while winding up, and the Skills log line on
  launch / release shows the same numbers.
- Code: `Data/ChargeCurve.cs` (tested in `ImpactAndChargeTests`).

**Teams:** a skill's target is anything whose Hurtbox is on a different team from your own Hurtbox, and all button
reading happens in one place in the base class. So a garlic-like "mirror" boss could use these skills one day with an
AI pressing the buttons — that change would be made in `PlayerWindUpSkill`, not in the three skills.

### 6.10 PlayerRicochetSkill — Skill 2: ricochet
Launch at an enemy and carom from enemy to enemy like a spinning top, **on a beat**, Paper Mario Power Bounce style.
Numbers: `RicochetSkillConfig` (hover for tooltips; sections below match its headers). Wind-up as in §6.9.
Since 2026-10-31 there is one fight mode (this one). The old Live mode, the mode switch and the co-op relay are gone
(git history has them). Puzzle chains keep their own flow (see *Puzzle chains*).

**The design:** fun first, readable timing, never depends on distance. The only risk is the timing; you can't be
knocked out of a chain. Long chains are the payoff.

**Timeline**
1. **Wind-up** — hold Skill2 (slow motion). Preview is **still**, made to be read at a glance (2026-11-11: the moving
   ghost and flowing dots read as a jumble, especially in clumps):
   - **Fights:** a bold ring + arrow on the first target, then fainter rings with a fixed "2" and "3" on the next
     targets (`Fight Preview Targets` 3; 1 = first target only). Later hops are re-picked mid-chain anyway.
   - **Puzzles** (first target a switch): every target ringed and numbered, joined by straight lines in order
     (`Puzzle Route Lines`). Faint = extra hits you'd get by holding longer.
   - Look knobs in `SpinningTopViewConfig` › *Ricochet: route preview*: `First Marker Width`, `Later Marker Opacity`,
     `Show Route Numbers`, `Route Number Font Size`.
   - Still in the code, switched off: path dots, ghost, hit-number pops (`Show Path Dots` / `Show Ghost` /
     `Show Hit Numbers`), and the closing timing rings + beat flash (`Show Preview Approach Ring` / `Beat Flash`).
     With dots and ghost off the flight path isn't simulated during the wind-up at all. Wind-up power sets
   **damage**, not the number of hits.
2. **Release** — the first hit is a spin dash (`First Hit On Arrival`): short pull-back (`Launch Pull Back Time /
   Distance`), straight rush at `Launch Speed`, hit on arrival (never sooner than `First Hit Min Delay`). Nothing in
   range: fizzle ("NO TARGET").
3. **The chain** — every hit on a beat:
   - **Beat:** the first `Steady Hits` (4) on `Steady Beat` (0.5 s). Then each beat `Speed Up Per Hit` (4%) shorter,
     down to `Fastest Beat` (0.3 s).
   - **Press window:** `Window` (0.5 s in total) for the steady hits, then `Window Shrink Per Hit` (20%) narrower each
     hit, down to `Tightest Window` (0.017 s = one frame). Reaches frame perfect around hit 17.
     `Early Share` (0.6) = how much of the window sits **before** the beat: 0.5 = centred, higher = more room for early
     presses, and the same amount less after. The total never changes, so the chain gets just as tight. PERFECT stays
     centred on the beat (`Perfect Window` either side). At the 205 ms step: opens 123 ms before, closes 82 ms after
     (was 90 / 115 when the old Window Before / After were 0.22 / 0.28, a share of 0.44).
   - **Each hop:** launch back off the hit, then one parabola into the next target, landing on the beat. Never stops.
     - Launch distance = how far it came from × `Rebound Per Tile`, between `Min Rebound` and `Max Rebound`. Bigger
       launches in the same beat are faster.
     - Launch direction = the bounce off the enemy, but at least `Min Launch Angle To Target` (90°) off the line to
       the next target. Bouncing straight at it used up the hop: slow, sideways hits that felt like sliding. Now it
       swings out and hooks back in. 0 = off. Lower if close hops feel loopy, higher if they still feel soft.
       F1 counts *steered launches*; the hop's log line says "turned N° off the target line".
     - **Room off walls** (`Fight: Room Off Walls`, added 2026-11-18). The bug: a chain on one target near a wall
       pinned the garlic between the two. The launch was shortened to nothing ("launched 0.0 tiles (wall, wanted
       1.8)"), it crept along the target at 1–5 tiles/s and the chain broke. Two fixes:
       - *Blocked launch → turned, not shortened.* Directions fanned out either side, `Launch Fan Step` (15°) at a
         time up to `Launch Fan Max Turn` (90°), nearest first, leaning the way the bounce already leans. Each must
         stay `Min Launch Angle To Target` off the target. Takes the first with full length whose curve back isn't
         straightened by a wall; none: the one with the most room. `Launch Fan Max Turn` 0 = old behaviour (wall
         shortens it). Log: "turned N° off a wall"; F1: *launches turned off walls*.
       - *Touch side with no room → moved round the target.* If the spot the hop lands on has less than
         `Min Room Behind Touch` (1.0 tiles) of free space outward for the next launch, the touch side is turned
         round the target (same fan step / max turn, toward where you come from first). Sides touched more than
         `Bend Max Arrival Angle` off-centre are skipped. None roomy: lands where it would have. 0 = off.
         Log: "touch moved N° round the target (no room behind)"; F1: *touch sides skipped*.
       - All three numbers are placeholders. Compare `Min Room Behind Touch` 1.0 vs 0 in one playtest. The preview
         path follows the same rules. F1 also counts *stopped at a wall* (trips that hit a wall this chain).
       - Code: `RicochetTripMotion.Walls.cs`; picking rules `RicochetFlowRules.LaunchFan / PickLaunch / TouchSideFan`.
     - **Keeping arcs off bodies** (`Fight: Keep Arcs Off Bodies`): if a hop's curve would cross an enemy body, it is
       pushed sideways (`Body Bend Step` tiles at a time, up to `Body Bend Steps` per side) until it clears bodies and
       walls and still hits the target within `Bend Max Arrival Angle`. No clean bend: it flies straight through,
       which is safe (collision is off and you're invulnerable mid-chain). `Body Clearance` = how much of the garlic
       must clear (0.7; 0 = off). F1: *arcs bent around bodies* / *through bodies*; log: "bent N tiles around a body".
     - Parabola = a constant pull: fast off the hit, slower through the turn, fast into the next.
     - Why "came from", not arrival speed: speed fed on itself and snowballed. Keep `Rebound Per Tile` under 1.
   - **Enemy knockback** = hit speed × `Knockback Transfer`, between `Min Knockback` (6, so no hit is a tap) and
     `Max Knockback`, then the enemy's own weight (the
     **Knockback Multiplier** on its stats). Light enemies fly, heavy ones budge, the boss doesn't move. The next arc
     follows a sliding target.
   - **Energy:** each bounce costs `Energy Per Hit` (8). Can't pay = that hit is the last (big finish, no miss).
     Paying also keeps regen paused mid-chain. The launch still costs `Energy Cost`.
4. **End** — a miss (`Miss Ends Cleanly`: just pops you off), empty energy, no targets left, or `Max Hits` (30). You
   pop off at `Exit Speed` with control straight back. Then `Cooldown`.

**Timed press (fights)** — press on each hit (`Require Timed Press`). Ricochet button or attack button (`Attack Button Counts`;
the attack button is borrowed during the chain and for `Attack Button Grace After` after it).

| Press | Result | Text |
|---|---|---|
| within the window (a press during a hit's freeze counts as on the beat) | carries on | PERFECT (within `Perfect Window`) / GOOD |
| before the window, a retry left | shown + sound, **beat stays open**: press again (`Early Retries`, 1 per beat) | EARLY |
| before the window, no retries left | ignored + `Early Press Lockout` (ring grey). `Early Press Fails` on: a miss | EARLY |
| too late / none | miss | MISS (a press just after: "TOO LATE +Xms") |

- **Early Retries** (1): why — in the 2026-11-17 playtest every chain that ended on a miss ended the same way: a press
  7–25 ms before the window opened, then the lockout ate the rest of the window. Now the first early press on a beat
  only shows EARLY; the second one locks out as before. 0 = the old rule. Retries reset every beat.

- **PERFECT** powers up the next hit (`Perfect Damage Bonus`, +25%) and refunds energy (`Energy On Perfect`, 8 = that
  bounce is free; above `Energy Per Hit` a chain earns energy). Extra freeze on a perfect: `Perfect Freeze` (0.03 s).
- **Hit freeze** `Hit Freeze` (0.05 s): kept small, since a press during it counts as on the beat. `Final Hitstop` on the
  last hit.
- **Frame perfect note:** `Chain Time Scale` (0.75) stretches windows in real time.
- **Game time vs real time:** every ms in the Timing log is **game time** (`Time.time`), measured from the scheduled
  beat. At 0.75 speed, real = game ÷ 0.75 (a 55 ms early press = about 73 ms of real time). Freezes stop game time, so
  a press during a hit's freeze reads 0 ms; the freezes still add real time between beats.
- **Cue timing log** (`RicochetSkillView.CueTiming.cs`, Timing category): one "Ricochet cue, hit N" line per fight
  hit: how long before the hit the ring turned green, turned gold, landed, when the feet touched, and when the beat
  sound peaks (output buffer + loudest sample in the clip). Play-mode test `RicochetCueTimingTests` prints averages
  (`[CueTiming]`). Measured 2026-11-17: gold appears ~44 ms (game) before the hit, the ring lands ~12 ms before
  (hits land on the first physics step after the beat), feet touch ~18 ms before, beat sound peaks ~180 ms after.
- **Cancels:** right after a hit, before pressing: dodge / attack / skills (`… Cancels Bounce`).
- **Missing** with `Miss Ends Cleanly` off: `Miss Damage` + stumble (`Stumble Time / Speed`).

**Targets** — first target: nearest the cursor, or in the aim cone (`Aim Cone Angle`, `Forward Bias`) within
`First Target Range`. Then the nearest unhit target within `Hop Range`, leaning straight on. Revisits when all are hit
(`Allow Revisits`); a lone target gets hit again (`Bounce Back Off Lone Target`). Line of sight required. The chain
stays on the first target's team. Route enemies are held (`Pin Route Enemies`: no walking or attacking, knockback
still slides them). The preview plans `Preview Hits` (6) hops. Invulnerable during the chain.

**Walls and collision** — `No Collision During Chain` (on): the body touches nothing while flying; triggers still work.
Every physics step stops at walls (`MoveAroundWalls`, logged "stopped at a wall"). If that costs the hit, the chain
re-aims ("MISSED CONTACT"). `Contact Distance` (0.75) = how close counts as touching.
**Corners:** a target can be in sight while your body (about a tile wide) still clips a wall corner on the way.
A graze slides you round the corner instead of stopping you. *Corner Slip* (0.3 tiles) is how much of your body may
overlap the corner and still slide; more = slips past bigger corners, 0 = walls always stop. Hitting a wall head-on
still stops you. The slide keeps your speed and never moves the beat, so timing is unchanged. Logged "slipped past a
corner"; F1 counts "corner slips" this chain.

**Puzzle chains** (first target a switch): rhythm segment, then quick replay (`PlayerRicochetSkill.Replay.cs`).
1. **Segment** — time nearly frozen (`Rhythm Time Scale` 0.05), you stay put. First beat after `Rhythm Lead In`, then
   `Puzzle Beat` getting `Puzzle Speed Up` shorter, down to `Puzzle Fastest Beat`. Press on each switch's beat; a
   missed beat ends the segment. Hits = wind-up (`Puzzle Hits Min / Max`).
   **Hit or miss, no PERFECT** (text "HIT"): switches don't care about damage, so there's nothing to grade. Own windows
   in *Puzzle: Press Windows*: `Puzzle Window Before / After` (0.22 / 0.28 real s), `Puzzle Early Press Lockout`.
   Tuning fight windows never changes puzzles. Puzzles always need presses (`Require Timed Press` is fights only).
2. **Replay** — real time; dashes switch to switch at `Quick Replay Speed`, hitting on arrival (`Quick Replay Min Gap`,
   `Puzzle Replay Freeze`), only as far as you got. Camera holds on the puzzle (`RicochetCamera`, *Puzzle Replay*).
3. **End** — all landed: normal exit. Missed: stumble (no self-damage).
Reach: `Puzzle First Target Range` (8), `Puzzle Hop Range` (7).

**Config layout** — `RicochetSkillConfig` headers starting *Fight:* only affect fight chains, *Puzzle:* only puzzle
chains; the rest (Timed Press buttons, Hits, Missing, Targeting, Slow Motion, Ending) are shared.

**See it** — F1: beat, window width and % with ms before / after, early retries left, "steady 2/4" / "speeding up",
hits-at speed, live speed, collision off, press state, PERFECT bonus. Logs (Skills / Timing): every hop (came from,
launch, length, hit speed), knockback, beat window ("opens X ms before, closes Y ms after"), press verdict with ms
offset and the window (plus "retry 1/1 used" / "no retries left, locked out"), out of energy, wall stops, corner slips,
cue timing per hit. Timing meter (F2, `Show Timing Meter`): windows to
scale, visibly narrowing; a tick per press; average offset — if it sits to one side, widen that side of the window.

**Visuals** (`RicochetSkillView`, look in `SpinningTopViewConfig`): target ring + closing approach ring landing on the
beat (green = press now, gold = PERFECT, grey = locked out), beat flash, press burst, combo trail, counter. Still
route preview in the wind-up (rings, arrow, order numbers). Bullet-time afterimages + screen effect
(`RicochetBulletTimeView`, `RicochetBulletTime` asset). Camera (`RicochetCameraView`, `RicochetCamera` asset): wind-up
zoom + lean, chain framing, punch + shake per hit.

**Hooks** — `ComboCount`, events `Bounced`, `Judged`, `TimedPressCounted`, `RhythmBeat`.

**Against the current enemies** — Shield: front hits are blocked but still bounce and wear its guard by `Guard Damage`
(10); full wind-up breaks the guard outright (§8.4).
Exploder: a hit lights its fuse. Boss: immune while adds live; its base blocks line of sight.

**Code map**

| Piece | Owns | Look here when… |
|---|---|---|
| `PlayerRicochetSkill` (+ `.Flow`, `.Trip`, `.Timing`, `.Targeting`, `.Replay`, `.Prediction`, `.PathPrediction`, `.Pinning`, `.ViewData`) | the chain: route, beat, windows, energy, hits, presses, misses, puzzles | wrong target, hit not landing, press judged wrong |
| `RicochetTripMotion` (+ `IRicochetTripWorld`) | one hop: rush, launch, parabola | the top moves oddly |
| `RicochetFlowRules` | beat, windows, launch, parabola, knockback maths | numbers wrong everywhere |
| `RicochetRules` | target picks, press judging, puzzle rhythm, carom | picks / judging wrong |
| `RicochetRhythmSegment` (+ `RhythmSegmentJudge`) | the puzzle segment | segment timing |
| `RicochetSkillView` (+ `.Rhythm`, `.Path`, `.Segment`, `.HitNumbers`, `.Meter`) | everything you see | visuals |
| `RicochetCameraView` | the camera | camera feel |
| `RicochetFocusView` | bullet-time focus (screen effects, see Options / CRT in §12) | chain look |

**Tried and removed (2026-11-16): a shader approach ring** with the press window drawn as bands. Timing read fine
without it and the look was too big, covered the enemy and felt unpolished. Lesson: overlays on characters wait for
real art (a drawn marker), not shaders.

Tests: `RicochetRulesTests`, `RicochetFlowRulesTests`, `RicochetTripMotionTests` (fake room), `RhythmSegmentJudgeTests`,
`RicochetRhythmSegmentTests`.

### 6.11 PlayerPinballSkill — pinball (an ability slot, §6.14)
Launch yourself like a pinball: fly in a straight line and bounce off **walls and enemies** at real angles (angle in =
angle out), slowing down a little with every bounce and over time, until you're too slow and land. Every enemy you
bounce off takes a hit. **The single-target tool:** bank off the walls back into the same enemy (the boss) again and
again. Numbers: `PinballSkillConfig`. Wind-up as in §6.9.

**Timeline**
1. **Wind-up** — hold Skill3 (light slow motion by default) and aim with **Fine Aim** (§6.9): cursor or stick for the
   rough direction, A / D, ← / → or d-pad for small corrections. The line shows the **bank shot**: straight lines
   bouncing off whatever is in the way right now, with a small ring at each bounce (`Preview Bounces`,
   `Preview Length`). Enemies move, so it's a guide, not a promise. Holding longer = faster launch
   (`Launch Speed Min` → `Launch Speed Max`) and more damage.
2. **Release** — you fly. You never fizzle for lack of a target: it's a directional launch.
3. **Flying** — you lose `Friction` speed per second; each bounce keeps `Wall Bounce Keep` / `Enemy Bounce Keep` of your
   speed. Enemies you bounce off take `Damage Min`→`Damage Max` (by wind-up), scaled by how fast you were going
   (`Speed Scales Damage`), and get knocked away from you (`Knockback`, low by default so a target stays put for bank
   shots). The same enemy can't be bounced off twice within `Same Target Rehit Delay`.
4. **Landing** — below `Stop Speed` (or after `Max Duration` / `Max Bounces`) you land, keeping up to `Exit Speed` of
   momentum, and get control straight back.

**Flipper (timed press)** — press Skill3 again right as you bounce (`Use Flipper`):

| You press... | Result | Text |
|---|---|---|
| up to `Window Before` seconds before a bounce | that bounce is **flipped** | FLIP |
| up to `Window After` seconds after a bounce | that bounce is flipped late | FLIP |
| long before the next bounce (`Early Press Fails`) | no flip on that bounce | EARLY |

A **flipped** bounce speeds you up (`Flip Speed Boost`, capped at `Max Speed`) instead of slowing you down, and **bends
toward where you're aiming** (the cursor, or the held direction) by up to `Flip Aim Angle` — that's how you aim bank
shots mid-flight. A flip never bends you back into the surface you bounced off. A small ring marks the spot you're about
to bounce off: white, **green while a press would flip it**, red if you've ruined that bounce.

**Cancels** — dodge / attack / skills can take over (`... Cancels Flight`), by default only right after a bounce like
the ricochet (`Cancel Only After Bounce`; off = any time). **Invulnerable** while flying (`Invulnerable During Flight`).

**How it moves (for programmers)** — each physics step it looks ahead with a circle the size of the feet collider
(`CastAhead`). If it would touch something during that step, it moves to the contact point and reflects there itself,
so the physics engine never collides with what it bounces off. Walls are anything solid; enemies are anything with a
Hurtbox on the other team (so a future puzzle bumper with a Hurtbox is bounceable for free).

**Code map** — `PlayerPinballSkill` (drawn by `PinballSkillView`); `PinballRules` (bending flips, speed after a bounce, and `FlipperTiming`, with
edit-mode tests in `PinballRulesTests`).

### 6.12 PlayerSpinSkill — spin (an ability slot, §6.14)
Launch into a spin and **steer it**: you're a top skating around. Anything you touch takes a hit and gets knocked away,
and you rebound off enemies and walls. The spin runs down over time, and your speed and damage go down with it; at zero
you topple for a moment. Numbers: `SpinSkillConfig`. Wind-up as in §6.9 — **no slow motion by default** (nothing to plan).

**Timeline**
1. **Wind-up** — hold Skill4 and aim; an arrow shows the launch direction, longer as you wind up. Holding longer =
   more starting spin (`Spin At Min Wind Up` → full).
2. **Spinning** — the movement keys / stick steer. You head for the held direction at a speed that follows the spin
   (`Speed At No Spin` → `Speed At Full Spin`), but you can only turn as fast as `Steering` allows — low = icy and
   drifty. Nothing held: you keep rolling the way you're going. Walls bounce you off (`Wall Bounce Keep`).
3. **Contact** — anything within `Hit Reach` of your body takes a hit (`Damage At No Spin` → `Damage At Full Spin`), at
   most once per `Rehit Interval` each, and is knocked away (`Knockback`). You rebound off it (`Rebound Keep`), and each
   hit costs a little spin (`Spin Lost Per Hit`).
4. **Running down** — the spin drops by `Spin Decay Per Second`. At zero you **topple**: you can't act for
   `Topple Time` while sliding to a stop (`Topple Deceleration`), then control comes back. Then `Cooldown`.

**Whip (timed press)** — press Skill4 again once the spin has run down **into the zone** (`Whip Zone`, the white mark on
the meter over your head; the meter turns green while a whip would work) to whip it back up by `Whip Boost` — "WHIP".
Each whip costs `Whip Energy Cost`. Pressing above the zone costs `Early Whip Penalty` spin — "EARLY" (stops mashing).
`Use Whip` off = the spin just runs down.

**Not invulnerable by default** (`Invulnerable While Spinning`): it's a mode you stay in, not a dodge, so getting hit
knocks you out of it. **Cancels:** dodge / attack / skills can cut out at any time while spinning (`... Cancels Spin`);
`Dodge Cancels Topple` for the topple.

**Drilling** (`PlayerSpinSkill.Drilling.cs`, the spin's niche): spinning into **soft ground** (§9c) digs a round
tunnel instead of bouncing off. Each physics step a hole a little wider than you (`Drill Padding`, 0.1 tiles) is
carved where you are and just ahead (`Drill Lead`, 1.5 steps), and your body passes through soft ground meanwhile, so
a half-dug edge can't snag you. While digging you're slower (`Drill Speed Multiplier`, 0.85) and can lose extra spin
(`Drill Spin Cost Per Second`, 0 = free). `Can Drill` off = soft ground is just a wall to the spin. The Skills log
says when drilling starts and how many cells it dug; F1 shows DRILLING on the speed line.

**Code map** — `PlayerSpinSkill` (drawn by `SpinSkillView`); `.Drilling.cs`; `SoftGroundPassThrough`; `SpinRules` (the whip zone and boost, values that follow the spin; edit-mode tests in
`SpinRulesTests`).

### 6.13 PlayerGatherSkill — gather (an ability slot)
The first "set-up" ability (2026-11-11): gather a group, then ricochet it. Not a spinning top, but it shares their
hold / aim / release, energy, cooldown and unlock (`PlayerWindUpSkill`). Numbers: `GatherSkillConfig`.

1. **Aim** — hold the button. Gentle slow motion (`Wind Up Time Scale` 0.5). A line and two rings show where it will
   land and how far it reaches. Cursor = that spot (up to `Throw Range`, 6); stick / keys = full range along the aim.
   A tap throws straight away (`Min Wind Up Time` 0).
2. **Throw** — costs `Energy Cost` (25). The vortex flies at `Throw Speed` (16); a wall stops it early. You're planted
   for `Throw Recovery` (0.15 s; a dodge cuts it). Then `Cooldown` (4 s).
3. **Vortex** — opens for `Duration` (1.2 s). Every enemy within `Pull Radius` (3.5) with no wall in between
   (`Require Line Of Sight`) is dragged toward the centre at `Pull Speed` (8) × its weight, stopping at `Core Radius`
   (0.6). Heavy enemies come slower; weight 0 (the boss) never moves. Caught enemies are stunned while pulled, which
   also cancels their attack, and stay stunned for `Stagger` (0.8 s) after it closes. No damage.
- **Rule exception:** enemies are never pushed or pulled by weapons; Gather is the one ability allowed to.
- **Seeing it:** `GatherSkillView` draws the aim line + landing / reach rings, then the vortex (reach ring tightening,
  core ring, swirl). Colours on the view component (Player prefab). Log: "thrown", "opened", "caught X", "closed: N
  caught". F1: aim point, vortex phase, caught count.
- **Unlock:** `Unlocked When` on the component is empty (always on) for now; set a story flag when it's placed in
  the world.

**Code map** — `PlayerGatherSkill`, `GatherVortex` (the thrown vortex: gameplay only), `GatherRules` (throw spot, pull
velocity; tests in `GatherRulesTests`), `GatherSkillView`.

**What to tune first:** `Pull Speed` and `Duration` (how hard / long it drags), `Stagger` (how long the clump stays
for your ricochet), `Pull Radius` (how much it grabs), `Energy Cost` / `Cooldown` (how often).

### 6.14 PlayerLoadout — ability slots
Ricochet is the core move: always equipped, on its own button. Every other ability goes in one of **two slots**
(team decision 2026-11-11), and uses that slot's button:

| Slot | Keys | Gamepad | Starts with |
|---|---|---|---|
| 1 | G, I | B / ○ | Gather |
| 2 | V, O | Y / ▲ (shared with Interact, §5) | Pinball |

- **What can be slotted:** any skill component with an **Ability** set (an `AbilityDefinition` asset in
  `Player/Data/Abilities`: Gather, Pinball, Spin) whose unlock is met. Skills without one (ricochet) keep their own
  button. A slotted ability that's still locked just does nothing.
- **Changing it:** open the Bag, Abilities tab. Confirm on one opens "Press the button for <ability>": press a
  slot's button (or click its square). Shortcut: on a highlighted ability, a slot button that isn't a menu button
  binds straight away (Y on a pad; G / V on the keyboard; B is Back in menus, so slot 1 on a pad goes through
  Confirm). An ability already in the other slot swaps. (`LoadoutRules`, tests in `LoadoutRulesTests`; bag §12.3.)
- **Unequipped skills sleep:** no button, no HUD square, status "not equipped (bag)" in the readout.
- **Saved:** the lead player's slots (save version 6, `LoadoutAbilityIds`). Old saves and new games use the
  `Starting Slots` on the Player prefab's `PlayerLoadout`. Other co-op players start from the starting slots each room.
- **Seeing it:** F1 › Loadout (each slot, its button); log "Loadout: …" at start and on every change.
- **Adding an ability later:** make an `AbilityDefinition` asset, set it on the new skill component's *Ability* field.
  It appears in the bag once unlocked. Slot buttons: `Player/Skill3` / `Player/Skill4` in the input asset.

---

## 7. The combat core (how a hit works)

### 7.1 HitInfo — what an attack sends
A small struct created for each hit:

| Field | Meaning |
|---|---|
| `Damage` | HP to remove (before guards reduce it) |
| `KnockbackDirection`, `KnockbackSpeed` | Shove direction (unit vector) and speed in tiles/sec (before resistance) |
| `AttackerTeam` | `Player` or `Enemy` |
| `Source` | The attacker GameObject. A Hurtbox never takes hits from its own Source. Perfect guards stun the Source. |
| `Origin` | World point the hit comes from — guards use it for front/back. For projectiles it's the impact point. |
| `Unblockable` | Guards can't block it at all (hazard ticks, meteors, crusher) |
| `NotParryable` | Can be blocked, but a perfect guard doesn't stun the Source (projectiles, strikes) |
| `NoHitstun` | Damage only: no stun, no post-hit invulnerability (damage-over-time) |
| `HitsAllies` | Friendly fire: also hits the attacker's own team (Charger, hazards, meteors) |
| `BreaksGuard` | Breaks an enemy guard outright: empties its guard meter at once, whatever its size, and lands in full (hammer heavy, sword heavy at full charge, full wind-up ricochet) |
| `GuardDamage` | How much guard a blocked hit wears off an enemy (§8.4a). Empty = same as `Damage`. Weapons and ricochet set it from their own `Guard Damage` field |
| `Tag` | Which attack this is: an **Attack Tag** asset (skills: `Ricochet`, `Pinball`, `Spin`; weapons: `Cut`, `Lash`, `Pierce`, `Smash`) from the attack's config. Combat ignores it; world objects use it ("only a pinball flips this", §9c). Enemy attacks have none. |
| `Heavy` | A charged heavy weapon move (set by `MoveHits`). Combat ignores it; a push block slides instead of stepping. |

Teams: `Player`, `Enemy`, and **`World`** for switches and other world objects. World objects are hit by both sides
and never attack anyone.

All flags default to `false`, so a plain `new HitInfo { Damage = ..., ... }` is a normal hit.

### 7.2 Hurtbox — the one gate
`HitOutcome TryReceiveHit(HitInfo hit)`:

1. **Ignored** if: the hit's Source is this object; same team and not `HitsAllies`; invulnerable (`IInvulnerable`
   found on this object or a parent); or already dead.
2. **Interceptor:** if an `IHitInterceptor` is on this object or a parent (player guard, Shield enemy, boss immunity), it
   decides **Hit / Blocked / PerfectBlocked** and may reduce the hit.
3. **Hit:** `Health.ApplyDamage`, then fire `Hit`.
   **Blocked:** apply any remaining chip damage, fire `Blocked(hit, perfect: false)`.
   **PerfectBlocked:** fire `Blocked(hit, perfect: true)`.
4. Returns the outcome to the attacker (so it can e.g. request hitstop only on real hits, or stop a Charger on a perfect).

A Hurtbox marked on the player (anything with `CombatTarget`) is forced to the **Player** team.
**Shape Collider:** the collider skills measure against (ricochet touch points, edge distances). Empty = the first
collider on the object; set it when there are several (the Boss: its solid floor base, not the tall trigger box).
**Attackers find Hurtboxes** by running an overlap query and calling `GetComponentInParent<Hurtbox>()` on each
collider found. There are no custom physics layers yet; the Hurtbox/team checks do the filtering.

### 7.3 Health
`Current`, `Max` (from `CombatantStats.MaxHealth`), `IsDead`, `ApplyDamage`, `RestoreFull`.
Events: `Damaged(amount, hit)` and `Died`.
Final damage = `DamageCalculator`, in this order: guards (Hurtbox) → **buffs** (attacker's damage dealt x target's
damage taken, §9b Buffs) → resistance by damage type → armor → whole numbers + minimum. The Health log line shows
"buffs x1.25" when a buff changed a hit.

### 7.4 KnockbackReceiver
- On **Hit**: shove (speed × stats `Knockback Multiplier` × hit size), slide to a stop at `Knockback Deceleration`, and
  stun for `Hitstun Duration` × hit size (unless `NoHitstun`). Hit size = ImpactSettings' Knockback and Hitstun scales
  (§7.5). The player's own hitstun (`PlayerHitReaction`) uses the same Hitstun scale. Both write Hits log lines:
  `Charger knockback 8 × weight 0.6 × hit size 1.22 = 5.9 tiles/s`.
  The target's `Knockback Multiplier` is its **weight** (hand-tuned: Shield 0.3, Swarmer 1.5), so knockback does not
  also scale by body size — that would count weight twice.
- On **Blocked** (not perfect): shove only.
- `Push(velocity)` / `Stun(seconds)` for effects without a hit (wall-crash recoil, being perfect-guarded, guard break).
- **Stun immunity (anti stun-lock):** after a stun ends, further hits still damage and shove but cannot stun again for
  `Stun Immunity After Stun` seconds (CombatantStats). Without it, any attack faster than its own hitstun locks an
  enemy down forever. Earned stuns - perfect guard, guard break, wall crash - ignore the window and always land.
- Exposes `IsKnockedBack` / `IsStunned`. It doesn't stop anyone acting by itself — `PlayerMovement` and `EnemyBase`
  check these and hold off.
- Reads the body's actual velocity each step, so walls end the slide instead of it pushing into them.

### 7.5 HitStop
The **only** thing that sets `Time.timeScale`, so freeze-frames, pausing and slow motion can never fight over it.
Creates its own hidden runner object on first use.
- `HitStop.Request(seconds)` — freeze-frame: `Time.timeScale = 0` for that long in real time. Overlapping requests
  extend to the latest end time.
- `HitStop.RequestExtra(seconds)` — extra freeze **on top of** this frame's freeze (kills: the enemy dies before the
  hit's own freeze is asked for). Several in one frame: the longest. Added at the start of the next frame.
  `HitStop.FreezeTimeLeft` = real seconds left of the running freeze.
- `HitStop.RequestForHit(normalSeconds, damage)` — the freeze for anything that **deals damage**. Each attack's own
  `Hitstop` number is its freeze for a normal-size hit; this stretches or shrinks it by **hit size**:
  `multiplier = √(damage ÷ Reference Damage)`, kept between that scale's `Smallest` and `Biggest Multiplier`.
  Twice the damage ≈ 1.4× the freeze (the square root keeps big hits weighty without turning into a slideshow).
  Settings: the asset `Core/Resources/ImpactSettings` has three scales, each with
  its own `Scale By Damage` switch and limits:
  - **Feedback** (×0.6 – ×2): freeze-frame, camera shake, and the number / speed / size of hit sparks (`CombatFeedback`)
  - **Knockback** (×0.75 – ×1.5): how far the target flies (§7.4)
  - **Hitstun** (×0.75 – ×1.5): how long the target staggers (§7.4, and the player's hitstun)
  "Hit size" is the attack's own
  damage before armor, so a big smash into an armored boss still feels big. Every scaled freeze writes a Hits log line:
  `freeze 0.060s × 1.41 = 0.085s (hit 20 vs reference 10)`.
  Fixed beats still use plain `Request`: blocks, perfect guards, the pinball wall bounce, the boss "immune" clang, and
  the **ricochet** (its freezes are part of its rhythm and already ramp per bounce).
- `HitStop.SetPaused(bool)` — the pause menu and Game Over screen. Wins over everything.
- `HitStop.RequestSlowMotion(scale, realSeconds)` — timed slow motion (death, victory).
- `HitStop.HoldSlowMotion(owner, scale)` / `ReleaseSlowMotion(owner)` — slow motion that lasts until the owner lets go
  (the ricochet wind-up). Call Hold again to change the scale. With several slow-downs at once, the slowest wins.
- **Debug game speed:** `[` / `]` change the whole game's speed, `\` resets it (shown on screen when not 1).

### 7.5a Kill and room-cleared feedback (`CombatFeedback`, numbers in `Combat/Data/CombatFeedbackConfig`)
- **Every hit:** sparks, shake and body shudder sized by hit size (as before). On a kill: *Shake On Kill* (0.25 tiles)
  and *Sparks On Kill* (24).
- **An enemy dies:** *Kill Freeze* (0.06 s) on top of the hit's own freeze, and a camera punch-in *Kill Punch* (3 %)
  over *Kill Punch Time* (0.18 s). Not for a player's death (Game Over has its own beat), and not while the killer
  keeps its own beat: a ricochet chain (`IKeepsOwnBeat`), so its rhythm stays even.
- **A room fight's last enemy goes down** (`RoomEncounter.AnyLastEnemyDown`, same frame as the kill, after splitter
  halves have joined): *Cleared Freeze* (0.15 s) instead of the kill freeze, then slow motion at *Cleared Slow Scale*
  (35 %) for *Cleared Slow Seconds* (0.5 s, counted after the freezes), and a bigger punch *Cleared Punch* (6 %) over
  *Cleared Punch Time* (0.35 s). Boss adds and arena waves aren't room members, so they never trigger it.
- **Accessibility:** shakes follow the Screen Shake option, punches the Camera Motion option (both scale the tuned
  numbers). Freezes and slow motion are timing, so no option changes them; nothing here flashes.
- **Seeing it:** GameLog **Feel**: "Kill (Charger): extra freeze 0.06s, punch 0.03 over 0.18s", "Room cleared
  (Encounter): freeze 0.15s, slow motion x0.35 for 0.5s, punch 0.06", "Shake (kill): 0.25 tiles, 0.18s",
  "Ricochet freeze (perfect): 0.09s". **World**: "Encounter: last enemy down (24 total)".
- **Ricochet escalation** (fight chains only; puzzles stay calm): each hit's freeze grows by *Freeze Escalation Per
  Hit* (10 %, `RicochetSkillConfig`, capped at *Freeze Escalation Max* 2x *Hit Freeze*); the camera punch and shake
  grow by *Escalation Per Hit* (12 %, `RicochetCameraConfig`, cap *Escalation Max* 2x). Rule: `RicochetEscalation`
  (tested). **Chain broken by a miss:** a closing beat: *Miss Freeze* (0.08 s), a sideways shake *Miss Shake* (0.14
  tiles) and the *Ricochet Chain Broken* sound slot (`PlayerSounds`, empty). Kill freezes stay off during a chain
  (its own freezes already grow).

### 7.5b HitScan — finding what an attack hits
Every attack needs the same three steps: ask physics which colliders are inside a shape, find the `Hurtbox` on each,
and drop duplicates. `HitScan.Box(...)` / `HitScan.Circle(...)` do exactly that and fill a list of Hurtboxes you pass in.

```csharp
HitScan.Circle(center, radius, hurtboxes);          // your list, cleared and refilled
foreach (Hurtbox hurtbox in hurtboxes) { ... hurtbox.TryReceiveHit(hit) ... }
```

It only *finds* things — whether a hit lands (teams, guards, invulnerability) stays the Hurtbox's job. Every attacker
in the game (player swing and cone, Charger, Shield bash, Swarmer lunge, dummy slam, projectiles, hazards, strikes)
goes through it, so there's one place to change if we ever add physics layers.

### 7.5c TransientEffect — things attacks leave behind
Projectiles, hazard zones and telegraphed strikes are created in code (no prefab), clean themselves up when finished,
and **deliberately outlive their owner** — a thrown rock still lands if the thrower dies mid-flight.

They all inherit `TransientEffect`, which keeps a list of everything currently in the world:
- `TransientEffect.DestroyAll()` — used by the arena when the fight restarts.
- `TransientEffect.DestroyAllFrom(owner)` — used when the boss dies or is switched off.

Without this, a meteor from a previous attempt could land on the next one. Any new effect type gets that cleanup for
free by inheriting from it.

### 7.5e Sound (SoundEffect assets, SoundPlayer, sound views)
**Swapping a sound never needs code:** every sound is a **`SoundEffect`** asset
(`Player/Audio/Sound_*`, `Combat/Audio/Sound_*`). Drag your own audio files into its **Clips** list and everything that plays
it uses them. Several clips = one picked at random each time (never the same twice in a row); `Volume`, a little random
`Volume Variation` and a `Pitch Range` keep repeats from sounding identical; `Min Interval` stops five identical sounds
stacking when one blast hits five enemies. Make new ones with Assets > Create > GarlicGame > Sound Effect.

**Which sound plays when** is two lists of named slots (an empty slot = silent):
- `Combat/Data/CombatSounds` → **`CombatSoundsView`** (on the GameSystems camera): enemy hit, player hurt,
  block, perfect guard, guard break (empty until a sound is picked), death, explosion — for anything, anywhere.
- `Player/Data/PlayerSounds` → **`PlayerSoundsView`** (on the Player prefab): swing (every combo swing),
  dodge, guard up (empty by default), heavy full charge (empty until picked), spinning-top launch, cone blast, and the
  **ricochet rhythm**: a sound on every
  beat (each landing) plus PERFECT / GOOD / EARLY / MISS.

Both are views: they only listen to events (`Hurtbox.AnyHit`, `PlayerAttack.SwingStarted`, `PlayerWindUpSkill.Launched`,
`PlayerRicochetSkill.Bounced` / `Judged`...) and never change gameplay. Gameplay code never plays sounds itself.

**`SoundPlayer`** (Systems) actually plays them: a pool of audio sources that creates itself on first use and lives
across scenes. Sounds run in real time (a freeze-frame doesn't cut them), none start while paused, and sounds with a
position lean slightly left / right by where they happen on screen. Volumes, number of voices and the stereo lean:
`Core/Resources/SoundSettings`. Each sound played can be logged (GameLog category Sound, off by default in DebugSettings).
A broken clip (empty slot in the Clips list, or a file Unity couldn't import) is skipped silently with one yellow
warning in the Console naming the SoundEffect. A broken sound never stops a skill or an attack.

**Audio files are stored with Git LFS.** A GitHub "Download ZIP" copy has small text placeholders instead of the real
`.ogg` / `.wav` files ("FSBTool ERROR: Failed decoding audio clip" on import). Clone the repo with Git LFS installed
instead (`git lfs install`, then `git clone`).

Placeholder sounds are from the Ninja Adventure pack (`Assets/ThirdParty/.../Audio/Sounds`). Music isn't wired yet.

### 7.5d Damage numbers (`DamageNumbersView`)
Every time anything takes damage, its **final** amount (after armor, resistances and guarding) pops up out of the body,
fountain style: it shoots up, arcs off sideways (random spread, plus a little in the direction of the blow) under
gravity, and fades. Bigger hits get bigger numbers (the same hit-size scale as the freeze and shake), with a short "pop".
- Colours: **white** = damage you deal, **red** = damage you take, **pale blue** = chip damage through a guard,
  **green** = damage-over-time ticks.
- A view on the Main Camera in the GameSystems prefab; it listens to `Health.AnyDamaged` (and `Hurtbox.AnyBlocked` for
  the guard colour) and never changes gameplay. Numbers move in game time, so a freeze-frame holds them too.
- All numbers: `Combat/Data/DamageNumbersConfig` (launch speed, spread, gravity, lifetime, size, colours).
  Placeholder on-screen text for now, like the rest of the UI.

### 7.5f Ground warnings (`GroundWarningsView`, `GroundWarning.shader`, `GroundWarningStyle`)
Every "something lands here" area is drawn the same way, so players learn one language:
- **Edge ring** = the danger area. **Checker inside** = the whole area counts. **Fill** grows from the middle and meets
  the edge at impact = the countdown. **White blink** in the last `Blink Before Impact` s. **Shadow** of the falling
  thing grows as it comes down. **Flash** on landing.
- Colour by kind: thrown (lobber) red, add landing green, meteor orange, crusher purple → red when locked, puddle green.
- Gameplay never draws it: `LobbedProjectile`, `TelegraphedStrike` and `HazardZone` implement `IGroundWarning`
  (centre, radius, progress, time left, fall height) and announce through `GroundWarnings`. The view on GameSystems
  (`Ground Warnings` child) draws them. Timings come from the enemy / boss configs; looks from the style asset.
- **Hitstop:** a freeze-frame pauses the countdown too (the fill stops), because the attack's timer is frozen with
  everything else: the circle never shows less time than you really have. So it doesn't look stuck, the edge ring
  **shimmers** in real time during the freeze (*Shimmer During Freeze / Amount / Speed*). Pause doesn't shimmer.
- **Tune** `Combat/Data/GroundWarningStyle`: colours, ring width (pixels), base / fill alpha, checker on/off, appear
  grow, blink time, freeze shimmer, landing flash time and size, shadow sizes. Reduce Flashing (Options) softens the blink and flash.
- F1 (GameSystems): "Ground warnings: showing N".
- Not moved yet: the charger's aim line, the boss's immune ring.

### 7.6 HitFlash, CombatTarget, BodyScale, CurveUtility
- **HitFlash:** flashes the sprite pure white on `Hit` for *Flash Duration* (0.1 s real time, visible during hitstop),
  through `SpriteEffects` (§7.6b). *Reduce Flashing* option = *Reduced Flash Amount* (0.35). Damage-over-time ticks
  don't flash. A sprite without the Character Sprite material falls back to the old colour tint. `IsFlashing` lets
  other tint code (boss cast colours) back off.
- **CombatTarget:** on the player. `CombatTarget.Player` is how enemies and the camera find the player — no
  `GameObject.Find`.
- **BodyScale:** helpers so body-relative positions work at any character size (see §11).
- **CurveUtility:** the "scale a speed curve to cover an exact distance" math used by dodge and attack lunge.

### 7.6b Character sprite effects (`GarlicGame/Character Sprite` shader, `SpriteEffects`)
- Every character's `Visual/Body` (the boss: `Body`) uses `Combat/Graphics/CharacterSprite.mat`: URP's lit sprite
  shader plus four effects (`CharacterSprite.shader` + `CharacterSpriteEffects.hlsl`, HLSL). It still reacts to 2D lights.
  | Effect | Driven by | Lights? | Where to tune |
  |---|---|---|---|
  | **Colour scheme** (hue / saturation / brightness) | *Color Scheme* on the body's `SpriteEffects` | yes | `ColorScheme` assets, `Combat/Data/ColorSchemes/` |
  | **Status tint** (burnt, frozen...) | `StatusTintView` (root): strongest DoT, more stacks = stronger, colour = its Damage Type's colour | yes | view fields: *Max Tint* 0.6, *First Stack Share*, *Fade Speed* |
  | **Flash** | `HitFlash` | no (pure white in the dark) | `HitFlash` fields |
  | **Outline** | `RicochetTargetOutlineView` (player) | no (always readable) | view fields: wind-up white, chain yellow |
- **A recolour** (jello flavours, elites) = a new `ColorScheme` asset (Create > GarlicGame > Combat > Color Scheme)
  set on a prefab variant's body `SpriteEffects`. Made: HueGreen, HueBlue, Elite, Pale, Dark.
- **The outline is drawn on the sprite's own edge pixels**, not around them: the sheets are sliced tight to the art,
  so there is no empty space outside it. On black-outlined pixel art the black ring lights up.
- **Ricochet outline:** while winding up, the first planned target gets a white outline. Mid-chain it's off by
  default (the approach ring already marks the next hop; both together was clutter): *Outline During Chain* brings
  the yellow one back. Needs the target's body on the Character Sprite material (switches don't have one).
- `SpriteEffects` is the only thing that writes these shader values (once per frame, late); views set its channels.
  F1 > Status tint: which DoT is showing and how strongly.
- **Test room:** `Scenes/Dev/Gym_Shaders` (menu: Shaders Gym): dummies in each scheme, a dummy burning on a hot
  floor (it burns down, refills 1 s later), recoloured enemies, ricochet targets for the outline.

### 7.7 Gym-only combat helpers
- **TrainingDummy:** HP label above it and refills after reaching 0.
- **DummyAttacker** (`DummyAttackConfig`): the red dummy in the Movement gym. Loop: cooldown → windup (faint red area) →
  active slam (solid red) → recovery, while the player is in range. Being hit or perfect-guarded interrupts it.

---

## 8. Enemies

### 8.1 EnemyBase — shared by all enemies and the boss
Every enemy type inherits from `EnemyBase` and provides:
- `Think(dt)` — its behaviour, called each physics step while it can act.
- `OnInterrupted()` — drop the current attack (called once when a stun starts, on death, and on respawn).
- `BaseConfig` — its config asset.

EnemyBase provides:
- **Target:** its `target` slot, or the player via `CombatTarget`. `TryGetTargetPoint` returns the target's body center
  and whether it's in range: `Detection Range` before it has noticed you, **`Chase Range`** (20) after. So a charge or
  knockback that carries it past Detection Range doesn't make it forget you. It still forgets after Encounter
  Pacing's *Forget Target After*.
- **Attack turns** (Encounter Pacing asset): only `Max Attackers` (2) attack at once; the rest circle and wait.
  Every enemy asks with `TryTakeAttackTurn` before starting an attack (the boss doesn't use turns).
  - **Shots hold the turn** (`Shots Hold The Turn`, on): a Lobber or Caster keeps its turn until its lob lands or
    its bolt ends (`ReleaseAttackTurnWhenGone`), and won't start another while one is out. So `Max Attackers`
    really caps what's in the air. F2 label: "(shot out)". Fewer throws overall: raise `Max Attackers` if fights
    against Lobber crowds feel too gentle.
  - **Hold fire during a ricochet** (`Hold Fire During Chain`, on): no new attacks on a player mid-chain, nor for
    `Hold Fire Grace` (0.5 s, game time) after. Attacks already under way finish; enemies keep moving. Each enemy
    checks its own target, so in co-op the other player still gets attacked. The boss keeps attacking. The ricochet
    asks through `HoldFire` (Combat), so another skill could ask too. F2 label: "(holding fire)"; log: "holds fire".
- **Movement helpers:** `MoveVelocity`, `MoveToward(point, speedMultiplier, dt, stopDistance)`, `StopMoving` — all
  accelerate at the config's `Acceleration`.
- **Pathfinding** (`EnemyBase.Navigation.cs`): `MoveToward` walks straight when the way is clear, and around walls
  when it isn't. The room's map is `RoomNavigation` (on GameSystems): a grid of quarter-tile cells read from the
  physics inside the camera's **Room Bounds**. Walls = solid colliders that aren't characters (tiles, sprite walls,
  closed gates, push blocks, unbroken breakables), plus pits. It re-reads a few rows every frame, so a gate that
  opens or a wall that breaks shows up within a second. Wide enemies skip gaps they don't fit through.
  - Only *walking toward something* paths. Charges, lunges, circling and fleeing are still straight lines on purpose
    (a Charger can still be baited into a wall or a pit).
  - **Knobs** (RoomNavigation on the GameSystems prefab): *Cell Size* (0.25), *Refresh Rows Per Frame* (4; 0 = read
    once), *Max Search* (cells per path), *Repath Interval* (0.5 s; lower = reacts faster to you moving),
    *Repath Distance*, *Waypoint Reach*.
  - **Seeing it:** F2 label says "(detour)" while an enemy follows a path. F1 > Navigation: grid size, blocked cells,
    paths per second and failures. Select RoomNavigation in Play mode: blocked cells draw red in the Scene view.
  - No Room Bounds in a scene = no grid = straight lines, as before (logged once).
  - Rules: `NavGrid` (A*, clearance, smoothing; tests in `NavGridTests`). It reuses its path buffers (no garbage
    per path) and only recomputes clearance after a sweep that actually changed a cell.
- **Turning:** `TurnToward(direction, dt)` at `Turn Speed` (degrees/sec), `FaceInstantly`. `Facing` is a free angle.
- **Stun / knockback:** while `IsStunned` or `IsKnockedBack`, `Think` isn't called; `OnInterrupted` runs once at the
  start of a stun.
- **Death:** hides renderers and disables physics (doesn't deactivate the object). If `Respawn Delay` ≥ 0 it respawns at
  its start position with full HP (gym convenience; negative = stays dead).
- **Allies:** static `EnemyBase.Active` list of living enemies; `Wants Protection` flag (Shield guards those).
- **Dodge-through:** `Can Be Dodged Through` (default on) lets the player's dodge pass through this enemy's body.
  `StationaryBoss` overrides it to always be solid.
- **Debug:** facing marker (small white square), HP + state label.
- **Ranged spacing:** `KeepAtRange(target, fleeRange, maxRange, fleeSpeedMultiplier, dt)` — back off, walk in or
  circle. Used by the Lobber and the Caster.
- **Art pose:** `SetAttacking(true/false)` while winding up or swinging; `EnemyBodyView` plays Attack then, Hurt while
  stunned. Death plays on a left-behind corpse (`DeathAnimationView`).
- **Enemies making enemies:** `SpawnOffspring(prefab, position)` places a copy next to this one (same parent), already
  alert, and announces `EnemyBase.AnySpawnedFrom`. A `RoomEncounter` or `ArenaDirector` that owns the parent adds the
  new one to its fight, so the room isn't clear until the halves are down too.
- `RequireComponent` pulls in Rigidbody2D, Health, KnockbackReceiver, Hurtbox and HitFlash. **Add a Collider2D yourself.**

**Pattern inside each enemy:** an enum of phases, a `phaseTime` timer, and a `switch (phase)` in `Think` that does the
current phase and calls `EnterPhase(next)` when its time is up. Read any enemy top to bottom as a list of phases.

### 8.2 Charger (`ChargerEnemy`, `ChargerConfig`)
Role: lines you up and rushes through you.

| Phase | What happens |
|---|---|
| Approach | Turns toward and walks at the player. When within `Charge Trigger Range` and off cooldown → Windup |
| Windup | Stops. Red line shows the aim: follows you for `Aim Track Fraction` of `Windup`, then locks (sidestep now) |
| Charge | Accelerates (`Charge Acceleration`) to `Charge Speed` in a straight line for `Max Charge Distance`. **Missed** (it has run past you without hitting anything): skids after `Overshoot After Miss` more tiles. Hits everything it passes once — **including other enemies** (`Ally Damage Multiplier`) |
| Skid | Slides to a stop (`Skid Deceleration`); still hits while faster than `Skid Hit Speed Fraction` of Charge Speed |
| Recovery | Stands still for `Recovery` — punish window |

- **Walls:** up to `Max Wall Bounces` ricochets keeping `Bounce Speed Retention` of speed (then skids). With no bounces
  left it **crashes**: recoils off the wall (`Crash Recoil Fraction`) and is stunned `Wall Crash Stun`.
- **Perfect guard** stops it dead and stuns it.

### 8.3 Lobber (`LobberEnemy`, `LobberConfig`, `LobbedProjectile`, `HazardZone`)
Role: zones you from a distance.
- **Reposition:** backs away if closer than `Flee Range`, walks in if farther than `Preferred Max Range`, otherwise holds.
- **Attack** (within `Attack Range`, off cooldown): `Windup`, then throws a **LobbedProjectile** at your feet
  (optionally leading your movement, `Lead Target`). Keeps its attack turn until the lob lands, and waits for it
  before throwing again (§8.1, *Shots hold the turn*).
- **LobbedProjectile:** flies over `Flight Time` on a fake arc (height is visual only — it passes over walls). A ground warning
  (§7.5f) marks the landing spot the whole time: **red** disc filling to its edge as the rock comes down, the rock's
  shadow growing under it, a white blink just before it lands. On landing: impact hit in `Impact Radius` (blockable, not parryable,
  doesn't hurt enemies), then spawns a hazard.
- **HazardZone:** circle of `Hazard Radius` for `Hazard Duration`, damaging everything inside every
  `Hazard Tick Interval` — **unblockable, no hitstun**, and hurts enemies too if `Hazard Hurts Enemies`. Max
  `Max Active Hazards` per Lobber (oldest removed).
- Marked **Wants Protection** in the gyms.

### 8.4 Shield (`ShieldEnemy`, `ShieldEnemyConfig`)
Role: a wall you have to get around.
- **Guard:** implements `IHitInterceptor`. Any blockable hit whose `Origin` is inside its front `Guard Arc` is
  **Blocked for 0 damage** (reduced knockback, clang hitstop, white flash) and wears its **guard meter** (§8.4a).
  A `BreaksGuard` hit from the front breaks the guard at once and lands in full. Hits from the sides/back land
  normally. Guard is down while stunned.

#### 8.4a Guard meter (`GuardMeter`, rules in `GuardPool`)
Enemies that block have a guard number. Numbers on the enemy's **CombatantStats** (*Guard* header):

| Field | Shield | Meaning |
|---|---|---|
| `Max Guard` | 40 | Guard number. **0 = no meter**: blocks never wear it down, only `BreaksGuard` breaks it (the old rule) |
| `Guard Regen` | 10 | Guard regrown per second... |
| `Guard Regen Delay` | 2 | ...once this many seconds pass with no blocked hit. Every block restarts the wait |
| `Guard Break Stagger` | 1.5 | Stagger when it breaks (s). Then the guard refills to full |

- **Chip:** a blocked hit still does 0 damage and takes its **Guard Damage** off the guard.
- **Break:** at 0, or from a `BreaksGuard` hit at any guard size. The enemy is staggered for `Guard Break Stagger`
  (guard down, hittable from anywhere), then the guard is full again. The hit that wears it to 0 is still blocked
  (0 damage); a `BreaksGuard` hit lands in full, as before.
- **Guard Damage** lives on every weapon move (`Guard Damage`, starting equal to the move's damage; charged moves also
  have `Guard Damage At Full Charge` and scale with charge like damage) and on ricochet (`Guard Damage` 10). Hits without
  one (pinball, spin, blasts) use their damage.
- **What breaks outright** (`BreaksGuard`): hammer heavy and sword heavy at full charge (charged moves: `Breaks Guard` +
  `Guard Break Min Charge` 1), ricochet at full wind-up (`Guard Break Min Charge` 1). Pinball: `Breaks Guard` off since
  2026-11-17 (it only wears guards now; tick it to bring the old full-wind-up break back). Explosions (`BlastConfig`
  › `Breaks Guard`) still break guards. Everything else chips.
- With the sword's 10-damage lights, about 4 lights break a Shield (10 + 10 + 16 for the third combo step = 36, the
  fourth breaks it).
- Damage over time never touches guard. Unblockable hits are never blocked. The player's guard doesn't use any of this.
- **See it:** a small bar over the Shield's head (`ShieldView` › *Guard Bar*: fill = guard left, blinks white on a chip,
  whole bar red while broken). A break has its own beat: freeze, sparks and shake in `CombatFeedbackConfig` › *Guard
  Break* (sparks scaled down by Reduce Flashing via `Guard Break Sparks Reduced`, shake by Screen Shake) and a
  `Guard Break` sound slot in `CombatSounds`. Log (Hits): "guard chipped by X: -10 -> 30/40" / "guard BROKEN by X
  (BreaksGuard flag / worn down)" / "guard back up". F1: *Enemy guards* lists every guard as current / max.
- **Boss:** its "blocks" are immunity while its adds live (`StationaryBoss.Intercept`): every hit is blocked for 0, no
  breaking, until the adds are dead. Not a guard, so it has no guard meter (Max Guard stays 0 on its stats).
- Turns slowly (default `Turn Speed` 90°/s) so you can flank it.
- **Advance:** if an ally with `Wants Protection` is within `Protect Search Radius`, it stands `Protect Distance` in
  front of that ally toward the player; otherwise it walks up to `Approach Stop Distance`.
- **Bash:** when you're within `Bash Trigger Range` and in front: `Bash Windup` (arc turns orange) → `Bash Active`
  (rotated box `Bash Reach` × `Bash Width`) → `Bash Recovery`. Perfect-guardable.

### 8.5 Swarmer (`SwarmerEnemy`, `SwarmerConfig`)
Role: the boss's add — weak, fast, many.
- `Wake Up Delay` after spawning → Chase → Windup (short red line) → Lunge (`Lunge Speed` for `Lunge Duration`, hits
  once) → Skid → Recovery → Chase.
- Perfect-guarding the lunge stops it. Lives in `Prefabs/Enemies/Swarmer.prefab` (respawn off; the boss cleans up dead
  adds).

### 8.6 Exploder (`ExploderEnemy`, `ExploderConfig`) — fuse warning
- While its fuse burns, a ring shows the exact blast area and blinks faster toward the end. `Blink Period At Start` →
  `Blink Period At End` (Fuse Warning section). Each moment multiplies the blink speed by the same amount
  (`start × (end ÷ start)^progress`), so it accelerates steadily like a bomb's beeps instead of barely changing and then
  rushing at the very end.

### 8.7 Splitter (`SplitterEnemy`, `SplitterConfig`) — dies into smaller copies
Role: feeds ricochet. Killing it makes more targets.
- `Wake Up Delay` → Chase → **Windup** (a ground warning circle, `Windup` long) → **Slam** (hits everything in
  `Slam Radius` around its feet once; blockable, perfect-guard stuns it) → **Recovery** (punish window) → Chase.
- **Split:** on death, `Split Count` copies of `Split Into` pop out `Split Spread` tiles away at `Split Pop Speed`
  (never inside a wall). They join the same room fight.
- Two prefabs: `Splitter` (config `SplitterConfig`, stats `SplitterStats`) and `Splitter_Small`, a **prefab variant**
  with its own `SplitterSmallConfig` (nothing to split into, a short wake-up so halves don't hit instantly) and
  `SplitterSmallStats`. Want three sizes? Make another variant and point the middle config's `Split Into` at it.
- Code: `SplitterEnemy.cs` (phases), `.Split.cs` (dying into halves), `.Warning.cs` (the ground warning).

### 8.8 Caster (`CasterEnemy`, `CasterConfig`, `Bolt`) — the bolt you can send back
Role: gives guarding a job.
- **Reposition** like the Lobber (`Flee Range` / `Preferred Max Range`).
- **Aim** (within `Attack Range`, off cooldown): stops, an aim line shows where it's pointing (`CasterView`): faint
  while it follows you for `Aim Tracking` of the `Windup`, solid once locked. Then it fires a **Bolt**.
- **Bolt** (`Enemies/Shared/Scripts/Bolt.cs`, reusable by any shooter): flies straight at `Bolt Speed`, stops at walls,
  hits the first player-side Hurtbox, gone after `Bolt Lifetime`. Carries `Bolt Damage Type` (default `Fire`, in
  `Combat/Data/DamageTypes/`) for resistances. Blockable; **a perfect guard reflects it** back at the Caster on your
  team, `Reflect Speed Multiplier` faster and `Reflect Damage Multiplier` harder (turn off: `Perfect Guard Reflects`).
- Art: the bolt's look is the `CasterBolt` prefab (`Bolt Art` slot), a sprite + `SpriteLoopView`.

---

## 9. The boss

`StationaryBoss` (+ `StationaryBossConfig`, `StationaryBossStats`). Never moves.

**Body setup** (see §11 for sizes): the root isn't scaled; a child sprite `Body` is. Two colliders on the root:
a solid **base** (bottom `Boss Solid Base Height` tiles — you collide with this) and a **trigger** covering the whole
body (that's what attacks hit). You can walk behind the upper body. Rigidbody2D is Kinematic. Stats: knockback
multiplier 0 and hitstun 0, so it's never shoved or stunned.

**Loop:** `Intro` (`Start Delay`) → `Gap` (`Attack Gap`) → `Cast` (colour tell for `Cast Time`) → `Attack` → Gap...
Shorter cycle since 2026-11-17 (the playtest boss landed one hit in about 70 s): *Attack Gap* 1.2 → 0.9 s, *Meteor
Cooldown* 5 → 3.5 s, *Crusher Cooldown* 7 → 5 s (`Enemies/Boss/Data/StationaryBossConfig`). The boss doesn't hold
fire for a ricochet (no attack turns), but the player is invulnerable during the chain.

**Choosing an attack:**
1. **Add Wave** if no adds are alive or in the air and `Add Wave Cooldown` has passed (that cooldown only counts down
   while no adds are alive).
2. Otherwise **Meteor Rain** or **Crusher**, alternating when both cooldowns are ready.

**Never stuck immune:** an add stops counting the moment it dies, whoever killed it (you, a meteor, the crusher). An
add that ends up outside the arena is removed (`Remove Adds Outside Arena`), and a throw that vanishes mid-air stops
counting. The boss needs its **Arena Bounds** set to the room's bounds collider; it warns in the Console if it isn't
(this was the cause of the first playtest's stuck boss: adds landed in and behind the walls).
Code: `StationaryBoss.Adds.cs`.

Every attack is "spawn N things, one every interval seconds".

| Attack | Cast colour | What it does |
|---|---|---|
| **Add Wave** | Green | Lobs `Adds Per Wave` Swarmers (capped at `Max Alive Adds`) as LobbedProjectiles to random points `Add Landing Min/Max Radius` away, clamped inside the arena and only on **open floor**: `Add Landing Clearance` clear of walls, pillars and the boss's own base (it tries `Add Landing Tries` spots, else skips that add). Landing on you deals `Add Impact Damage`. A Swarmer spawns where each lands. |
| **Meteor Rain** | Orange | `Meteor Count` TelegraphedStrikes, one every `Meteor Spawn Interval`. The first `Meteors Aimed At Player` land within `Meteor Aim Scatter` of you; the rest land randomly in the arena. Each shows a filling circle for `Meteor Warning Time`, then hits (`Meteors Unblockable`, `Meteors Hit Adds`). |
| **Crusher** | Purple | `Crusher Count` TelegraphedStrikes that **follow you** at `Crusher Track Speed` for `Crusher Track Duration`, **lock** (turn red) for `Crusher Lock Duration`, then drop (`Crusher Unblockable`, `Crusher Hits Adds`). Track speed below your walk speed means you can outrun it. |

**Immunity:** while any add is alive or in the air (`Invulnerable While Adds Alive`), the boss's `IHitInterceptor`
returns **Blocked, 0 damage**: clang hitstop, light-blue ring around the base, health bar turns blue with
"IMMUNE — kill the adds".

**TelegraphedStrike** (shared by Meteors and Crusher): a ground warning (§7.5f) that fills over the whole warning
time; optional tracking of a target (crusher: purple while it follows, red once locked); a placeholder square drops in
during the last `Fall Time` with its shadow; then an overlap-circle hit. Created at runtime, destroys itself.

**Death:** removes its adds. In the gym it respawns after 5 s. Health bar is drawn across the top of the screen.

---

---

## 9b. Inventory, items and interaction (non-combat systems)

Built and tested in the Social Room (§12.2). Nothing here touches combat.

### Items
- **`ItemDefinition`** (asset in `Items/Data/`): one KIND of item. Display name, description, kind
  (Consumable / Material / Equipment / KeyItem), stack size, base value, heal amount, icon.
  Every copy in the world points at the same asset, so changing a price updates every shop.
  Subclasses decide what **Use** means: `ConsumableItem` heals and is used up; `WeaponDefinition` shows **Equip** and
  stays (`UseLabel`, `UsedUpOnUse`).
- **`ConsumableItem` effects:** besides *Heal Amount*, a list of **Effects** (assets in `Items/Data/Effects/`):
  `HealEffect` (heal N) and `BuffEffect` (start a timed buff, see Buffs below). A new kind of effect = a new
  `ItemEffect` subclass. Heal-only items (Small Heal, Large Heal) behave exactly as before. A brew = *Heal Amount* 0
  plus one `BuffEffect`. Used with nothing happening (no buff receiver) = not used up.
- **`ItemStack`**: a pile of one item in one slot ("3 x Small Heal"). Read-only: to change it you replace it, which
  keeps the inventory the only thing that can change what you carry.

### Pickups (`ItemPickup`; `Prefabs/World/Pickup_Weapon`)
- An item lying in the world. *Auto Pickup On Touch* or Interact. Placed pickups are remembered once taken.
- **Flag On Take**: story flag raised when it's taken (e.g. `found_hammer`), for quests, dialogue and unlocks.
- **Wait For Calm**: not offered while any enemy has noticed a player (the world-object rule). Off by default.
- `Pickup_Weapon`: a weapon lying on the ground as a **solid object**. You can't walk through it (non-trigger
  collider, no Rigidbody2D, so enemies and plates treat it like a wall). Walk up to it and press **Interact**
  (E / Y / △): the prompt says "Pick up Hammer". Wait For Calm is on, so it isn't offered mid-fight. Set **Item**
  to the weapon; tint the Body to tell them apart. How close you need to be = the player's **Reach** on
  `PlayerInteractor` (Player prefab, 1.8 tiles from body centre). Size = the root's Circle Collider radius (0.3).
  Used in PT_01 (sword) and PT_04 (bow, hammer, whip).
- Coins and hearts are their own pickups (below); other item pickups are walk-over or Interact as set on each one.
- The bag is shared (`GameSession`), so in co-op every player gets the weapon when one picks it up.
- GameLog **State**: "Pickup: Hammer taken by Player, flag found_hammer set"; "Pickup: Pickup_Weapon not taken,
  enemies are fighting". F1 near a Wait For Calm pickup: item, how it's taken, whether a fight is holding it back.

### Drops: coins, hearts and items (`LootDrop`, `LootTable`, `LootSettings`)
What something drops is its **`LootTable`** (`Items/Data/Loot_*`); how drops look and behave is one shared asset,
**`Core/Resources/LootSettings`**.
- **Who drops:** `LootDrop` on a thing with Health (drops when it dies) or a Breakable (drops when broken). Enemy
  prefabs use one table per tier: `Loot_EnemySmall` (Swarmer, Exploder, Splitter_Small), `Loot_EnemyRegular`
  (Charger, Lobber, Shield, Caster, Splitter), `Loot_EnemyBoss` (Boss: drops nothing, team decision 2026-11-17).
  Pots and bushes: `Loot_SmallBreakable`.
  **Enemies made by other enemies** (boss adds, splitter halves) drop nothing, so they can't be farmed
  (`EnemyBase.SpawnedByEnemy`).
- **A table rolls:** *Coin Chance* + *Coin Range* (one total), each item row on its own *Chance*, then *Heart Chance*
  (0 = hearts off; set every table to 0 to cut hearts). Rules: `LootRules` (tested).
- **Coins** (`Prefabs/World/Pickup_Coin`, `CoinPickup`): the total is split into pieces, largest first
  (`CoinSplitRules`, tested): values, colour and size per piece in *Coin Pieces* (1 / 5 / 20), at most *Max Coin
  Pieces* (8; the rest rides on the biggest piece). Each piece hops out (*Pop Distance* 0.9, *Pop Seconds* 0.35, *Pop
  Height* 0.5), can't be taken for *No Collect Delay* (0.4 s), and vanishes after *Coin Lifetime* (12 s; 0 = never),
  blinking for the last *Coin Blink Start* (3 s). With the **Reduce Flashing** option on, it fades softly instead
  (*Coin Fade Min Alpha*). Walk over to take; in co-op whoever touches it pays into the shared purse.
- **Coin magnet** (`CoinMagnet` on the Player prefab, numbers in `LootSettings`): coins within *Magnet Radius* (1.5
  tiles) of the player, past their no-collect delay, get pulled in: they speed up by *Magnet Acceleration* (40) to
  *Magnet Max Speed* (14) and are paid at *Magnet Catch Distance* (0.25). Once caught, a coin homes in until taken;
  it flies over walls (the radius is small). Radius 0 = off. Rules: `CoinMagnetRules` (tested). F1 > Coin magnet;
  GameLog **World**: "Coin magnet: Player pulls a 5 piece from 1.2 tiles". Co-op: each player's magnet pays the
  shared purse.
- **Hearts** (`Prefabs/World/Pickup_Health`, `HealthPickup`): walk over to heal at once (*Heal Amount* 15 on the
  prefab), not a bag item. At full health it stays on the floor. Stays until taken or you leave the room.
- **Items** drop as walk-over pickups within the LootDrop's *Scatter*, placeholder look from `LootSettings`. They
  stay until taken or you leave the room (only coins blink away).
- **Landing:** never inside a wall or a pit, never past a wall (*Landing Clearance* 0.15). No safe spot = the drop
  spot itself; an enemy that died over a pit loses its loot (logged).
- **Sounds:** *Coin Pickup* and *Heart Pickup* slots in `Combat/Data/CombatSounds` (empty until the team picks clips).
- **Starting coins:** 0 (`Wallet` *Starting Coins* on the Player prefab; was 100). Existing saves keep their coins.
- **Check the economy:** **GarlicGame > Simulate Playtest Loot** rolls every LootDrop on the playtest route 10 000
  times with the real rules and prints coins at the merchant and the boss (mean, 10th / 90th percentile), hearts
  per room and ingredients. On 2026-11-17 (afternoon, pots and bushes placed, pot coins 30 %, regular-enemy coins 65 %):
  about 52 coins at the merchant (40–64), 84 before the boss; ingredients per run A 2.9, B 2.1, C 1.6, Rare 0.7.
- GameLog **World**: "Coins: 27 dropped at (3.0, 1.0) as 20+5+1+1 (4 pieces)", "Coins: a 20 piece vanished after
  12s", "Heart: dropped ...", "Charger dropped 6 coins, 1 items, a heart (table Loot_EnemyRegular)". **State**: "Coins:
  5 taken by Player", "Heart: Player healed 15 (40 -> 55 / 100)", "Heart: left on the floor, Player is at full health".

### Buffs (`BuffDefinition`, `BuffReceiver`)
Timed changes to a fighter, started by items (brews). General like Energy: **no `BuffReceiver` = no buffs** (the
Player prefab has one).
- **`BuffDefinition`** (`Combat/Data/Buffs/`): *Duration* and what it changes, each 1 = nothing: *Energy Gain
  Multiplier* (x energy from `Energy.Gain`; regen not affected), *Damage Dealt Multiplier*, *Damage Taken
  Multiplier*, *Ricochet Auto Perfect*.
- The same buff again **refreshes** its time; different buffs run together and their multipliers multiply
  (`BuffSet`, tested).
- **Damage:** in `DamageCalculator`, step 1 (after guards, before resistance and armor): damage x attacker's *Damage
  Dealt* x target's *Damage Taken*. Before armor, so a damage buff also pushes through armor. DoT ticks get the
  target's *Damage Taken* only.
- **Ricochet auto-perfect:** the skill's `AutoPerfect` is true for the F3 cheat (debug builds) **or** the buff (any
  build); nothing else about ricochet timing changed.
- **Doors and saves:** the lead player's running buffs and their time left ride through doors like health
  (`GameSession`, `GameSession.Buffs.cs`) and are **saved** (save v7: buff Id + seconds left; buffs are content assets,
  listed in the ContentCatalog). Retrying a room restores what you had when you entered it.
- **To change later (team note 2026-11-17):** buffs count game time (pause and slow motion stretch them) and only the
  lead player's buffs carry through doors; both are to be changed.
- **Seeing it:** F1 > Buffs (time left and the combined multipliers); a HUD line under the top-right bars and coins ("Damage brew
  23s", `BuffHudView`). GameLog **State**: "Buff: Damage brew started on Player, 30s (x1.25 damage dealt, 30 s)",
  "... refreshed", "... ended".

### Cooking (`Stove`, `RecipeBook`, `CraftScreen`)
- **`RecipeBook`** (`Items/Data/RecipeBook`): every recipe, two ingredients in (order doesn't matter; the same item
  twice = needs two), one item out with a *Count*. All known from the start, so nothing is saved.
- **Rules** (`CraftingRules`, tested): all or nothing — missing ingredients or no room for the result leaves the bag
  exactly as it was.
- **`Stove`** (`Prefabs/World/Stove`, solid greybox block): Interact opens the **CraftScreen** for the interacting
  player's bag. Not usable while any enemy has noticed a player (*Wait For Calm*, the world-object rule).
- **CraftScreen** (canvas UI, on UIRoot like the shop): every recipe as "Result   Ingredient A 1/1  Ingredient B
  0/1", dimmed when you're missing something (still selectable, so you can read it), the selected result's
  description and effects underneath, the last result at the bottom. Gamepad / keys work; Back leaves.
- **Placed:** PT_04_Merchant at (6, 4), top right away from the door path; Gym_Weapons at (16.5, 1.5), near the start.
- **Pots and bushes on the route** (under a `Breakables` object in each room): PT_01 three pots at (-10.5, -4.5),
  (-11, -5.5), (-10, -6) near the sword; PT_03 two pots at (-10.5, -6), (-9.5, -6.5); PT_04 three bushes at (4, -7),
  (5, -7), (6, -7) along the bottom wall; PT_06 two pots at (-10.5, 6), (-9.5, 6.5). Move them freely.
- **Placeholder content:** ingredients `Item_IngredientA` / `B` / `C` / `Item_IngredientRare` drop from the enemy
  and breakable tables (from the first fight room on; the tutorial Charger can drop them too). Recipes: A+A → Small
  Heal, A+B → Energy Brew (x1.5 energy gain, 30 s), B+C → Damage Brew (x1.25 dealt, 30 s), A+C → Damage-Taken Brew
  (x0.75 taken, 30 s), Rare+A → Auto-Perfect Brew (15 s).
- **Validate Content** checks recipes (missing ingredient / result, Count below 1, same pair twice, key-item
  results) and usable items that do nothing.
- GameLog **State**: "Stove: Player opened Stove (5 recipes)", "Stove: Player cooked Damage Brew -> Crafted",
  "Stove: Stove not usable, enemies are fighting".

### Inventory
- **`InventoryModel`**: the rules (slots, stacking, add, remove, count, room checks). A plain C# class with no Unity
  scene knowledge, so it is short, reusable (a chest could own one) and testable. Fires `Changed` for UI.
- **`PlayerInventory`**: the component that puts a model on a character and applies a starting kit.
- **`Wallet`**: coins, `CanAfford`, `TrySpend`, `Add`. Separate from the inventory because money is not carried in slots.
- **The Bag** (`BagScreen`, Tab / View, canvas UI §12.3): the lead player's `InventoryModel` in Items / Weapons /
  Abilities tabs. Use / Equip (the item decides what that means), Set as consumable, Drop (back in the world as a
  pickup). It only shows and asks; the rules stay in `InventoryModel` and the items.
- **Using an item** goes through one place, `ItemUse.Use` (`Items/Scripts/ItemUse.cs`): runs the item, takes one
  away if it's used up, logs "Item: Small Heal use, 1 left". The bag's Use and the Consumable button both call it.

### Consumable button (`ConsumableSlot` on the Player, save v8)
- **One item on the Consumable button** (RT / Left Shift / L). Set it in the Bag: Items tab > Confirm > *Set as
  consumable*. Only usable, used-up items go there (heals, brews: `ConsumableSlotRules.CanAssign`).
- **Count** = how many of that item are in the bag. At 0 the item **stays assigned** and the HUD square dims; pick
  more up and it works again. A press with none left, or nothing set, does nothing and logs why.
- **Not while** dead, talking / shopping, or paused (menus switch the button off anyway). Mid-fight it works.
- **Saved:** the lead player's item (save version 8, `ConsumableItemId`; v7 and older saves load with the slot empty).
  Rules: `ConsumableSlotRules` (tests in `ConsumableSlotTests`). F1 > Consumable; GameLog **State** "Consumable: ...".

### Interaction
- **`IInteractable`**: anything you can interact with. `Prompt`, `CanInteract`, `IsBusy`, `Interact(IInteractor)`,
  `CancelInteraction()`.
- **`IInteractor`**: what an interactable is allowed to see of the player (inventory, wallet, health, GameObject) —
  so NPCs and shops never depend on the player class itself.
- **`PlayerInteractor`** (on the player): finds the nearest interactable inside `Reach` each frame, shows its prompt,
  and routes the Interact button to it.
  - While something is **busy** (dialogue or shop open) the player enters the **Interacting** state: movement and
    combat are locked and every press goes to that same interactable.
  - If anything interrupts (getting hit), the open window is cancelled and the player is released.
- **`ItemPickup`**: an item on the ground. Interact to take it, or tick Auto Pickup On Touch. A full inventory leaves
  it lying there; a partly-taken stack keeps the remainder. Reach finds solid and trigger colliders alike, so a solid
  pickup (`Pickup_Weapon`) works the same way.
- **`NpcDialogue`**: a list of lines, advanced by pressing Interact. Each line types out **letter by letter**
  (`TextReveal`; speed and punctuation pauses in `NPCs/Data/DialogueConfig`: *Letters Per Second* 40, *Sentence
  Pause* 0.25 s, *Comma Pause* 0.08 s; 0 letters/s = whole line at once). A press while it types shows the rest; the
  next press goes on. `NpcDialogue` owns the timing; the canvas `DialogueBox` only draws it. Words come from a `DialogueDefinition` asset
  (conversations picked by quest state and story flags). In its script, `[Name] text` makes someone else speak and
  `[Name:expression] text` also picks their face, e.g. `[Guard:angry] Halt!`; no tag = this NPC.
- **Speakers and portraits** (`SpeakerDefinition`, `Story/Data/Dialogue/Speakers/`): a display name, a tag name
  (what scripts write in `[ ]`), a default portrait, and optional named expressions. Each NPC links its own Speaker
  (NpcBase → Speaker); tagged lines find theirs through the content catalog, so `[Player] ...` shows the player's face.
  The dialogue box shows the portrait on the left. A tag with no Speaker still works, just without a face.
  Placeholder portraits are the pack's `Faceset.png` images.
- **`MerchantShop`**: buy and sell. Prices come from the item asset: buying costs `Base Value x Buy Markup`, selling
  pays `Base Value x Sell Fraction`. Stock quantity of -1 means unlimited. Key items cannot be traded.

The bag, the dialogue box and the shop are on the canvas UI (§12). `MerchantShop` keeps the rules and announces
opening / closing; the `ShopScreen` shows stock (Buy) and your bag (Sell); Back leaves the shop.

### Quests: endings, and choices that change them
Quests already save and come back (active, finished, progress). **Branching** builds on that:
- **Outcomes** (on a Quest asset):
  - A list of possible endings, each with an **Id** (`Saved`, `Spared`...), a **Condition**, its own rewards, a
    story flag to raise, and a follow-up quest.
  - When the quest completes, outcomes are checked **top to bottom and the first one met wins**. Put special endings
    first and a plain one with no condition last (the fallback).
  - The ending's Id is remembered and saved (save version 4).
- **Available When:** a condition gating whether the quest can start at all.
- **Conditions** are small reusable assets (Create > GarlicGame > Quests > Conditions):
  - **Flag** (set / not set)
  - **Quest Status** (another quest not started / active / completed, optionally "with outcome X")
  - **Has Item**, **Coins**
  - **All Of / Any Of / Not** to combine them
  - This is how "doing things before a quest" changes it. For example, the "Rescue" quest ends `Saved` if the
    condition *Quest Status: Find the Key = Completed* is met.
- **Why assets, not a switch statement:** a new kind of condition is one new file (a `StoryCondition` subclass with
  `IsMet` and `Describe`). Nothing existing changes, and one condition can be reused by many quests. Conditions only
  read the story through `IQuestFacts` (answered by `GameSession`), so they never depend on how saving works.
- **Seeing it:** GameLog **State** says how a quest ended and why: `Quest Rescue ended: 'Saved' (quest Find the Key is Completed)`.
- Rules tested in `StoryConditionTests`. Nothing in the game uses outcomes yet; this is the foundation for writing them.

## 9c. World mechanics: switches, gates, remembered state

Code: `World/Scripts/` (namespace `GarlicGame.World`). Prefabs: `Prefabs/World/`. Configs: `World/Data/`.
Test room: `Scenes/Dev/Gym_World` (also in the main menu as **World Gym**). The full plan, with what's still to come
(plates, breakables, room encounters, pits...), is `Docs/plans/WORLD_MECHANICS_PLAN.md`.

### The idea: sources and reactors
Every world mechanic either **turns on** (a switch is hit) or **reacts** (a gate opens). Both are a **`WorldSignal`**:
something with an ON / OFF state. You wire them in the Inspector: a reactor has an **Opens When** / **Input** list.
Drag switches into it and pick how they combine:
- **All**: every source on (an empty list never counts, so an unwired gate stays shut)
- **Any**: one is enough
- **At Least**: N of them
- **Invert**: flip the answer (a door that shuts while a switch is on)

Select a gate in the Scene view to see lines to its sources: green = on, grey = off.

### HitSwitch (`Prefabs/World/HitSwitch`)
A switch you hit. It has a `Hurtbox` on the **World** team, so every attack and skill already reaches it: basic swing,
cone, ricochet, pinball (it bounces off it too), spin. Enemy attacks reach it as well, if its filter allows.
- **Mode**: *Toggle* (each hit flips it), *Stay On* (first hit, for good), *Timed* (on for the config's Timed Duration;
  hitting it again while on restarts the timer). Three timed switches behind one "All" gate = "hit them all in time",
  which a single ricochet chain can do.
- **Hit Filter** (on each switch, it's puzzle design):
  - *Only Attacks*: e.g. just `Pinball`. These are the **Attack Tag** assets in `Combat/Data/AttackTags/`,
    set on each attack's config. Weapons: `Cut` (sword), `Lash` (whip), `Pierce` (bow), `Smash` (hammer).
  - *Only Damage Types*: e.g. Fire.
  - *Enemy Attacks Count*: off by default.
  - *Damage Over Time Counts*: off by default.
  - *Minimum Damage*.
  Ignored hits are logged with the reason ("needs Pinball"), and a player's ignored hit **says no**:
  `RejectedHitView` (on the HitSwitch and Breakable prefabs, so torches and all variants have it) puffs grey smoke,
  shakes the body and plays *Reject Sound* (empty until the team picks one). Puff / shake numbers on the view.
  Enemy hits and status ticks stay silent.
- **During a fight** (any enemy has noticed you): the ricochet won't *choose* a switch as its next hop, unless
  **Auto Target In Combat** is ticked. Hitting it on purpose (attack, pinball, spin) always works, the way you can
  still bump a door open mid-fight. *Auto Targetable* off = the ricochet never picks it.
- **Ricochet chains through a puzzle stop by themselves.** A chain started on a switch only hops between switches.
  It hits each one once (*Once Per Chain*) and skips switches that are already on (*Skip While On*), so it ends
  after the last unlit switch in reach, however many hits the wind-up gave. You don't need a count per puzzle:
  three switches = three hits; two already lit = one hit. Switch either box off to let the chain come back (e.g.
  to restart a timed switch, or flip a toggle back off).
- **Puzzle chains** always play as rhythm segment then quick replay: time freezes, you hit the beats on the switches,
  then the chain dashes through them itself. Numbers: the *Puzzle:* sections of `RicochetSkillConfig` (§6.10).
- **The ricochet flies through switches.** The HitSwitch prefab carries a **`RicochetPassThrough`** component. While
  the ricochet is on a trip it passes straight through marked objects: they don't bend its curve or block its line
  of sight, and the garlic doesn't bump into them. So a switch standing near the route can't push you off the beat.
  They can still be hit as targets. Only the ricochet passes through: the pinball still bounces off switches and the
  spin still grinds against them. To make the ricochet fly through any other solid object (a post, a crate), add the
  same component to it; no code needed.
- **A ricochet chain never mixes enemies and switches** (§ ricochet, "stays on one kind of target"). So *Auto Target In
  Combat* now means "a ricochet can be started on this switch mid-fight and chain to other switches"; a chain started
  on an enemy still won't hop onto it.
- **Config** `World/Data/HitSwitch`: Timed Duration, Rehit Cooldown (one spin or multi-step swing counts
  once), and the look: warning blink before a timed switch runs out, the hit pop, on/off colours.

### Gate (`Prefabs/World/Gate`)
Blocks the way until its condition is met: a door, bars, a bridge. It is a signal too (ON = open), so lights and other
gates can listen to it.
- **Stays Open** (default on): opens once, for good, and is remembered. Off: it follows its condition and closes again.
- **Blockers**: the colliders switched off while open (empty = the gate's own). Widen a gate with its X scale.
- **Config** `World/Data/Gate`:
  - *Open Delay*: a short beat so you see the last switch light up before the gate moves.
  - *Close Delay*.
  - *Wait While Blocked*: it never closes on top of someone. Only things that move count: walls touching the
    gate's edges (tile walls have a static body) don't hold it open.
  - The look: *Move Duration*, *Open Alpha*, *Open Height*.
- `GateView` sinks and fades the sprite. A gate that was already open when the scene loaded just appears open.

### SignalLight (`Prefabs/World/SignalLight`) and SignalGroup
- **SignalLight**: a lamp that shows one signal's state. Put one above a door per switch it needs, so the player can
  read the puzzle without text. Pure view.
- **SignalGroup**: a signal built from other signals ("these 3", "any 2 of 4"). Only needed for chains or shared
  conditions; a gate can already listen to several switches itself.

### RoomEncounter (`Prefabs/World/RoomEncounter`): "the way on opens when the room is clear"
- A world signal that turns **on when the room's fight is won**. Gates and doors listen to it like a switch.
- **Its enemies are the ones under it**: drag the room's enemies onto the RoomEncounter object as children. A line
  to each one shows in the Scene view.
- **Its box is the fight area** (red outline). The fight starts when the player walks into it, or when any of its
  enemies notices the player first. Leave the arrival spot outside the box so the fight starts a step into the room.
- **Cleared** = every enemy under it is dead, then **Clear Delay** (0.8 s) more, so the gate opening reads as the reward.
- **Ambush** (off by default): enemies are hidden until the fight starts, then appear one every **Ambush Stagger** (0.3 s).
- **Cleared Flag**: optional story flag raised on clear, for quests.
- **Remembered**: come back later (or load the save) and the room is empty and open. Dying and retrying reloads the
  room from before the clear, so the fight is there again.
- An enemy set to respawn (gym Respawn Delay ≥ 0) counts as down the first time it dies. A warning says so; use -1 in rooms.
- **Locked doors:** `SceneDoor` has **Unlocked When** (the same list as a gate's Opens When). While locked, the door
  shows no prompt and can't be used. Put a Gate in front of it too, so the player can *see* it's shut.
- Set up already in `PT_02_Fight_A` and `PT_05_Fight_B`: Encounter (2 placeholder Chargers), `Gate_Exit` and
  `Door_Next` both pointing at it. Swap the Chargers for the real lineup.
- **Waves** (several groups one after another in one room):
  - Under the RoomEncounter, make a child object, add **`EncounterWave`**, and put that wave's enemies under it. Enemies
    straight under the RoomEncounter are the first wave. Waves go in hierarchy order (top to bottom).
  - Each later wave is hidden until its turn: when the enemies still up are down to its **Start When Left** (0 = all
    down), it waits its **Delay** (1 s), then its enemies appear one every Ambush Stagger.
  - The room clears only when every wave is down. Splitter halves count with the wave they came from.
  - GameLog **World**: "Encounter: wave 2 of 3 coming in (4 enemies)". F1 near it: waves started / total, next in.
  - Rules: `WaveSchedule` (tests in `WaveScheduleTests`). `ArenaDirector` (Arena_01) is still its own thing.

### Breakable (`Prefabs/World/Breakable` + variants): things you break
Cracked walls, pots, bushes. Hit through its `Hurtbox` (team World), like a switch.
- **Hit Filter** decides what counts, usually by the weapon's ability tag (§6.4): *Only Attacks = Smash* = hammer
  only. Empty = any hit. Ignored hits are logged with the reason ("needs Smash") and say no (smoke puff, shake,
  sound slot: `RejectedHitView`, see HitSwitch).
- **Hits To Break** (per object): counted hits until it breaks. Hits closer than the config's *Rehit Cooldown*
  (0.3 s) count once, so one multi-hit swing can't break a 2-hit wall alone.
- **Broken:** its colliders turn off (**Blockers**, empty = all on the object), the view fades it out.
- **A signal** (ON = broken): a gate or light can listen ("smash the pot, the door opens").
- **Remembered** (WorldId): stays broken when you come back and in the save (checked 2026-11-19: the state goes to
  `GameSession` the moment it breaks, comes back in Awake before anything's Start, the view hides it from the first
  frame, its loot never drops again). Skills never auto-target it.
- **Variants** (prefab variants of `Breakable`; make more the same way):
  - `Breakable_CrackedWall`: Smash, 2 hits. Widen with its X scale.
  - `Breakable_Pot`: any weapon (Cut, Lash, Pierce, Smash), 1 hit. Basic things break to every weapon.
  - `Breakable_Bush`: any weapon, 1 hit. Solid until cut, as in Zelda.
- **Config** `World/Data/Breakable` (shared feel): *Rehit Cooldown*; the look: *Hit Shake Distance / Duration*,
  *Crack Darken* (darker per hit), *Break Pop Scale*, *Break Fade Time*.
- **Breaking:** a debris burst (the `Debris` ParticleSystem child, tinted like the body; edit it in the Inspector) and
  the view's *Break Sound* / *Crack Sound* (empty until the team picks clips; set them per variant).
- **Loot** (`LootDrop` on the prefab + a `LootTable` asset): pots and bushes use `Items/Data/Loot_SmallBreakable`
  (coins: *Coin Chance* 30 %, *Coin Range* 1–3; heart 5 %; ingredients A and C 5 % each). Cracked walls drop nothing
  (no table). Broken-and-remembered objects never drop again. How drops look and land: §9b "Drops". Pots and bushes are
  placed in PT_01, PT_03, PT_04 and PT_06 (§9b, Cooking).
- GameLog **World**: "Pot_1 ignored a hit from Cut: needs Smash", "Breakable_CrackedWall cracked by Smash (1/2)",
  "... broke (hit by Smash, 2/2)". F1 when near: hits taken and what counts.
- Code: `Breakable`, `BreakCounter` (the counting, tested in `BreakCounterTests`), `BreakableView`, `BreakableConfig`.
- **Test room:** `Scenes/Dev/Gym_Weapons` (menu: Weapons Gym). One zone per weapon, each with a reward alcove:
  - **Sword:** two dummies; three bushes (any weapon) block the alcove.
  - **Bow:** a timed Pierce switch far down in the corridor opens the gate for 3 s (`HitSwitch_Bow`). Walking
    there and back is too slow: shoot it.
  - **Whip:** a Lash switch in a walled pocket, 2.3 tiles away: in the whip's reach (2.8), out of the sword's (1.8).
  - **Hammer:** a cracked wall (2 Smash hits) and three pots. **Push station** (bottom right): tap a block onto a
    blocks-only plate (a slam slides past it); slam the other block into a dummy.
  - **Whip pull station** (whip zone): a heal behind a low wall (crack it from below, it flies to you); a block above
    a plate (stand two tiles below the plate, crack the block, it slides down onto the plate).
  Still to come: grappling yourself to posts (once pits exist).

### StoryFlagTrigger: story events with no other source
- Sets one or more story flags. **Set When**: *Room Start* (on load) or *Player Enters* (add a trigger collider).
- Flags are the story's memory (`GameSession`, saved): dialogue, quests and skill unlocks read them; anything
  waiting on a flag reacts as soon as it's set. Nothing needs to poll or "mark dirty" by hand.
- In use: `PT_04_Merchant/Unlock_Pinball` (walk up to the merchant), `Dev_UnlockAllSkills` in each dev gym,
  Arena_01 and Room_Social. GameLog **State**: "Story flag pinball_unlocked set by Unlock_Pinball (Player walked in)".
- Validate Content knows flags set here and by pickups, so it won't call them "never set".

### PushBlock (`Prefabs/World/PushBlock`): the hammer pushes it, the whip pulls it
A crate that moves on the tile grid when hit. **Push Filter** = what pushes it (`Smash` = the hammer).
**Can Be Pulled** + **Pull Filter** = what pulls it (`Lash` = the whip; on in the prefab).
- **Pulled:** toward the puller, snapped to up / down / left / right, sliding until it's **next to them** (or something
  stops it), at *Pull Speed* (12 tiles/s). Only the light crack pulls: the whirl has no direction (*Heavy Hits Pull*
  in the config turns that on). Pulling a block that's already next to you does nothing.
- **Pushed, which way:** away from the hit (the hit's knockback direction), snapped to up / down / left / right.
- **How far:** a **light** hit = **one tile**; a **heavy** (charged) hit = **slides until something stops it**
  (`HitInfo.Heavy`, set for charged weapon moves).
- **What stops it:** anything solid in the next tile: walls (sprite or tile), closed gates, other blocks, breakables,
  soft ground, characters. A push that can't move it shakes it and logs why ("can't move right: Wall in the way").
- **Running into enemies:** a block that has moved at least a tile and runs into an enemy hits it
  (*Impact Damage* 4, *Impact Knockback* 7, from the config; 0 = off). Players are never hurt by blocks.
- **Not remembered:** leaving the room or Retry puts blocks back, so a block puzzle can't get stuck. A gate with
  *Stays Open* keeps the result.
- Pinball and spin bounce off it; the ricochet never targets it; arrows stop on it.
- **Config** `World/Data/PushBlock`: *Nudge Time* (0.22 s for the light hit's one tile) and *Nudge Ease* (the
  shape: steep start = punchy, flat end = soft stop; default fast-out, gentle settle), *Slide Speed* (14), *Max Slide Tiles* (30),
  *Rehit Cooldown* (0.25 s), *Clearance* (how big a gap must be, 0.9 tile), *Impact Damage / Knockback*, and the
  blocked-push shake.
- **Placing:** drop it anywhere; it snaps to the tile it's standing in.
- GameLog **World**: "PushBlock pushed 1 tile(s) right", "slid 4 tile(s) right, stopped by Dummy", "ran into Charger:
  4 damage". F1 near it: its tile, the last push, what pushes it.
- Code: `PushBlock`, `PushRules` (direction / steps / tiles, tested in `PushRulesTests`), `PushBlockView`,
  `PushBlockConfig`. Known limit: it checks the next tile as it enters it, so a character walking into its path
  mid-tile gets shoved rather than stopping it.

### Pullable (`Prefabs/World/Pickup_Pullable`): items the whip yanks to you
A light thing on a `Pullable` component (with a World-team `Hurtbox`): a whip crack (*Pull Filter* = `Lash`) sends it
flying **straight to you**, over walls, ledges and (later) gaps, at *Pull Speed* (14 tiles/s, on the prefab). On an
`ItemPickup` it's then picked up; with a full bag it lands at your feet. Taken pickups stay taken (saved).
- **`Pickup_Pullable`** = a pickup (Small Heal) that's already pullable: drop it in, change its Item. To make any
  other pickup pullable, add `Pullable` and set its Hurtbox team to World.
- GameLog **World**: "Pickup_InPocket pulled by Lash from 2.1 tiles". F1 near it: last pull, what pulls it.
- Code: `Pullable`.

### PressurePlate (`Prefabs/World/PressurePlate`): on while something heavy is on it
A floor plate and a signal (ON = pressed): gates and lights listen to it like a switch.
- **Push blocks** always press it. **Characters Count** (per plate, default on): players and enemies too. Turn it
  off for block puzzles, or the player just stands on it.
- **Release Delay** (0.2 s, config): stays on that long after the weight leaves, so nothing flickers.
- **Press Area** (0.8 of the plate): a block one tile over doesn't press it.
- **Not remembered**, like the blocks on it. Put *Stays Open* on the gate if the result should stick.
- Never in the way (its collider is a trigger). Look: *Up / Down Color*, *Press Depth*.
- GameLog **World**: "Plate pressed (by PushBlock_TapToPlate)", "released". F1 near it: what presses it, what's on it.
- Code: `PressurePlate`, `PlateTimer` (on / release timing, tested in `PlateTimerTests`), `PressurePlateView`,
  `PressurePlateConfig`.

### Pits (`Prefabs/World/Pit`): holes you fall into
- A **Pit** is any trigger collider with the `Pit` component: the prefab is a 2×2 box (scale or resize its collider),
  a Polygon for odd shapes, or put `Pit` on a tilemap with a Tilemap Collider for painted holes.
- **Falling:** a character whose **feet** are over a hole for *Edge Grace* (0.06 s) while grounded drops in: shrinks
  and sinks for *Fall Duration* (0.5 s; `PitFallView`), then:
  - **Player:** back on the **last safe ground** (no hole within *Safe Ground Margin*, 0.6 tiles), **-10 HP**
    (*Player Damage*), then *Respawn Invulnerability* (1 s). Locked and untouchable on the way down (state *Falling*).
  - **Enemies:** gone (defeated, no corpse). Knock them in with the hammer, bait a Charger's charge over one.
    *Enemies Fall* off = enemies ignore pits.
- **Crossing:** a **dodge does not cross** (dodging in drops you). **Ricochet and pinball do**: while launched they're
  airborne (*Crosses Pits* on each skill config; spin is grounded). No jumping, as agreed.
- Enemies **walk around** pits (pathfinding treats them as walls); only charges, lunges and knockback put them in.
- **Numbers:** `World/Data/PitConfig`. Every character prefab has `PitFaller` (*Outcome*: Come Back for the player,
  Defeated for enemies) + `PitFallView` (*End Scale*, *Sink Depth*, *Drop* curve). The boss and dummies have none.
- GameLog **World**: "Player fell into a pit", "climbed back out at (x, y), -10 HP", "Charger is gone (fell in)".
  F1 > Pits: grounded / airborne / falling, number of falls, the safe-ground spot.
- **Test room:** `Scenes/Dev/Gym_World`, bottom-left (`Traversal` object): a 2×3 pit inside `Encounter_Waves`, a
  two-wave fight (2 Chargers behind the pit, then 2 Swarmers + a Shield; not remembered, so it's back every visit).
  Stand across the pit from a Charger to bait its charge in. Top-left: 4 energy shards (one upgrade).
- Not in a playtest room yet. Grappling to posts over pits is still to come.

### Surfaces (`Prefabs/World/Surface_Sticky`, `Surface_Hot`, `Surface_Mat`): special floors
- A **Surface** is any trigger collider with the `Surface` component, like a Pit: the prefabs are scaled squares
  (pivot at the bottom; scale to size), or put `Surface` on a tilemap with a trigger Tilemap Collider.
- **A new kind of floor = a new `SurfaceDefinition` asset** (Create > GarlicGame > World > Surface), no code.
  Grip numbers multiply each character's own tuning, **1 = normal floor**:
  | Field | Affects | Sticky | Hot |
  |---|---|---|---|
  | *Start Grip* | player speeding up | 0.7 | 1 |
  | *Stop Grip* | player stopping | 1.5 | 1 |
  | *Turn Grip* | player turning | 1 | 1 |
  | *Speed Multiplier* | player top speed | 0.55 | 1 |
  | *Knockback Grip* | everyone sliding after a hit (higher = shorter) | 2 | 1 |
  | *Enemy Grip* | enemy start / stop | 1 | 1 |
  | *Enemy Speed* | enemy top speed (charges not slowed) | 0.5 | 1 |
- **Hazard:** *Damage Over Time* + *Reapply Interval*. Standing on the floor re-applies the DoT every interval
  (+1 stack each time, up to its Max Stacks): the longer you stand, the worse the burn; it runs out a few ticks
  after you step off. Hot floor = `World/Data/Burn_HotFloor` (Fire, 1 per 0.5 s per stack, 1.5 s, max 3 stacks).
  Fire-immune characters ignore it. Applied with `Hurtbox.ApplyDamageOverTime` (no hit flash / sound / hitstop).
- **Overlaps:** higher *Priority* wins. The Mat (priority 10, all 1, no hazard) gives normal floor on top of any other.
- **No ice:** tried (low grip everywhere) and removed 2026-11-16: slippery floors fight top-down combat. Puzzle ice
  (slide until a wall) would be a different mechanic.
- **Who feels it:** characters with a `SurfaceContact` (Player, dummies, Charger, Shield, Lobber, Exploder,
  Splitter, Caster). Swarmers fly and the boss stands still: none. Airborne (ricochet / pinball trips) = normal floor.
- **Not affected, on purpose:** dodge, attacks, skills and Charger charges move at their own speed.
- GameLog **World**: "Player stepped onto Surface_Hot (...; burns: Burn_HotFloor every 0.5s)", "back on normal floor".
  *Log Changes* on `SurfaceContact` turns it off per character. F1 > Surface: what you're on, its numbers, burn stacks.
- **Test room:** `Scenes/Dev/Gym_Surfaces` (menu: Surfaces Gym). Left: normal floor + dummy. Middle: sticky pool
  with a dummy and a mat. Right: hot stovetop with a Charger and a Shield (respawn 3 s).
- Code: `Surface`, `SurfaceDefinition`, `SurfaceContact` (+ `.Burning.cs`), `SurfaceRules` (+ `SurfaceGrip`;
  `SurfaceRulesTests`). Hooked into `PlayerMovement`, `KnockbackReceiver`, `EnemyBase.MoveVelocity`.

### Darkness and torches (`Prefabs/World/Torch`)
- Rooms are lit by GameSystems' **Global Light 2D**. A dark room = a scene override on it (Gym_Dark: intensity 0.08,
  blue-grey). The player carries a small light (`Player/Glow`, 0.6, radius 4.5).
- **Torch** = a HitSwitch variant (Stay On: hit once, stays lit, remembered like any switch) + a `Flame` Light2D driven
  by `SignalLight2D` (*On Intensity* 1.2, *Fade Speed*, *Flicker*). `SignalLight2D` works with any signal: a lamp
  that lights when a gate opens, a room that lights when the encounter is cleared.
- **Torches light from fire damage only** (Hit Filter *Only Damage Types = Fire*): a weapon with the fire element
  (§6.4b), any weapon. Plain hits, ricochet, pinball and spin don't (they're never fire): the torch puffs smoke and
  shakes instead. Burn ticks don't count either. The torches in `Gym_Dark` follow the prefab, so they now need fire
  too.
- Hit flashes and outlines ignore lighting on purpose, so they stay readable in the dark. Enemy ground warnings are
  unlit too.
- **Test room:** `Scenes/Dev/Gym_Dark` (menu: Dark Gym): five torches, Charger, Lobber, Caster, Swarmer.
  The question to answer: can you still read the enemies' wind-ups?
- **Test room:** `Scenes/Dev/Gym_Upgrades` (menu: Upgrades Gym), dim (light 0.3): the upgrade station and 8 material
  pickups (32, enough for every weapon to tier 3) top left; you start with the sword, bow / hammer / whip pickups and
  the fire element bottom left; a training dummy and an armored dummy (armor 10) in the middle; top right two fire-only
  torches open a gate to a coin; bottom right a hammer-only window (cracked wall, 2 Smash hits) hides a coin.

### Wind (`Prefabs/World/GustZone`): gusts that push
- A **GustZone** is an area (its trigger collider; resize the Box Collider 2D) with a *Direction* and a
  `GustConfig` asset. It loops **Calm -> Warning -> Blowing**: the warning is streaks with no push, so you can brace.
  *Cycle Offset* shifts one zone's timing so neighbours don't gust together.
- `GustConfig` (`World/Data/Gust_Freezer`: gusts; `Gust_Draft`: steady): *Push Speed* (tiles/s at full strength;
  the player walks at 5), *Use Weight*, *Pushes Players / Enemies*, *Always On*, and the cycle (*Calm* 2.5,
  *Warning* 0.8, *Blow* 1.5, *Ramp In* 0.2, *Ramp Out* 0.3 s).
- **Who gets pushed:** characters with a `WindReceiver` (Player, dummies, every enemy but the boss; Swarmers too).
  Push × the character's **knockback weight** (CombatantStats): light things blow further. Not while falling into a
  pit, airborne (ricochet / pinball trips) or dead.
- **How:** the push is added after everyone's own movement each physics step and taken back off after, so walking,
  dodges and charges all just get carried. Walls stop it cleanly (no bounce back).
- Blowing enemies into **pits** works (they fall as usual). Watch out: the player's comeback spot (last safe ground)
  can be upwind of a pit and get blown back in; *Safe Ground Margin* on `PitConfig` is the knob.
- Drawn by `GustZoneView`: streak particles fitted to the area, density and speed per phase (fields on the view).
- GameLog **World**: "Gust_Down gust: 4 tiles/s toward (0.0, -1.0) for 1.5s". F1: Wind (your push) and the
  nearby zone (phase, time to next).
- **Test room:** `Scenes/Dev/Gym_Wind` (menu: Wind Gym): a big zone blowing down in gusts toward a row of pits,
  a steady draft bottom-left, a dummy, a Swarmer (light), Charger and Shield (heavy), respawn 3 s.
- Not yet: lobbed shots / bolts / ricochet aren't blown; no sound slot.
- Code: `GustZone`, `GustConfig`, `WindReceiver`, `WindRules` (cycle + push removal; `WindRulesTests`),
  `Views/GustZoneView`.

### SoftGround (`Prefabs/World/SoftGround`, `SoftGround_Sealing`): dirt the spin drills through
- A **tilemap of quarter-tile dirt cells**, solid to everything (walking, dodging, enemies, the ricochet's curve, the
  pinball, which banks off it), except the **spin, which digs a round tunnel** through it (§6.12, Drilling).
- **Painting:** drop a SoftGround prefab in the room, select its `Ground` child, and paint with the **SoftGround** Tile
  Palette (`World/Graphics/Palettes/SoftGround`; open Window > 2D > Tile Palette). The box-fill tool is quickest. Keep the Grid
  at its 0.25 cell size, with no rotation or scale.
- **Two kinds** (config assets in `World/Data/`):
  - **SoftGround**: stays dug (`Regrow After` -1).
  - **SoftGround_Sealing**: each cell fills back in **1.2 s after you last passed through it**, so the tunnel closes
    behind you. Stop or slow down and it catches up: a dig maze is a speed run. It never closes on anyone standing
    in it (retries every `Regrow Retry`). A ghost of the dirt fades in over the last `Warn Before` (0.5 s), so you
    see it closing.
  - For a new kind (faster seal, say), duplicate a config, change it, and put it in that patch's Config slot.
- Digging sprays dirt specks (`SoftGroundView`). Colour and amount are in the config.
- **Not saved:** dug holes come back when the scene reloads.
- **Trap to design around:** if your spin runs out deep in sealing ground, you're left in a pocket and need the energy
  for another spin to get out. Short mazes, a whip-friendly length, or a refill just before the maze avoid it.
- GameLog **World**: `Ground being dug (fills back in 1.2s after you pass)`, `Ground sealed back up (84 cells grew back
  1.2s after being dug)`. F1 (near the player): cells dug, waiting to regrow.
- **Test room:** `Scenes/Dev/Gym_Dig` (menu: Dig Gym). On the left, dirt that stays dug with a switch buried in it.
  On the right, a wall of sealing dirt with a switch on the far side. Through the doorway past that switch, the
  **gate race** (`Race_GateRace`): hit `Race_StartSwitch`, spin through sealing dirt with rocks in it, and get under
  `Race_Gate` before it shuts. A Trinket waits behind the gate, once. The knob: `World/Data/HitSwitch_Race` →
  *Timed Duration* (3.5 s). Repaint the dirt and rocks freely.
- **Dirt challenges (races, slaloms, dives)** need no code:
  - a **Timed** HitSwitch with its own config (duplicate `HitSwitch` so its timer doesn't change every switch),
  - a Gate with **Stays Open off** listening to it,
  - **sealing** dirt between them (dirt that stays dug leaves the tunnel there for the next try),
  - an `ItemPickup` behind the gate (taken once, remembered).
  Keep courses short enough for one spin plus a whip or two, or put an energy source before the start.
- **Timed challenges with a clock, best time and coins** (`Prefabs/World/TimedChallenge`): place it as the **finish
  line** (its box), set **Start Signal** to the race's start switch, and **Time Limit** to match (seconds).
  - Hitting the start switch starts the clock; the HUD shows "Dig race 0:07.3  best 0:05.9" at the top (red under
    5 s, `ChallengeTimerView` on the UIRoot HUD). Reach the box in time: notice with your time, **Coin Reward** (10) on
    the first clear (*Reward Every Clear* to pay every time), and the challenge turns ON (remembered), so a gate or a
    chest can listen. Time runs out: "time's up", try again.
  - **Best time** is saved per challenge (in the world state, as milliseconds; no save change). *Display Name* is
    what the HUD calls it. The clock is game time: pause and hitstop stop it.
  - GameLog **World**: started / cleared in 0:07.3 (new best) / failed. F1 near it: running, time left, best.
  - In `Gym_Dig`: `Race_Finish` just past `Race_Gate` (3.5 s = the race switch's timer, 10 coins). Still to do: one
    on the playtest route's dig challenge. Rules: `ChallengeRules` (tested).
- Code: `SoftGround` (carve, regrow), `SoftGroundRules` + `RegrowQueue` (the maths, tests in `SoftGroundTests`),
  `SoftGroundView`, `SoftGroundConfig`. Anything can dig with `SoftGround.CarveEverywhere(point, radius)`. An
  explosion that blows holes would be one line in `Blast`.

### Remembered state (WorldId, GameSession, save version 3)
- Every signal has a **`WorldId`**: a permanent id, filled in automatically in the editor. Duplicating (Ctrl+D) gives
  the copy a new one. Never edit it: a changed id means the save no longer recognises the object.
- **Remember** (on each signal, default on): its state is kept in `GameSession` across scene loads and in the save
  file, and put back when the scene loads (before anything's Start, with no animation).
- These are never remembered, by design:
  - timed switches (they'd come back on forever)
  - gates and groups that don't stay open (they're rebuilt from their switches)
- Save file **version 3** adds the world states. Older saves load fine, with every switch and gate as placed.
- Objects placed at runtime have no id and aren't remembered.

### Seeing it
- GameLog category **World**: `Switch_A1 ON (hit by Ricochet, 4s)`, `Gate_A opened (3/3 on, needs all)`,
  `Switch_B ignored a hit from Basic: needs Pinball`, `Gate_A restored ON`.
- **F1**: the 4 world objects nearest the player (within 8 tiles) are listed under the player's live values, with
  their state, mode, filter, what a gate is waiting for, and whether the ricochet may pick a switch right now.

### Making a puzzle
1. Drop `HitSwitch` prefabs and a `Gate` prefab in the room.
2. On the gate, add the switches to **Opens When** and pick All / Any / At Least.
3. Set each switch's **Mode** and **Hit Filter**.
4. Optional: a `SignalLight` per switch, with its **Signal** slot pointing at that switch.
5. For a harder (or easier) timed puzzle, duplicate `World/Data/HitSwitch`, change Timed Duration and put
   the new asset in those switches' Config slot.

## 10. Camera and visibility

### Resolution
640×360 reference resolution at 32 pixels per tile (Pixel Perfect Camera) → 20 × 11.25 tiles visible. Scales cleanly
to 720p, 1080p, 1440p and 4K. The world feels big through **rooms larger than the screen** and a **follow camera**,
not by zooming out.

### Setup (inside the GameSystems prefab)
- **Main Camera:** Camera (orthographic) + **Pixel Perfect Camera** + **CinemachineBrain**.
- **Follow Camera (Cinemachine):** CinemachineCamera + CinemachinePositionComposer (follow) + CinemachineConfiner2D
  (keeps the view inside the room) + CinemachinePixelPerfect + **GameCamera**.
- **CameraBounds:** a trigger BoxCollider2D around each room (walls included) used by the confiner.

### GameCamera + CameraConfig
`GameCamera` follows the player automatically and pushes `CameraConfig` values into the Cinemachine components.
In the Editor it re-applies every frame, so config edits show up live. **Edit `CameraConfig`, not the Cinemachine
components** — GameCamera overwrites those fields.

| CameraConfig field | Effect |
|---|---|
| Follow Damping | 0 = locked to the player; higher = lazier camera |
| Dead Zone | How far (fraction of the screen) you move before the camera follows |
| Lookahead Time / Smoothing | Shift the view toward where you're heading (0 = off). 0.15 / 12 since 2026-10-28 |
| Edge Damping / Edge Slowing Distance | How the camera behaves at the room edges |
| Pixel Snapping | Fixes shimmering pixel art. Upscale Render Texture is steadiest; Snap Sprites To Pixels (the asset's current value) moves in visible pixel steps; None is smoothest but can shimmer |
| Reference Resolution | How much world fits on screen, in pixels. Tiles visible = this divided by 32. 640x360 = 20 x 11.25 tiles; bigger = zoomed out |
| Window Fit | What happens when the window is not a whole multiple of the reference resolution. **Fixed View** (default since 2026-10-28): always exactly the reference view, scaled to fit (whole-number upscale, then the Pixel Perfect Camera's Retro AA smoothing), bars only if the window's shape differs — the game looks the same at any window size. **Fill Window**: razor-sharp, but shows more world (everything smaller) when the window is just under a multiple — e.g. a laptop's Game view. **Black Bars**: the exact view at a whole-number zoom, bars around it |

`GameCamera.SetRoomBounds(collider)` exists for switching rooms later. The F1 overlay's **Display** block shows the
window size, fit mode, how many tiles are in view and the pixel zoom — check it when the picture looks too small or soft.

**Test in a fullscreen build** when judging how the game looks: the editor's Game view is an awkward size. vSync is on
in every quality level (no tearing).

### Lighting, shadows and post-processing
- **Sprites use `Sprite-Lit-Default`**, so 2D lights affect them (characters, enemies, NPCs, room tiles). Line effects
  (rings, previews, telegraphs) stay **unlit on purpose** so feedback reads in any light.
- **Global Light 2D** on the GameSystems prefab: intensity 0.75, slightly warm. Darker = moodier rooms; 1 and white =
  the old flat look.
- **Player glow**: a Point Light 2D on the Player prefab (`Glow`: intensity 0.6, radius 4.5 tiles), so you're always a
  little lit. Rooms can add their own lights (torches, windows) — place them in the room.
- **Blob shadows**: every character prefab has a `Shadow` child (soft ellipse, `World/Graphics/Greybox/ShadowBlob.png`, black at
  50%) on the root, so it stays on the ground while the body hops and squashes, and scales with the character's Size.
  (The Boss has none yet: its body is built differently.)
- **Post-processing**: a global Volume (`Post Processing` on GameSystems) using `Camera/Data/
  GamePostProcessing`: Vignette 0.25, Bloom (threshold 0.9, intensity 0.35 — only bright things glow), Color
  Adjustments (contrast +8, saturation +6). Edit the profile asset to tune; the Main Camera has post-processing on.
- **Screen shake**: `CombatFeedbackConfig` (shake per hit type, duration, directionality), sent through `CameraShake`
  (a Cinemachine impulse; anything can kick the camera with it). Shakes are in tiles, and one pixel is about 0.03
  tiles, so anything smaller can't be seen. *Shake On Enemy Hit* is **0.1** (about 3 px). It was 0.04, barely one
  pixel, which made ordinary hits' freeze-frames feel like lag.
- **Hit shudder** (`CombatFeedbackConfig`, *Hit Shudder*): the character you hit jolts back and forth along the hit
  during the freeze-frame.
  - *Shudder Amount* 0.09 tiles, dying away over *Shudder Time* 0.14 s, one jolt per *Shudder Period* 0.03 s.
  - It runs on real time, so it plays *during* the freeze. That's what makes a freeze read as impact: the world holds
    still while the struck body keeps moving.
  - Only the body sprite (`Visual/Body`) moves, never the character. Scaled by hit size like the shake.

### Camera moves: zoom-ins and leans (`CameraEffects`)
Short camera moves on top of the follow. Anything may **ask** through `CameraEffects`, and only **GameCamera applies**
them, the way only HitStop sets the game speed:
- **Hold**: "while I'm doing this, zoom to x1.1 and lean 1 tile that way" (asked every frame, released after). Several
  can hold at once; the latest wins.
- **Punch**: "zoom in 5% right now and spring back over 0.15 s", on top of the hold.

Zoom only goes **in** (1 = normal, never out: the room should feel big). It works by rendering fewer world pixels and
letting the upscale fill the window, so it's **smooth only with Window Fit = Fixed View** (the default). Fill Window
and Black Bars can only zoom in whole-pixel steps, so small zooms do nothing there. The F1 **Display** block shows the
current zoom, the lean and who's holding the camera. Today the ricochet uses it (`RicochetCameraView`, §6.10).
Tests: `CameraEffectsTests`.
**Update order:** everyone asks in `LateUpdate` (order 0), `GameCamera` applies at order 50, and Cinemachine's
brain moves the camera at 100, so a request shows the same frame. This is the only script with a set order: the
rest doesn't depend on order (the player's actions take turns through `PlayerStateController`; views draw in
`LateUpdate` after gameplay's `Update`).

### OcclusionFade
**Not used right now** (2026-11-05: removed from the Boss prefab; a tester found the see-through boss confusing, and
PT_07's boss now stands against the top wall so there's no "behind"). The script stays for tall props later.
Was on tall things (the boss). When the player's body overlaps the sprite **and** the player's feet are above the sprite's
base (i.e. behind it in top-down sorting), the sprite fades to `Faded Alpha`. Only touches alpha, in `LateUpdate`, so
it coexists with hit flashes and colour tells.

---

## 11. Sizes and proportions

### The size ladder (also in CLAUDE.md)
1 tile = 32 px floor tile. Characters get clearly different sizes and the boss dwarfs the player.

| Thing | Size (tiles) |
|---|---|
| Player | **1.2** (~38 px tall, ~11% of screen height — chosen after playtesting) |
| Enemies | being re-tuned relative to the 1.2 player (adds smaller than the player, regulars around/above it) |
| Boss body | several times the player's height; currently 7 × 8, solid base 2.5 tall |
| Enemy gym room / Boss gym room | 40 × 24 / 36 × 28 interior (32 × 20 is the smallest the enemy gym layout fits) |

For scale: a character's share of screen height = size ÷ 11.25 (tiles visible vertically).

All of these live in **`World/Data/GreyboxProportions`** (the sizes the existing rooms were laid out with;
rooms are now edited by hand, so changing it doesn't move anything already placed).

### How sizing works in code
- A character's size is its **root Transform scale** (keep X = Y). Colliders and child sprites follow automatically.
- Code that places things relative to a body uses **`BodyScale`**:
  - `BodyScale.PointAboveFeet(transform, 0.5f)` → the body center, whatever the scale.
  - `BodyScale.Size(transform)` → the scale multiplier.
  - `BodyScale.SetWorldSize(child, size)` → size a child visual in world tiles regardless of parent scale.
- Body-relative numbers in code (`bodyCenterHeight = 0.5`, shield bar size, facing marker offset) are written for a
  1-tile body and multiplied by scale. **Never hardcode "the body is 1 tile tall".**
- Attack **ranges in configs are in world tiles** and do **not** scale with the character. If you shrink the player,
  shrink `Reach` / `Width` / cone ranges to match.
- Sprites: pivot **bottom-center** (feet), Point filter, no compression, PPU 32 (via the texture import preset).
  Transparency sort is by Y (Custom Axis 0,1,0) — lower on screen draws in front.

---

## 12. Scenes and prefabs: building the game

Every scene is built **by hand in Unity, from prefabs**. Nothing is generated: what you see in a scene is what you
saved. (Early on, test scenes were generated by "Build ..." menus; those are gone.)

### Prefabs (`Assets/_Project/Prefabs/`)
| Folder | Prefabs | Notes |
|---|---|---|
| `Characters/` | **Player**, TrainingDummy, DummyAttacker | The Player has every action, skill, view, inventory and wallet on it |
| `Enemies/` | **Charger, Shield, Lobber, Exploder, Swarmer, Splitter (+ Splitter_Small variant), Caster (+ CasterBolt art), Boss** | Art + animations on each; the boss's Room Bounds link is set per room |
| `NPCs/` | **Villager, Guard, Merchant** | Each with its Speaker (name + portrait) and dialogue / shop stock |
| `World/` | **RoomTiles**, HitSwitch, Gate, SignalLight, RoomEncounter, SoftGround, SoftGround_Sealing, Breakable (+ _CrackedWall, _Pot, _Bush), PushBlock, PressurePlate, Pickup_Pullable | RoomTiles = paintable floor + walls (below); the rest in §9c |
| `Systems/` | **GameSystems** | Main Camera (Audio Listener — the game's "ears", pause, quest journal, Game Over, combat feedback, damage numbers, combat sounds, F1 overlay, pixel-perfect) + the Cinemachine follow camera. Exactly one per scene. |

- **Change something for every room:** open the prefab (double-click it) and edit it there.
- **Change something for one room only:** edit the instance in that scene. Unity shows it as a bold *override*; the
  Overrides dropdown at the top of the Inspector can apply it to the prefab or revert it.
- **New enemy type:** duplicate the closest enemy prefab (or make a Prefab Variant of it) and swap its config and art.

### Making a new room
1. **File > New Scene**, save it in `Scenes/Rooms/`.
2. Build floor and walls: drop in `Prefabs/World/RoomTiles` and paint them (below), or use sprites with a
   `BoxCollider2D`. Add an object with a `BoxCollider2D` set to **Is Trigger** covering the playable area: that's
   the camera's room bounds. Put sprite walls on physics layer **World** and the bounds on **Sensor**, and give every
   sprite a sorting layer (floor = Ground, walls = World). Layers are explained below.
3. Drag in **GameSystems**, and set its Follow Camera's `GameCamera` → **Room Bounds** to that collider.
4. Drag in the **Player**, enemies, NPCs, doors (`SceneDoor`) and arrival points (`SceneEntry`).
5. Add the scene to **File > Build Profiles > Scene List**, and to the `SceneCatalog` asset if it should appear in the
   main menu.

### Painting rooms with tiles
- **Set up:** drag `Prefabs/World/RoomTiles` into the room (one per room is enough). It has two layers:
  - **Floor**: no collision, draws under everything.
  - **Walls**: solid. Its tiles merge into one collider, so the pinball and spin bounce cleanly along long walls
    (no seams between tiles). Each wall tile depth-sorts with characters, like the sprite walls.
- **Paint:** open **Window > 2D > Tile Palette** and pick the **Greybox** palette: Floor and Floor Alt (bottom row),
  Wall and Wall Dark (top row). Pick the layer to paint on in the palette's **Active Tilemap** dropdown (or select
  `Floor` / `Walls` in the Hierarchy). A wall tile painted on Floor looks like a wall but **doesn't block**. The
  box-fill tool is quickest; the eraser removes tiles.
- **Grid:** 1 cell = 1 tile. Keep `RoomTiles` at scale 1, no rotation.
- **Placeholder art:** one white square (`World/Graphics/Tiles/GreyboxTile.png`) tinted per tile. To restyle, change a
  tile's Sprite or Color in `World/Graphics/Tiles/`. Every room using it updates.
- **Real art later:** the 2D Tilemap Extras package is already installed, so walls can become **Rule Tiles** (pick
  corner and edge pieces automatically) once there's a tileset to cut up. Not set up yet: it depends on how the art
  is drawn.
- Sprite walls and tile walls work together; a room can mix both. Example: the race annex in `Scenes/Dev/Gym_Dig`.
- **For code:** tile walls carry a **static** Rigidbody2D (needed to merge the collider). Code asking "is a character
  standing here?" must ignore static bodies, as `Gate` and `SoftGround` do.

### Layers: physics and sorting
Two separate things, both set in the Inspector. **Validate Content** warns about anything left on Default.

**Physics layer** (top of the Inspector, "Layer"): what kind of thing a collider is. Set it on **every** object in
a prefab, children too: a child doesn't follow its parent. Code uses `PhysicsLayers` (`Core/Scripts`), never a number.

| # | Layer | What goes on it |
|---|---|---|
| 6 | World | walls (sprite or tile), gates, push blocks, breakables, switches, torches, stoves, stations, soft ground |
| 7 | Player | the Player prefab, every child |
| 8 | Enemy | enemies, the boss, training dummies, the dummy attacker |
| 9 | NPC | villagers, guards, merchants |
| 10 | Projectile | arrows, bolts (+ CasterBolt art), lobbed shots, the gather vortex (all made in code) |
| 11 | Pickup | coins, hearts, items on the ground, pullables, rewards |
| 12 | Sensor | trigger-only areas: pits, surfaces, wind, pressure plates, timed challenges, encounters, doors, story triggers, camera bounds |

- Stays on **Default**: GameSystems (the camera only reads post-processing **Volumes** on Default) and the UI.
- **Collision matrix** (Project Settings > Physics 2D > Layer Collision Matrix): which pairs touch, meaning bodies
  blocking each other and trigger / collision calls. Everything touches except the pairs below (2026-11-20):

  | Pair off | What it means |
  |---|---|
  | Sensor × Enemy | enemies crossing encounter / story / door areas no longer call them (they only ever wanted players) |
  | Sensor × Sensor, World, NPC, Pickup, Projectile | nothing listened; tidier |
  | Pickup × NPC, Pickup × Pickup | nothing listened |
  | Pickup × Enemy | enemies no longer set off coin / heart triggers, and **walk through the solid weapon / element pickups** |

  Must stay on: Player × World / Enemy / NPC / Pickup / Sensor, Enemy × World / Enemy / NPC. `LayerSetupTests` checks
  both lists. A new Sensor or Pickup that needs enemies, NPCs or pickups to enter it won't hear them: use a query, or
  turn the pair back on and fix the test.
- **The matrix never affects queries** (`OverlapBox`, `Raycast`...). Queries skip layers with a mask instead:
  `PhysicsLayers.Mask(...)`, `AllExcept(...)`, `Filter(mask, triggers)`, and the shared `PlayersFilter`. Masked so
  far: `HitScan` (every attack overlap skips Sensor + Projectile), coin and heart "already standing on it" checks
  (Player), the timed challenge finish line (Player), soft ground regrowth (Player + Enemy). The rest still see every
  layer and filter by hand (`Docs/plans/LAYER_MASKS_PROPOSAL.md`, rows 6–19).
- Known gap: enemy pathfinding (`RoomNavigation`) and line-of-sight (`Scenery`) are queries, so they still count the
  solid weapon / element pickups as walls. Enemies can cross one when pushed or charging, but still path around it.
- A Hurtbox must have a collider that is **not** on Sensor or Projectile, or no attack finds it.
- One object, two jobs: NPCs carry a solid body and a talk-range trigger on the same object (layer NPC); the boss
  carries a solid and a trigger (Enemy). Split them onto children before turning NPC or Enemy pairs off.

**Sorting layer** (on each SpriteRenderer / TilemapRenderer / particle renderer, "Sorting Layer"): what draws on top.
Unity draws by sorting layer first, then **Order in Layer**, then by height on screen (only matters within one layer
and order, which is how characters and walls overlap on World). Bottom to top:

| Sorting layer | What's on it | Order in Layer used today |
|---|---|---|
| Default | nothing. Anything left here draws **under the floor** | — |
| Ground | the floor (tiles or the floor sprite) | -100 |
| Ground Detail | on the floor: surfaces -97 / -96, pits -95, plates and challenge marks -90, door marks -10, ground warnings -2 / -1, shadows -1 | -99 … -1 |
| World | sorted by height: characters (their `Visual` Sorting Group), walls, props, pickups, corpses, soft ground (+1 for its closing ghosts), the facing pointer (inside the group) | 0 … 1 |
| Overhead | for things over characters: roofs, tree tops. **Empty for now** | — |
| Effects | over everything: enemy telegraph lines 5–9, the weapon swing 10, guard arc and ricochet path / ghost 11, skill lines 12–14, sparks 15, bolts and lobbed shots 20, boss meteors 25, boss immune ring 30, breakable debris 50, wind streaks 60 | 5 … 60 |

- Every renderer kept its Order in Layer when the layers were added, so the picture is the same as before.
- **Lights:** a 2D light only lights the sorting layers it targets. The global light (GameSystems), the Player's glow
  and the Torch flame target all six. A new light: set its *Target Sorting Layers* to **All**, or that layer goes dark.
- Code that makes renderers sets a layer with `SortingLayers` (`Core/Scripts`). Copies follow the original: corpses
  take their body's group, soft-ground ghosts their tilemap, ricochet afterimages the body (World, just behind it).
- Overlay UI (the Canvas, `CrtOverlay`) doesn't use sorting layers.

### Scenes
- `Scenes/Rooms/` — the game's levels: `Arena_01`, `Room_Social`.
- `Scenes/Rooms/Playtest/` — the playtest demo, one scene per beat (`PT_00_Intro` … `PT_07_Boss`), linked in
  order: each has `Entry_Start` on the left and `Door_Next` to the next room. Started from the menu's **Playtest**.
  Retry after a death reloads the current room, so every beat is its own checkpoint. What each room is for and
  what's still missing: `Docs/plans/PLAYTEST_PLAN.md`.
  - **Built out as a greybox demo** (all text is placeholder, marked `[PLACEHOLDER]` where it stands in for the team's):
    - **Intro:** a Guide NPC with welcome lines.
    - **Tutorial:** four sign NPCs for attack, weapons, defend and skills; three dummies; a dummy attacker for guard
      practice; and a 1-Charger encounter that locks the exit.
    - **Fight A:** 2 Chargers + 2 Swarmers. **Fight B:** 2 Chargers + Lobber + Shield.
    - **Puzzle A:** three timed switches + lamps → exit gate (one ricochet can chain them).
    - **Merchant:** the Merchant + a sign.
    - **Puzzle B:** a pinball-only switch → exit gate, plus a band of sealing dirt in front of the exit to spin
      through.
    - **Boss:** the Boss under an `ArenaDirector` whose victory prompt says "Thanks for playing!" (Victory Title).
  - Each built room has an empty `Demo` object (marks it as built). Rebuild a room by hand however you like.

### Options (player settings): accessibility first
**Options** is on the pause menu and the main menu (`OptionsMenu`, canvas UI: tabs, sliders, checkboxes, button
remapping; what each tab holds is `OptionsMenu.Rows.cs`, add a setting there). Settings belong to whoever
is playing, so they're remembered on that computer (`PlayerOptions`, PlayerPrefs), not in the save file. They're
written to disk when the screen closes.

| Tab | Setting | What it does (who reads it) |
|---|---|---|
| Gameplay | Aim assist | Off / Controller only (default) / Always (`PlayerAttack`) |
| | Screen shake 0–100% | scales every camera kick (`CameraShake`, the one place all shakes go through) |
| | Camera motion 0–100% | scales skill zooms, punches and leans (`GameCamera`) |
| | Reduce flashing | softer hit flashes (`HitFlash`), weaker bullet-time screen effect |
| Audio | Master / Effects / Music | multiply on top of `SoundSettings`' own levels (`SoundPlayer`). Music is stored; the game has none yet |
| Video | Fullscreen, VSync | applied at once and on start (builds only for fullscreen). Fullscreen always uses the monitor's own size, so pixel art stays crisp |
| | Window size | size of the window when not fullscreen: 640x360, 1280x720, 1920x1080... (whole multiples, so pixels stay even), only sizes smaller than the monitor. Default = the largest that fits. Rules in `DisplayResolutions` (tested); builds only |
| | CRT filter + strength | a shader that draws the game like an old TV (below). Off by default |
| Controls | every button | `ControlRemapping`, below |

- **Remapping:** click a button, press the new key. Esc cancels (View / Share / Minus on a gamepad), and after ten
  seconds of nothing it cancels by itself.
  - Picking a key another button already uses **swaps** them, so two actions never share a key by accident.
  - Keyboard / mouse and gamepad are separate columns, so changing one never breaks the other.
  - Uses the Input System's rebinding: the binding asset is untouched, and the changes are saved overrides
    (PlayerPrefs) put back on start. *Reset controls* restores the defaults.
  - Covers Move (each direction), Attack, Dodge, Guard, Interact, Ricochet, Pinball, Spin, and previous / next weapon.
- **The CRT filter is a shader** that runs on the full-size screen after the pixel-art upscale, so the TV lines stay
  thin and sharp at any window size. Menus are drawn after it and stay crisp.
  - Effects: curved glass, a dark line between every game-pixel row (scanlines), a faint RGB grille, a soft glow,
    colour fringe at the edges and a darker border (vignette).
  - **To tune the look:** `Core/Resources/CrtSettings` (curvature, scanlines, mask, glow, vignette, colour fringe). The
    player's *CRT strength* slider scales all of them, so 100% is exactly what that asset says.
  - Parts: the shader is `UI/Graphics/CRT.shader` (+ `CRT.mat`). `CrtRendererFeature` (the "CRT Filter" entry on
    `Assets/Settings/Renderer2D`) runs it. `CrtOverlay` passes the settings and the option to the shader every frame.
  - If the picture ever comes out upside down on a new platform, the flip in `CrtRendererFeature` is the place to look.
- **Gameplay screen effects** (`ScreenEffectsRendererFeature`, the "Screen Effects" entry on `Renderer2D`, shader
  `UI/Graphics/ScreenEffects.shader`). Runs on the 640x360 picture *before* the upscale (chunky like the art), only
  while something is showing; the CRT still goes on top.
  - **Low health edge** (`LowHealthView` on the Player): below *Threshold* (30%) the screen edge darkens, stronger as
    health drops, pulsing like a heartbeat (*Pulse Rate*, *Pulse Depth*; Reduce Flashing = steady). Off when dead.
  - **Bullet-time focus** (`RicochetFocusView` on the Player): during a fight chain everything dims and greys except
    a circle around the garlic and one around its next target (*Garlic Radius*, *Target Padding*, fades; *In Puzzles*
    off by default).
  - Look of both: `UI/Data/ScreenEffectsSettings` (edge colour / size / softness; focus dim, grey, tint, softness).
  - Views report to `ScreenEffects` (per player, strongest wins), the feature draws. F1: *Low health warning*,
    *Ricochet focus*.
  - On screens that aren't 16:9 (MacBooks, Steam Deck) the game sits inside black bars; the CRT draws inside the same
    rectangle, so it never stretches the picture.
- Design numbers stay in the config assets. Options only scale them, so 100% = exactly what the team tuned.

### Builds: profiles and debug tools
- **File > Build Profiles** has three profiles per platform (`Assets/Settings/Build Profiles`):
  - **Development:** a dev build, every scene.
  - **Playtest Internal:** a release build that keeps the debug tools (scripting define `GARLIC_DEBUG_TOOLS`),
    every scene.
  - **Playtest Public:** a release build with no debug tools; only the main menu + the playtest rooms.
  - Select a profile, **Switch Profile**, **Build**, and pick a folder under `Builds/` (git ignores it).
- **New platform** (e.g. on the Windows PC): **GarlicGame > Build > Create Build Profiles** makes the same three for
  the platform the Editor is set to. Needs that platform's build module (Unity Hub > Installs > Add modules).
- **Debug tools** (F1 overlay, F2 debug text, F3 auto-perfect cheat, quick save / load keys, the arena's R restart)
  only work when `DebugTools.Allowed`: in the Editor, Development builds, and Playtest Internal. Never in Playtest Public.
- **F3 auto-perfect** (`DebugTools.AutoPerfect`, key on `DebugOverlay`): every ricochet timed press is dead on the
  beat: PERFECT in fights, HIT in puzzle segments; your own presses are ignored. "AUTO-PERFECT (F3)" shows at the top of the
  screen while on; toggles are logged (Timing). Not saved, and off at every Play start. For testing long chains,
  energy, and the late, fast beats. The ricochet reads one property, `PlayerRicochetSkill.AutoPerfect` = this cheat
  **or** the Auto-Perfect brew's buff; the buff works in every build (§9b Buffs).
- The main menu only lists scenes the build actually contains, so the public build doesn't show the gyms.
- `Scenes/Dev/` — sandboxes for testing, kept by hand: `Gym_Movement` (dummies), `Gym_Enemies` (encounter groups —
  toggle one at a time in the Hierarchy), `Gym_Boss`. In these the Player is overridden to **refill health** on death.
- `Scenes/MainMenu` — the front end (§12.3).

### 12.1 The arena (`Arena_01` + `ArenaDirector`)
The vertical slice's actual fight, and the template for real rooms later.

- **Room:** 44 × 28 tiles (about 2× the screen each way). Cover and sight-line blockers in the lower half, small
  pillars only in the upper half so the boss's attacks stay readable, open middle.
- **Layout:** player starts at the bottom; the boss sits in the upper half, visible and asleep from the start;
  six spawn points around the edges.
- **`ArenaDirector`** runs the fight:
  - Waits `Start Delay`, then plays each **wave**: it spawns the wave's enemies one every `Spawn Stagger` seconds at
    spawn points (skipping any within `Min Spawn Distance From Player`), then waits until **every enemy in the wave is
    dead**, pauses for `Time Between Waves`, and starts the next.
  - After the last wave it waits `Delay Before Boss`, switches the boss on, and the fight ends when the boss dies.
  - Spawned enemies **stay dead** (their prefabs have respawn off); the director cleans them up.
  - On-screen banner shows the wave name, how many enemies are left, and VICTORY. **Press R to restart the arena.**
- **Default waves:** 1) two Chargers, 2) Lobber + Shield, 3) all three. Edit them in the Inspector on the
  `ArenaDirector` object (each wave is a label, a list of prefab + count entries, and an optional extra delay).
- **Enemy prefabs:** spawned from `Prefabs/Enemies/`. Edit the prefab to change every spawned copy.


### 12.2 The social room (`Room_Social`)
A 24 x 16 room with no enemies, for trying the non-combat systems (§9b):

- **You start with** a couple of consumables and some material. No coins since 2026-11-17 (*Starting Coins* 0 on
  the Player prefab's `Wallet`); earn them from drops.
- **An NPC** with a few lines: press Interact repeatedly to read them.
- **A merchant**: Interact to open the shop, buy from the stock list, sell anything tradeable from your bag,
  Interact again (or the Close button) to leave.
- **Three pickups** on the floor: two you take with Interact, one that is picked up just by walking over it.
- **Tab** opens the inventory: use consumables (they heal), drop items back onto the floor.

Controls here: **E** = interact, **Tab** = inventory.


### 12.3 Main menu, pausing and moving between scenes
The gyms and rooms are separate scenes; these tie them into one runnable game.

- **`Scenes/MainMenu`** (`MainMenuScreen`, the scene's UIRoot *Start Screen*; Pause / Bag / Journal are empty there):
  Continue (if saved), a button per scene with its description from the **`SceneCatalog`** asset, Options, Quit.
  Adding a room later is a new entry in that asset plus a scene in the build list - no code change.
- **Pause** (`PauseScreen`, Esc / Start, canvas UI below): Resume / Options / Save / Load / Restart room / Main menu /
  Quit.
- **Saving is crash-safe** (`SaveFileStore`, tested): the save is written to `save_slot1.json.tmp`, then swapped in;
  the previous save is kept as `save_slot1.json.bak`. If the main file can't be read, Load uses the backup (warning
  in the Console). Items that don't fit the bag on load are named in a warning instead of vanishing silently.

### Canvas UI (menus that scale and work on a gamepad)
The new menus are a **uGUI Canvas** with **TextMeshPro** text (resources in `Assets/TextMesh Pro/`).
- **`UIRoot`** (`Prefabs/UI/UIRoot`, inside GameSystems, so every room has it):
  - **Scales with the screen** from a 640×360 layout: ×3 at 1080p, ×4 at 1440p, whatever the window.
    The player's **Options → Video → Menu and text size** (75–150%) scales it further.
  - Its **EventSystem** reads the input asset's **UI** actions: d-pad / stick / arrows move, Submit (A / Enter) presses,
    Cancel (B / Esc) goes back. Mouse works too. Remaps apply.
  - Keeps the **stack of open screens**: the top one has focus; any open screen turns the lead player's **gameplay
    buttons off** (A in a menu doesn't dodge); a screen with *Pauses Game* freezes the game (HitStop).
  - Opens **Pause** (Esc / Start), **Bag** (Tab / View) and **Journal** (Q / d-pad up); the same button closes them,
    Pause backs out of any menu (down to the *Start Screen*, the main menu). Menu buttons do nothing during Game Over.
- **`UIScreen`**: base for a focus menu. *Pauses Game*, *First Selected* (where the gamepad starts), `Back()` on
  Cancel. Hidden screens stay switched on (just invisible), so a screen can listen for what opens it (the shop, a
  death). A new menu = a `UIScreen` subclass + its layout under UIRoot.
- **Screens:** Main menu, Pause, Options, Bag, Journal (scrolls with up / down), Shop, End (defeat: Retry / Main menu;
  victory: Fight again / Keep going / Main menu, opened by `GameOverView`, which also draws the darkening fade).
- **Always-on views:** the HUD (§13: `HudView`, `BossBarView`, `BuffHudView`, `ChallengeTimerView`), the interact
  prompt over the thing (`PromptView`), notices top right (`NoticeView`, from `GameSession.NoticeShown`), the dialogue box.
- **The Bag** (`BagScreen` + `.Details.cs` + `.Actions.cs`, rebuilt 2026-11-18):
  - **Top:** the equipped strip (`EquippedStripView`): ricochet (marked "fixed"), the face-button diamond and the
    consumable, the same squares and badges as the HUD (both use `PlayerSquares`).
  - **Tabs** Items / Weapons / Abilities, each a grid of squares (`UI_Slot`). Moving onto a tab switches to it.
  - **Details** (right): name, description, energy cost, where it's equipped (its button badge), and what you can do.
  - **Items:** Confirm moves to the action buttons: Use (same code as the Consumable button, `ItemUse`), Set as
    consumable (usable, used-up items: heals, brews), Drop. Back returns to the square.
  - **Weapons:** Confirm equips (a weapon can only go on Attack).
  - **Abilities:** Confirm opens the bind pop-up (`BagBindPopup`), "Press the button for Gather", with both slots and
    what each holds. Every slot button binds there, B too; cancel is View / Share or Esc (`UIScreen.OwnsButtons`
    keeps UIRoot from treating B as Back). **Shortcut:** on a highlighted ability, a slot button that no menu action
    uses binds directly (`SharedButtonRules.IsFreeOfMenus`): Y on a pad, G / V on keys. B is Back, so slot 1 on a pad
    goes through Confirm; the details panel says so.
  - Grid, cell size, gap and columns: on `BagScreen` in the UIRoot prefab. Strip sizes: on `EquippedStripView`.
  - `BagRow.cs` and `UI_BagRow.prefab` are no longer used (safe to delete).
- **Gamepad moves are set by hand** (`UINav`): lists go up / down item by item, rows left / right. Unity's automatic
  guess skipped rows with a different layout (the Bag's weapons, which have no Drop). Lists scroll to follow the
  selection (`UIScrollFollow` on each list: Main menu, Bag, Journal, Shop, Options).
- **Mouse wheel** scrolls every list too, with a short glide (`UIScrollFollow`: *Wheel Speed* = reference px per
  notch, *Wheel Smoothing* = glide seconds, 0 = jump; set on the `UIRoot` prefab's lists). After a wheel scroll the
  list stays put until the selection moves (arrows / pad / click), then it follows the selection again. Each list's
  Viewport has a see-through Image so the wheel works over gaps, not only over rows. The ScrollRect's own
  *Scroll Sensitivity* is set to 0 on purpose (the wheel is handled by `UIScrollFollow`).
- **Reusable rows** (`Prefabs/UI/`): `UI_SliderRow`, `UI_ToggleRow`, `UI_ButtonRow` (label + button), `UI_Label`.
  Options, the shop and the main menu are built from these at runtime; restyle them by editing the prefabs.
- **Your own art later:** colours / font / sizes = `UITheme`; layouts = the `UIRoot` prefab (code only holds references,
  never positions, so move things freely); panels / buttons take sprites (9-sliced frames). Still to add when art
  exists: sprite slots in the theme, a prefab-based HUD, whole-number scaling for crisp pixel art.
- **`UITheme`** (`UI/Data/UITheme`): font, text sizes, colours, spacing, button height (sizes in 640×360 pixels).
  **`UIStyle`** on each element paints it by role (Panel, Title, Body, Small, Button...), so changing the theme restyles
  every menu. Swap the font here once the game has one.
- **Prefabs** (`Prefabs/UI/`): `UI_Button`, `UI_Slot` (one square, HUD and bag), the rows above, and `UIRoot` (every
  screen laid out with layout groups; edit them in the prefab).
- **`DialogueBox`**: portrait, name, the line typing out, and "[button] next / end" once typed. Not a focus screen:
  you keep talking with Interact.
- F1 **UI** block: what's open, the scale, whether gameplay buttons are off. GameLog **State**: screens opening / closing.
- **Still IMGUI on purpose:** debug overlays (F1, F2 text, the game-speed line). World-space text (damage numbers,
  combo counters, enemy "!") and the scene fade are still IMGUI too, all drawn through `ImmediateGui` (§13); they
  can move later. The boss bar moved to the canvas HUD on 2026-11-18.
- Co-op: menus follow the lead player for now (bag, gameplay buttons). Per-player menus come with the co-op design.
- **`GameFlow`** is the only way scenes are loaded. It clears leftover projectiles and unfreezes time first, so a
  scene change during a freeze-frame cannot start the next scene frozen.
- **Every scene change fades** (`SceneFade`): doors, Restart / Retry, the main menu, loading a save.
  - Order: the screen fades out (the game freezes, so nothing hits you in the doorway), the next scene loads, the
    screen stays covered a moment while the camera settles, then fades back in.
  - Pressing a door twice while it fades is ignored, so you always arrive where the first press was going.
  - **To tune it:** `Core/Resources/SceneFadeSettings`: fade-out, hold and fade-in seconds, the colour, and whether the
    game freezes while fading out. Set the fade times to 0 for a hard cut.
  - F1 shows the fade's phase. If a scene is missing from the build list, the fade lifts again with a warning
    instead of leaving the screen black.
- **`HitStop` owns `Time.timeScale`.** Pausing goes through `HitStop.SetPaused`, so the pause menu and freeze-frames
  can never fight over it.
- **Build scene list:** a scene can only be loaded at runtime if it is in File > Build Profiles > Scene List. Add new
  scenes there yourself. A menu button that seems to do nothing is almost always a scene missing from that list.

---

## 13. Placeholder visuals and debug text

### What the player sees vs debug text (F2)
- **Debug text is hidden by default.** **F2** shows / hides it (or tick `Debug Text Starts Visible` in
  `Core/Resources/DebugSettings`). Debug text = enemy HP / AI-state labels, dummy labels, "STUNNED", the skills' status lines,
  the player's HP + state line, the energy line, the boss's numbers and AI state, the ricochet timing meter.
  Code: wrap debug-only drawing in `if (!DebugGUI.ShowDebugText) return;`.
- **Always shown** (player-facing): the **HUD**, menus, prompts, dialogue, shop, journal, game over, damage numbers, the
  save notice, arena banners, the boss bar, the ricochet combo counter, the pinball "x3", the spin meter, the enemy "!"
  telegraph, and the game-speed warning (only when the speed isn't 1).
- **HUD** (rebuilt 2026-11-18; canvas UIRoot > HUD; sizes, gaps, colours in `UI/Data/HudConfig`, game pixels at
  640×360, live in Play mode). Shows one player, the lead for now (`HudView.Bind`, so co-op can add a second HUD).
  - **Top right** (`HudView.TopRight.cs`): health bar (orange when low), energy bar with **cost notches** (a clear
    one at ricochet's launch cost, fainter ones per equipped ability), the **ricochet square** left of the bars,
    the **coin counter** under the energy bar (lead player's `Wallet`, redrawn only when the number changes), and
    the **buffs line** under that ("Damage brew 23s", `BuffHudView`, positioned from `HudView.TopRightBottom`).
  - **Bottom right** (`HudView.Diamond.cs`): the **diamond**, laid out like the face buttons: left = weapon in hand
    (Attack), top = ability slot 2, right = ability slot 1, bottom = dodge. Beside it the smaller **consumable
    square** with a count (`HudView.Consumable.cs`). While an interact prompt is up and slot 2 shares Interact's
    button (Y), the top square shows the Interact symbol instead. Guard isn't drawn.
  - **Every square** (`UI_Slot` prefab, `SlotView`, look in `UI/Data/SlotStyle`): icon, or the placeholder colour +
    2-letter tag (`Icon` / `Placeholder Color` / `Short Tag` on each item, weapon and ability asset; ricochet, dodge
    and interact in `HudConfig`), a **button badge** (what the action is bound to right now, on the device in use:
    "LB", "L1", "F"; `ButtonBadge`, text rules in `ButtonBadgeRules`; glyph sprites later through a `ButtonGlyphSet`
    on SlotStyle), a **cooldown wipe** (dark part = time left, shrinks downward), **dimmed** when the energy cost
    isn't affordable, a bright outline while running, **dashed outline** when empty. What each square shows lives in
    one place, `PlayerSquares`, shared with the bag's strip.
  - **Ricochet ready cue** (`Player/Data/RicochetReadyCue`): when ricochet goes from not ready to ready
    (`PlayerWindUpSkill.ReadyChanged`), the square pulses once (*Pulse Scale*, *Pulse Seconds*), the garlic glints
    (`RicochetReadyGlintView` on the Player: *Glint Enabled*, *Glint Strength*, *Glint Seconds*, *Glint Quiet
    Seconds* = least time between glints, *Reduced Flashing Scale* = strength with Reduce Flashing on, 0 = none) and
    `PlayerSounds` > *Ricochet Ready* plays (empty for now). F1 > Ricochet ready cue; log "Ricochet ready: glint".
  - **Top centre:** the **boss bar** (`BossBarView`) while a boss is alive: health fill, *Boss Immune Color* while hits
    clang, and "BOSS   IMMUNE: kill the adds". Bosses announce themselves to `BossBars` (StationaryBoss does);
    `BossView` keeps only its F2 numbers. The race timer (`ChallengeTimerView`) moves down under the boss block
    (`BossBarView.OccupiedHeight` + *Boss Block Gap*), so the two never overlap.
  - **Interact prompt** (`PromptView`): over the thing on offer (top of its sprite, else its collider), button badge
    + verb. *Prompt Lift* / *Prompt Gap* in HudConfig.
  - **Tuning:** `HudConfig` (positions, sizes, colours, notches, diamond spacing, consumable offset, boss bar),
    `SlotStyle` (outline, dashes, wipe, dim, badge, tag size), `RicochetReadyCue` (pulse, glint). F1 > HUD shows what
    each square holds and which device the badges are for; GameLog **State** says when badges switch device and when
    the top square swaps to Interact.

### Seeing what the game is doing (GameLog + F1 overlay)
- **GameLog** writes one plain sentence for everything that happens, with the numbers, to the Unity **Console**:
  `[Hits] 12.40s  Player -> Charger: Hit, 14 dmg, knockback 2` · `[Health] Charger took 12 (raw 14) -> HP 48/60` ·
  `[State] Normal -> Ricocheting` · `[Skills] Ricochet launched: held 0.62s, charge 60%` ·
  `[Timing] Ricochet press: GOOD 42ms late` · `[Energy] Player spent 35 -> 65/100`.
  The time is game seconds, so you can line events up. Filter the Console by a category name (e.g. type `[Timing]`).
- **Categories** (Hits, Health, State, Skills, Timing, Energy, Sound, World, Feel) can be switched off in the asset
  `Core/Resources/DebugSettings` when the Console gets busy (the asset exists since 2026-11-17, everything on).
- **Public builds** (Playtest Public, debug tools off): lines still go to `Player.log` for bug reports, but Hits,
  Timing, Sound and Feel are off (*Public Log ...* switches in DebugSettings) and plain lines skip the stack trace
  (*Public Stack Traces*; warnings and errors keep theirs). Debug text (F2) and the F1 overlay never show there.
- **Playtest lines** (2026-11-17): **Feel** = every freeze, shake and punch with its reason (busy; off in public builds).
  **State**: "Menu: PauseScreen was open 12.4s (real)" when a menu closes (game time stands still in menus), and
  one line per room on leaving it (`RoomStats`, numbers from `RoomTally`, tested): "Room summary PT_02_Fight_A (left):
  48.2s game, 61.0s real, 3 hits taken (34 damage), 22 light / 1 heavy / 4 skills, 24 kills". Quitting writes the
  current room too.
- **What a frame costs:** **GarlicGame > Measure Frame Cost** (Play mode) records 10 s after a 2 s warm-up and prints
  `[FrameCost]`: main-thread ms, GC bytes and allocations per frame, and named markers (Unity's and ours,
  `Garlic.*`: navigation sweep, sparks, GameLog, IMGUI drawing). It keeps the lead player alive while it runs. Numbers
  in the Editor include Editor overhead; compare before / after, not against a build.
- **F1** opens the overlay (**F2** toggles the debug text in the world): on the left, *live values* for the player (state, invulnerability, HP and armor, energy and
  regen, and for a running skill its stage, cooldown, charge, beat timer, press state, speed...); on the right, the most
  recent GameLog lines. Under the player's values: the game-wide systems on the GameSystems prefab (the camera's
  **Display** block), then the world objects nearest the player (§9c).
- Adding it to a new system: call `GameLog.Write(LogCategory.X, "what happened, with numbers")`, and implement
  `IDebugInfo` on the component to show live values in the overlay.

Nothing gameplay-related depends on these; they'll be replaced by real art and effects.

- **DebugShapes:** creates LineRenderers and draws circles/arcs (warning circles, guard arc, cone outline, telegraph
  lines). Falls back to a default unlit material if none is assigned.
- **DebugGUI:** on-screen text at a world position (HP labels, "STUNNED", AI state) using Unity's old IMGUI system with
  a cached style. Fine for debugging, not for the real UI. Debug-only text is hidden unless F2 is on.
  **There is one `OnGUI` in the game** (`ImmediateGui`, self-creating): anything drawn with IMGUI implements
  `IGuiDrawer.DrawGui()` and joins with `ImmediateGui.Add(this)` in OnEnable / `Remove` in OnDisable (order: world
  and HUD text, then the F1 overlay, then the scene fade on top). Never add an `OnGUI` method: Unity pays a setup
  cost per script per event. The top-left
  debug readout is in numbered lines
  (`DebugGUI.CornerLine`): 0 = player HP and state, 1 = energy (with a bar, `DebugGUI.Bar`), 2 = ricochet,
  3 = pinball, 4 = spin. `DebugGUI.WorldBar` draws small meters over characters (the spin meter).
- Colours used as tells: red = enemy attack warning; orange/purple/green = boss casts; light blue = invulnerable /
  immune; white flash = blocked; yellow = perfect guard.
- Spinning-top skills: previews go white → yellow → orange as the wind-up charges; **green always means "press now"**;
  a spinning ring around you while a skill is going.
  - Ricochet: bold ring + arrow on the first target, "2" and "3" on the next ones (puzzles: every target, numbered,
    joined by straight lines; faint = bounces you'd get by holding on; red line = no target); in the chain a ring closes
    in on the next target and touches it on the beat; a combo trail heats up from white to orange.
  - Pinball: bank-shot line with a ring at each bounce; in flight, a small ring on the spot you'll bounce off next
    (red = that bounce can't be flipped any more).
  - Spin: launch arrow; in flight, a spin meter over your head with the whip zone marked.

### Views: gameplay never draws, views never play
Being rolled out across the game. Done so far: the guard (`GuardView`), every
character's body (`CharacterView`, plus `PlayerBodyView` on the player), and the three spinning-top skills
(`SpinningTopView`, `RicochetSkillView`, `PinballSkillView`, `SpinSkillView`; §6.9), enemy clips and corpses
(`EnemyBodyView`, `DeathAnimationView`), every enemy telegraph (`ChargerView` aim line, `SwarmerView` lunge line,
`ShieldView` guard arc + bash box, `ExploderView` fuse, `CasterView` aim line), the boss (`BossView`: cast tints,
immune ring, health bar), the Splitter's slam and every explosion (ground warnings; `Blast` is the *Explosion* kind,
colour in `GroundWarningStyle`), the weapon swing (`PlayerWeaponView`) and pits (`PitFallView`). Nothing in combat
draws from gameplay code any more; the placeholder colours of each telegraph are on its view (on the enemy prefab).
- A **gameplay component** owns the rules and *announces* what happens: C# events (`Fired`, `Blocked`,
  `PerfectGuarded`...) and read-only values (aim, power, `IsGuarding`...). It doesn't draw anything (editor gizmos
  and debug text excepted).
- A **view** sits next to it, only watches, and draws. It never changes gameplay: disable a view in Play mode and the
  game plays the same, just invisibly. Views live in `Player/Scripts/Views/` and `Combat/Scripts/Views/`.
- Any timing a view needs (outline grow time, wave duration, telegraph length) comes from the **gameplay config**,
  so art always lines up with hitboxes.
- When real art arrives, the views are what change.

### Character art and animation (placeholder packs)
Every character prefab is built the same way, so the art can squash, hop and lean without moving the physics body:
`Character` (root: physics, colliders, gameplay; position = the feet) → `Visual` (squash / lean / hop, with a
**Sorting Group** so it sorts by the feet) → `Body` (the sprite).
- **Who wears what.** Player and NPCs: Ninja Adventure (`Assets/ThirdParty/Ninja Adventure - Asset Pack`, 16 px,
  drawn 2x): player NinjaEskimo, NPCs Villager / Knight (Guard) / Sultan (Merchant). Enemies: Retro Pixel Monsters
  (`Assets/ThirdParty/Retro Pixel Monsters`, 32 px, drawn 1x, **black-outline** frames): Charger red goblin, Shield
  skeleton warrior, Lobber pumpkin, Exploder pinbomb, Swarmer bat, Splitter green slime, Caster skeleton wizard,
  Caster bolt fireball. The training dummies keep plain squares; the boss keeps its greybox body for now.
  Retro Pixel Monsters sheets: 8 × 8, rows Down / Right / Left / Up, top half coloured outline, bottom half black.
  Use its sheets only, not its Animators, prefabs or SpriteSkin script. Plan and ideas:
  `Docs/plans/RETRO_MONSTERS_ART_PLAN.md`.
- **`SpriteAnimationSet`** assets (`Anim_*` in each system's `Graphics/`): per clip (Idle, Walk, Attack, Dodge,
  Charge, Spin, Hurt, Death), the frames for each of the four facings and a speed. `Draw Size` = how tall the art is
  drawn in tiles, whatever the character's gameplay size — keep it to multiples of 0.5 so pixels stay crisp (enemies 1,
  the small Splitter 0.5). `Death Linger` / `Death Fade` = how long the corpse stays. To swap a character's art, drag
  different frames into its set.
- **Enemy clips:** `EnemyBodyView` plays Hurt while stunned and Attack while the enemy says it's attacking
  (windups, swings, the Exploder's lit fuse). `DeathAnimationView` leaves a corpse object that plays Death, holds,
  then fades; the enemy itself is hidden at once as before (so respawn and room counting don't change).
- **`SpriteAnimatorView`** (on the prefab) plays the set: Walk while moving (faster when walking faster), Idle when
  still, facing from where the character looks. On the player, `PlayerBodyView` asks for Attack / Dodge / Charge while
  those actions run, and **Spin** (the four facings in turn — the garlic spinning like a top) during the spinning-top
  skills. Frames advance in game time, so a freeze-frame holds the pose.
- **`CharacterView`** (`CharacterViewConfig` asset) adds code-made bounce on top: a hop while walking, a lean into
  sideways movement, a squash-and-stretch spring kicked by hits (squash), and on the player by attack (stretch), dodge
  and guard.
- **Importing art:** Presets in `Assets/Settings/Presets` (Preset Manager) give new images in the pack folder 16 px
  per tile, and in any `_Project/**/Graphics/` folder 32 px per tile, sharp filtering, no compression. Sheets are sliced in the Sprite
  Editor (16×16 grid, pivot Bottom Center) — the ones in use are already sliced, named like `NinjaEskimo_Left_2`.
- `World/Graphics/Greybox/Shapes/` still holds the plain shape sprites (circle, triangle...) from before the art, for greyboxing.

**When real art and animation arrive** — nothing in gameplay depends on these placeholders, and the plan is:
- The sprite / Animator goes on `Body` (or replaces it). The `Visual` / Sorting Group structure above is already in
  place, so the art can spin, squash and shake without moving the physics body.
- An Animator on the visual is driven by gameplay, never the other way round: a small "animation bridge" script listens
  to `PlayerStateController.StateChanged` and reads things like `Facing`, `Charge` and the ricochet's `ComboCount` /
  `Bounced`, and sets Animator parameters. **Apply Root Motion stays off** — movement is code-driven velocity.
- Gameplay timings stay in the config assets. Animation clips are fitted to them (Animator speed = clip length ÷ config
  duration), so tuning a dodge never means re-cutting an animation.
- HitStop freezes `Time.timeScale`, which freezes Animators and particles too — freeze-frames just work. UI animation
  should use unscaled time.
- Placeholder rings, lines and trails get swapped for real effects one-for-one.

---

## 14. Recipes: common changes

**Tune how something feels** → find its config asset in that system's `Data/` folder (e.g. `Player/Data/`), hover the field for its tooltip, change it
(works in Play mode). Survivability is in the matching `...Stats` asset.

**Make a character bigger/smaller** → `GreyboxProportions`, rebuild the gym. For a quick test, scale its Transform
(X = Y). Then re-check attack ranges.

**Change a key binding** → double-click `Assets/Settings/InputSystem_Actions.inputactions`.

**Add a new enemy type**
1. `Enemies/MyEnemy/Scripts/MyEnemyConfig.cs`: `class MyEnemyConfig : EnemyConfigBase` with `[CreateAssetMenu]`, private
   `[SerializeField]` fields with tooltips, read-only properties.
2. `Enemies/MyEnemy/Scripts/MyEnemy.cs`: `class MyEnemy : EnemyBase` with a `[SerializeField] MyEnemyConfig config;`,
   `BaseConfig => config`, `OnValidate`/`Awake` calling `ConfigAutoAssign.Fill` (before `base.Awake()`), a `Phase`
   enum, `Think` with a switch, `EnterPhase`, `OnInterrupted`.
3. To attack: build a `HitInfo` (set `Source = gameObject`, `Origin = transform.position`, `AttackerTeam = Team.Enemy`),
   run an overlap query, `GetComponentInParent<Hurtbox>()`, skip `Team.Enemy` unless friendly fire, call
   `TryReceiveHit`, and `HitStop.RequestForHit(config.Hitstop, damage)` only on `HitOutcome.Hit`.
4. Create a config asset and a `MyEnemyStats` (CombatantStats) asset in `Enemies/MyEnemy/Data/`.
5. Make its prefab: duplicate the closest enemy prefab in `Prefabs/Enemies/`, remove the old enemy script, add
   `MyEnemy`, assign its config, stats and a `SpriteAnimationSet` on the `SpriteAnimatorView`.

**Add an element** (cold, poison...) → a `DamageType` asset (its colour = the element's colour), a Damage Over Time
asset for its status, then Create > GarlicGame > Weapons > Element: set both, tick *Is Key Item*, pick a *Particle
Shape* no other element uses, give it an icon or *Short Tag*. Place it with `Pickup_Element` (set *Item*). Run
Validate Content and Simulate Weapon DPS.

**Add a new player action** → add a `PlayerState`, write a component that implements `IPlayerAction`, `Enter`s/`Exit`s
its state, subscribes to `StateChanged` to cancel itself, and asks `state.CanStart(PlayerState.X)` before starting.
Its `CanBeCancelledBy(next)` decides what may interrupt it (§6.1) and `IsRunning` says whether it's running (the
stuck-state watchdog reads it) — no other action needs editing. Update `CanMove`
if you can walk during it.

**Add a new skill** → if it's "hold to wind up, let go to launch", derive from `PlayerWindUpSkill` and its config from
`WindUpSkillConfig`: you get the wind-up, slow motion, aiming, energy, cooldown, buffering and wind-up cancel for free,
and only write `Launch`, `FixedUpdateActive` (call `EndSkill()` when done), and whatever timed presses / previews /
cancels it needs (`PlayerSpinSkill` is the smallest example). Otherwise implement `IPlayerAction` yourself like
`PlayerGuard`. Either way: add its state to `PlayerStateController.IsSkill`; give it an `Energy Cost`;
add a button action (`Skill5`...) in the input asset (with a gamepad binding); and add the component to the **Player
prefab**, which puts it in every scene.

**Give an enemy or the boss energy** → add an `Energy` component with its own `EnergyConfig` asset (set `Readout` to
Above Head), put attack costs in its config, and have its AI only pick attacks it can `CanAfford` / `TrySpend`. Nothing
in `Energy` is player-specific.

**Make something unguardable / friendly-fire / non-stunning** → set the relevant `HitInfo` flag where that hit is
created. No other file needs to change.

**Give something a guard** → implement `IHitInterceptor` on a component on the same object (or a parent) as its Hurtbox.

---

## 15. Rules, gotchas and known limitations

**Project rules**
- Every feel number goes in a `[SerializeField]` or config asset — never a hidden constant.
- No `GameObject.Find` or `SendMessage`. Use serialized references, `CombatTarget`, or events.
- Characters: Rigidbody2D gravity 0, movement via velocity, pivot at the feet.
- Change scenes, prefabs and assets through Unity (Inspector, Prefab mode) rather than editing the
  `.unity` / `.prefab` / `.asset` / `.meta` text by hand — hand edits can silently break references between files.
- Enemy/boss names in code stay generic (roles, not themes).
- **Domain reload is off** (Enter Play Mode Options), so `static` fields keep last Play's value. Anything static that
  can go stale gets a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` reset: `HitStop` (pause),
  `ControlRemapping` (a rebind in progress), `DebugTools` (F3 cheat), `GameSession`, `GameLog`. Static references to
  objects (`instance`) don't need it: a destroyed Unity object already compares as null.
- **GarlicGame > Run Tests stops on a "Scene(s) Have Been Modified" dialog** when the open scene has unsaved changes
  (even prefab-propagation noise). Save or revert the scene first, or the run waits for an answer.
- Version control is done by the team; tools/assistants don't commit, push or open pull requests.

**Gotchas**
- **Pixel art needs whole-number scaling.** If the Game view (or the game window) is not an exact multiple of 640x360,
  the picture would be stretched unevenly and moving sprites shimmer. `Window Fit` prevents that: Fill Window keeps
  whole-number scaling and widens the view instead, Black Bars keeps the exact view and adds bars.
  In the Editor also set the Game view Scale to 1x with Low Resolution Aspect Ratios off.
  A jitter that disappears in the Scene view, or improves when you enlarge the Game view, is always this.
- **Tune the camera in `CameraConfig`**, not on the Cinemachine components.
- **Prefab vs instance:** an edit made on a prefab instance in one scene only affects that scene (it shows in bold as an
  override). To change it everywhere, edit the prefab or use Overrides > Apply.
- **Keep character scale uniform.**
- **Config auto-assign relies on names** when several assets share a type (see §4).
- **Runtime-created objects** (projectiles, hazards, strikes, telegraph lines) don't exist in the scene until spawned;
  they get their values through `Init(...)` calls.
- **A sprite that vanishes is usually on sorting layer Default** (draws under the floor), or on a layer its light
  doesn't target (stays dark). Renderers made in code must set `sortingLayerID` from `SortingLayers` (§12, Layers).
- **Subscribe in OnEnable, unsubscribe in OnDisable** — always both.
- **Update vs FixedUpdate:** read input in Update, change velocity / timers in FixedUpdate. During hitstop FixedUpdate
  doesn't run (time is frozen) but Update does.
- **Only HitStop sets `Time.timeScale`.** Freeze-frames, the pause menu and slow motion (timed or held) all go
  through it (§7.5). Never set it directly.
- **Real vs game seconds:** the ricochet wind-up and freeze-frames count real seconds; cooldowns, buffers and the
  ricochet's press windows count game seconds (they stretch with the debug game speed and stop during a freeze-frame).
- **A player that isn't the Player prefab** (an old copy) misses whatever was added since: use the Player prefab.
- **Seeing compile errors from outside the Editor:** they're written to `Logs/Editor.log` in the project folder
  (search for `error CS`).

**Known limitations (fine for greybox, revisit later)**
- No pathfinding: enemies walk straight at targets and can snag on obstacles.
- No physics layers: overlap queries return everything and filter by Hurtbox/team. Fine at this scale.
- Meteors and crusher ignore walls (no line-of-sight checks). The ricochet does check walls.
- Debug text and the energy bar use OnGUI.
- The guard aims with movement keys, not the mouse (basic attacks and the ricochet wind-up use the cursor).
- No skill loadout yet: each skill has its own button. Energy isn't saved (full on every scene load).
- The ricochet has no pathfinding: its curves straighten near walls, and if a target ends up out of reach at the beat
  (behind a wall, flung away) the chain makes a quick trip to another target — that one beat is off-rhythm.
- The pinball's preview assumes nothing moves; enemies walking around make the real path differ after the first bounce.
- The spin is steered with the movement keys / stick only (not the cursor).

---

## 16. Glossary

| Term | Meaning |
|---|---|
| **Tile** | 1 Unity unit = 32 px. All distances and speeds are in tiles or tiles/sec. |
| **Windup / Active / Recovery** | Before / during / after an attack's damaging moment. Windup = the tell, Recovery = the punish window. |
| **Telegraph / tell** | A visual warning before an attack (red line, warning circle, colour cast). |
| **I-frames** | Invulnerability frames during a dodge. |
| **Hitstun** | Time a character can't act after being hit. |
| **Hitstop** | A brief freeze-frame on impact for weight. |
| **Knockback** | The shove from a hit. |
| **Perfect guard / parry** | Guarding right before a hit: no damage, attacker stunned. |
| **Chip damage** | The small damage that still gets through a normal block. |
| **Guard break** | A hit that goes through a shield and stuns the shield-holder. |
| **Add** | A minor enemy spawned during a boss fight. |
| **Input buffer** | Remembering a button press briefly so slightly-early presses still count. |
| **Cancel** | Starting one action before another has finished, cutting it short. Allowed only where the running action says so (§6.1). |
| **Energy** | What skills cost. Regenerates over time; refilled by hits and perfect guards (§6.8). |
| **Wind-up** | Holding a skill button to power it up before release (the cone's charge, the ricochet's slow-motion aim). |
| **Spinning-top skills** | The garlic's three signature skills — ricochet, pinball, spin — sharing one wind-up (§6.9). |
| **Ricochet / bounce** | Skill 2: launch at an enemy and bounce from target to target (§6.10). |
| **Bank shot** | Pinball (Skill 3): bouncing off a wall to come back into a target (§6.11). |
| **Flip** | Pinball timed press: right at a bounce, speeds you up and bends the bounce toward your aim. |
| **Whip** | Spin (Skill 4) timed press: once the spin runs low, tops it back up (§6.12). |
| **Timed press** | Pressing the skill button again at the right moment mid-skill (ricochet hits, pinball flips, spin whips). |
| **Beat** | Ricochet: the fixed rhythm its hits land on, whatever the distances — speeding up a little each hit (§6.10). |
| **Phase machine** | Enum of phases + timer + switch; how every enemy is written. |
| **Config / Stats asset** | ScriptableObject files holding tuning numbers (behaviour / survivability). |
| **Gym** | A generated greybox test scene. |
| **Greybox** | Placeholder-shape stage before real art. |
