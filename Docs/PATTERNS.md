# How the game is built: the patterns, and where they are

A map for explaining the codebase to someone (or finding your way around it). Each entry: the idea in one line, the
pattern's usual name, and where it lives. Deeper detail for every system is in `SYSTEMS_GUIDE.md`.

## The big three (explain these first)

**1. Numbers live in assets, not code** — *data-driven design / ScriptableObject configs (Type Object).*
Every speed, window, damage and cooldown is a field on a ScriptableObject asset (each system's `Data/` folder, `Core/Resources/`),
so the team tunes the game in the Inspector without touching code. Examples: `SwingMoveSettings`, `RicochetSkillConfig`,
`StationaryBossConfig`, `CrtSettings`, `CoopSettings`. `ConfigAutoAssign` fills a missing config slot automatically.

**2. Gameplay never draws; views never play** — *Model–View separation (Observer underneath).*
Gameplay components decide what happens and announce it through C# events (`PlayerAttack.SwingStarted`, `Health.Died`);
separate view components in `*/Scripts/Views/` listen and draw or play sounds (`PlayerWeaponView`, `CombatSoundsView`,
`CrtRendererFeature`). Art and sound can change without touching rules. (A few older systems still draw inside
gameplay; they're moved as they're touched.)

**3. Rules are plain code with tests** — *functional core, imperative shell.*
The tricky maths has no Unity objects in it, so it can be tested in isolation (176 edit-mode tests in `Tests/EditMode/`):
`DamageCalculator`, `RicochetRules`, `PinballRules`, `SpinRules`, `AimAssistRules`, `SoftGroundRules`,
`QuestOutcomeRules`, `InventoryModel`, `SaveData`. The MonoBehaviours around them just feed in the game state.

## How behaviour is organised

| Idea | Pattern | Where |
|---|---|---|
| One shared timeline, each attack fills in its part | Template Method | `AttackMove` (wind-up → active → recovery) with `SwingMove`, `ShotMove`, `SweepMove`, `ConeSlamMove`, `PierceShotMove`; `PlayerWindUpSkill` (hold → wind up → release) with the ricochet, pinball and spin; `EnemyBase.Think` for every enemy |
| Swap what an attack does without touching who triggers it | Strategy + Factory Method | each weapon move's settings asset makes its own runtime move (`AttackMoveSettings.CreateMove`); `PlayerAttack` only decides *when* |
| What the player is doing right now, and what may interrupt it | State machine | `PlayerStateController` + `IPlayerAction` (`CanStart`, `CanBeCancelledBy`); smaller ones inside `PlayerAttack` (Idle / Pending / Light / Charging / Heavy), the boss's phases, `SceneFade` |
| Story conditions built from small pieces | Composite | `StoryCondition` with `FlagCondition`, `HasItemCondition`, `QuestStatusCondition`, `CoinsCondition`, combined by `AllOfCondition`, `AnyOfCondition`, `NotCondition` |
| A hit passes through a pipeline anyone can step into | Chain / interceptor | every hit goes through `Hurtbox.TryReceiveHit` → `IHitInterceptor` (the boss's immunity, guarding) → `DamageCalculator` |
| Things react without knowing who caused them | Observer (events) | C# events everywhere, raised through `SafeEvent.Raise` so one broken listener can't stop the others; world puzzles talk through `WorldSignal` / `SignalInput` (a switch never knows what door it opens) |
| "Can describe itself", "can be talked to" | Interfaces (dependency inversion) | `IDebugInfo` (F1 overlay), `IInteractable` / `IInteractor` (doors, NPCs, shops), `IQuestFacts` (quests read the story without knowing `GameSession`) |

## Who owns what (one door per job)

Several things are only ever done in one place, so they can't fight each other:

| Job | The only place that does it | Pattern |
|---|---|---|
| Game speed (`Time.timeScale`): freeze-frames, pause, slow motion | `HitStop` | Gateway / single owner |
| Loading a scene (with the fade and clean-up) | `GameFlow` + `SceneFade` | Facade |
| Zooming and leaning the camera | `GameCamera` (others ask through `CameraEffects`) | Single owner |
| Camera shake | `CameraShake` | Facade |
| Final damage | `DamageCalculator` | Pure function |
| Is a debug tool allowed in this build? | `DebugTools.Allowed` | Policy in one place |

## Objects that exist once, and finding things

| Idea | Pattern | Where |
|---|---|---|
| The game in progress survives scene changes | Persistent singleton | `GameSession` (bag, coins, quests, flags, world state, saving) |
| Small systems that make themselves at start-up | Self-creating singleton | `SceneFade`, `CoopJoin`, `CrtOverlay` (`RuntimeInitializeOnLoadMethod`) |
| Find the players without searching the scene | Registry | `CombatTarget.Players` / `Nearest` / `Lead` |
| Find content by a permanent id (saves survive renames) | Registry + stable ids | `ContentAsset` (asset GUID ids) + `ContentCatalog` |
| Project-wide settings loaded by name | Service lookup | `CrtSettings.Current`, `SceneFadeSettings.Current`, `CoopSettings.Current`, `DamageRules` |

## Making things

| Idea | Pattern | Where |
|---|---|---|
| Enemies, players, rooms built from reusable templates with per-room tweaks | Prototype (Unity prefabs + overrides) | `Prefabs/`; spawned with `Instantiate` by `ArenaDirector`, the boss's add wave and `CoopJoin` |
| Short-lived effects that clean up after themselves | Base class + registry | `TransientEffect` (projectiles, meteors, hazards) can all be wiped at once on a restart |
| Static "make one of these" helpers | Static factory methods | `Blast.Spawn`, `SparkBurst.Spawn`, `DebugShapes.CreateLine` |
| One runtime object per move, reused every swing | Caching (flyweight-like) | `PlayerAttack.MoveFor` |

**Is there an enemy factory?** Not a dedicated one: enemies are placed by hand in rooms or spawned with `Instantiate`
in three places. A small `EnemySpawner` would be worth adding when co-op balance needs enemies to scale with the number
of players (one place to apply health scaling, spawn effects, pooling and a log line). Until then it would be a layer
with nothing to do.

## Saving

| Idea | Pattern | Where |
|---|---|---|
| A plain snapshot of the session, written as JSON | Memento / data transfer object | `SaveData` (version number + upgrade from older versions in `GameSession.Load`) |
| Player settings kept apart from the save | Per-computer preferences | `PlayerOptions`, `ControlRemapping` (PlayerPrefs) |

## Reading the code

- **One file, one question.** Big classes are split into topic files: `PlayerRicochetSkill.Timing.cs`,
  `StationaryBoss.Adds.cs`, `PlayerAttack.Aim.cs` (C# `partial` classes).
- **Assemblies:** game code (everything under `_Project/`), editor tools (`Editor/`), tests (`Tests/EditMode/`).
- **Everything reports itself:** `GameLog` writes one plain sentence per event; F1 shows each system's live values.
