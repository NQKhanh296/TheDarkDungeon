# The Dark Dungeon

## Overview

**The Dark Dungeon** is a 2D top-down dungeon crawler made in Unity.  
The player explores procedurally generated dungeon floors, fights melee and ranged enemies, collects weapons and consumables, chooses buffs between levels, and clears a three-level progression that ends with a boss encounter on the final floor.

This project was developed as a compact playable game prototype with a focus on:

- procedural room-based progression
- fast combat with melee, ranged attacks, and dash movement
- reusable enemy and loot systems
- a boss fight built from modular combat behaviors
- a build that can be launched directly from the provided `Release` folder

---

## Main Features

- Three playable levels:
  - `Level 1`: standard dungeon run
  - `Level 2`: larger dungeon run
  - `Level 3`: largest dungeon run with the boss encounter
- Procedural dungeon generation using room prefabs and a `RoomSet` configuration asset
- Different room types:
  - player start room
  - enemy rooms
  - item rooms
  - portal room
  - boss room
- Weapon system supporting melee and ranged weapons
- Loot system for:
  - weapon drops
  - health potions
  - mana potions
  - power potions
- Buff selection between levels
- Dash mechanic with cooldown UI
- Boss health bar that only appears in the boss room
- Pause, win, and lose menus
- Final Windows build included in the `Release` folder

---

## Game Flow

The intended gameplay loop is:

1. Start from the main menu and choose a level.
2. Enter a generated dungeon layout.
3. Clear enemy rooms and collect weapons or consumables.
4. Interact with the portal at the end of the floor.
5. Choose one of several buffs.
6. Continue to the next level.
7. Defeat the boss on Level 3 to win the run.

The run flow is managed through `RunManager`, and scene transitions are handled by `Portal`.

---

## Current Level Setup

The project uses three `RoomSet` assets to control dungeon composition:

- `Assets/Prefabs/New Room Set.asset`
  - used for Level 1
  - enemy rooms: `3-5`
  - item rooms: `3-5`
  - boss: disabled
- `Assets/Prefabs/Level2 Room Set.asset`
  - used for Level 2
  - enemy rooms: `4-6`
  - item rooms: `4-6`
  - boss: disabled
- `Assets/Prefabs/Level3 Room Set.asset`
  - used for Level 3
  - enemy rooms: `5-7`
  - item rooms: `5-7`
  - boss: enabled

This scaling increases dungeon size and pressure across the run, while reserving the boss for the last scene.

---

## Controls

### Gameplay

- `WASD` or `Arrow Keys`: move
- `Mouse Left Click`: attack
- `Mouse Right Click`: dash
- `E`: interact with pickups, portals, and interactable objects
- `Esc` or pause button: pause menu

### Notes

- The dash has a cooldown and is displayed on the HUD.
- A shadow assassination skill exists in code and is bound to `F`, but it is currently disabled for gameplay balancing.

---

## Consumables

The game currently supports three consumable types:

- **Health Potion**
  - restores health
- **Mana Potion**
  - restores mana
  - also permanently increases mana regeneration by `+5` per use
  - bonus mana regeneration is capped at `+30`
- **Power Potion**
  - increases combat effectiveness through damage and attack-speed related effects

Enemy loot values and consumable weights are controlled through the loot catalog system.

---

## Boss Design

The final level contains a custom boss: **The Summoner**.

### Boss behavior

- tracks the player using detection and stop ranges
- can still use summon attacks even when the player is close
- summons skeleton minions with random weapons
- fires a circular projectile ring during summon behavior
- becomes harder below 50% HP:
  - lower summon cooldown
  - higher minion limit
- becomes invulnerable while summoned skeletons are alive
- also gains a configurable short invulnerability window during summon startup
- exposes inspector variables for tuning cooldowns, projectile counts, freeze duration, summon limits, melee settings, and movement behavior

### Boss room behavior

- the boss room locks like an enemy room when the player enters
- it checks for objects on the `Boss` layer
- the boss health bar is only visible while the player is inside the boss room

---

## Technical Structure

The main gameplay code is organized under:

`Assets/Scripts`

### Folder structure

```text
Assets/Scripts
├── Bosses
│   ├── SummonerBoss.cs
│   ├── SummonerBossHealth.cs
│   ├── SummonerBossMinion.cs
│   ├── SummonerBossRangeTrigger.cs
│   └── SummonerBossVisuals.cs
├── Buffs
│   ├── BuffDatabase.cs
│   ├── BuffDefinition.cs
│   ├── BuffTypes.cs
│   └── RunManager.cs
├── Dungeon
│   ├── DungeonGenerator.cs
│   └── Rooms
│       ├── BossRoom.cs
│       ├── EnemyRoom.cs
│       ├── ItemRoom.cs
│       ├── PlayerRoom.cs
│       ├── PortalRoom.cs
│       ├── RoomBase.cs
│       ├── RoomPresenceTrigger.cs
│       └── RoomSet.cs
├── Enemies
│   ├── EnemyBase.cs
│   ├── EnemyKnockback.cs
│   ├── EnemyRangeTrigger.cs
│   ├── EnemySpawner.cs
│   ├── EnemyWeaponDrop.cs
│   ├── RandomEnemySpawner.cs
│   └── WeightedEnemyEntry.cs
├── Loot
│   ├── ConsumablePickup.cs
│   ├── ConsumablePickupFactory.cs
│   ├── ConsumableType.cs
│   ├── LootCatalog.cs
│   └── LootCatalogAsset.cs
├── Player
│   ├── PlayerController.cs
│   ├── PlayerHealth.cs
│   ├── PlayerInteractor.cs
│   ├── PlayerKnockback.cs
│   ├── PlayerMana.cs
│   └── PlayerShadowAssassinationSkill.cs
├── UI
│   ├── BuffChoiceUI.cs
│   ├── GameplayHudController.cs
│   ├── HealthBarUI.cs
│   ├── MainMenu.cs
│   ├── ManaBarUI.cs
│   └── UIManager.cs
└── Weapons
    ├── DamageArea.cs
    ├── GunWeapon.cs
    ├── MeleeWeapon.cs
    ├── Projectile.cs
    ├── RandomWeaponPickupSpawner.cs
    ├── RangedWeapon.cs
    ├── SpearWeapon.cs
    ├── SwordWeapon.cs
    ├── Weapon.cs
    ├── WeaponAimer.cs
    ├── WeaponEnums.cs
    ├── WeaponHolder.cs
    ├── WeaponPickup.cs
    ├── WeaponPickupFactory.cs
    └── WeightedWeaponEntry.cs
```

---

## Core Systems

### 1. Dungeon Generation

The dungeon is generated by `DungeonGenerator.cs`.

Main responsibilities:

- chooses the number of enemy and item rooms from a `RoomSet`
- builds a connected layout on a grid
- creates a guaranteed player start room and a portal room
- optionally inserts a boss room before the portal
- instantiates room prefabs based on type
- configures doors and walls based on adjacency
- spawns the player into the generated start room

This system makes each run layout variable while still preserving a predictable progression structure.

### 2. Combat and Weapons

Weapons are handled through the `Weapons` folder and the `WeaponHolder` system.

Weapon categories include:

- swords
- spears
- guns
- generic ranged weapons

Key combat-related systems:

- `WeaponHolder`: equips and attacks with a single active weapon
- `WeaponAimer`: controls aiming direction
- `Projectile`: handles ranged shots
- `DamageArea`: handles close-range damage zones

### 3. Player Systems

The main player systems are:

- `PlayerController`
  - movement
  - dash
  - attack input
  - facing and animation updates
- `PlayerHealth`
  - damage, death, invulnerability handling
- `PlayerMana`
  - mana pool
  - mana regeneration
  - potion-based mana regen bonuses
- `PlayerInteractor`
  - handles interaction prompts and `E` interaction logic

### 4. Enemy Systems

Enemy systems are split into reusable pieces:

- `EnemyBase`
  - core AI behavior and combat state
- `EnemyRangeTrigger`
  - range detection
- `EnemyWeaponDrop`
  - loot spawning on death
- `RandomEnemySpawner`
  - weighted enemy spawning

### 5. Loot and Drops

Loot behavior is driven by:

- `LootCatalog`
- `LootCatalogAsset`
- `EnemyWeaponDrop`
- `ConsumablePickupFactory`
- `WeaponPickupFactory`

This allows enemy drops and item-room rewards to be adjusted without rewriting combat code.

### 6. Buff Progression

Buff progression is handled with:

- `RunManager`
- `BuffDatabase`
- `BuffDefinition`
- `BuffChoiceUI`

When the player finishes a level and interacts with the portal, the game can present several buff options and save the selected one into the run state.

### 7. UI

Main UI systems:

- `MainMenu.cs`
  - starts Level 1, Level 2, or Level 3 directly
- `GameplayHudController.cs`
  - dash cooldown bar
  - boss health bar logic
- `UIManager.cs`
  - pause menu
  - win menu
  - lose menu
  - disables other gameplay canvas elements when win/lose is shown

---

## Important Scenes

The main scenes are:

- `Assets/Scenes/MainMenu.unity`
- `Assets/Scenes/Level1.unity`
- `Assets/Scenes/Level2.unity`
- `Assets/Scenes/Level3.unity`

### Scene roles

- `MainMenu`
  - starting scene
  - allows direct level selection
- `Level1`
  - first stage of the run
- `Level2`
  - second stage of the run
- `Level3`
  - final stage with boss content

---

## How The Project Was Built

This project was developed incrementally by building around a reusable room-combat loop:

1. Start with the dungeon room framework and core player combat.
2. Add enemy rooms, item rooms, and procedural generation.
3. Add weapons and pickups so each run becomes more varied.
4. Add consumables and loot weighting to make room rewards and enemy drops tunable.
5. Add inter-level progression through portal transitions and buff choices.
6. Add three different scene configurations to create a full run structure.
7. Add the final boss with summon logic, projectile pressure, room lock behavior, and UI support.
8. Polish UI, menus, fonts, and scene transitions for a complete submission-ready build.

The overall design direction was to keep systems inspector-driven where possible, so balancing and iteration could happen quickly inside Unity.

---

## Project Planning Summary

The practical design goals for the final version were:

- finish a complete 3-level run
- include enemy combat and item variety
- include at least one boss encounter
- keep balance editable through Unity inspector values
- make the game straightforward to build and submit

To achieve that quickly, the project prioritized:

- reusing existing systems instead of rewriting them
- exposing balance values in prefabs and ScriptableObjects
- keeping scene flow simple and explicit
- creating modular boss and loot logic

---

## Installation And Running

### Option 1: Play the built game

The easiest way to play is to use the included Windows build:

`Release/The Dark Dungeon.exe`

#### Steps

1. Open the `Release` folder.
2. Run `The Dark Dungeon.exe`.
3. Keep all files and folders inside `Release` together.

Important:

- Do not move only the `.exe` file by itself.
- The game requires the accompanying `The Dark Dungeon_Data`, `MonoBleedingEdge`, and Unity runtime files in the same release package.

### Option 2: Open in Unity

1. Open Unity Hub.
2. Add the project folder:
   `E:\UnityProjects\The Dark Dungeon`
3. Open the project with the Unity version used for development.
4. Open `Assets/Scenes/MainMenu.unity` and press Play.

---

## Building The Game Again

If you want to rebuild the executable:

1. Open the project in Unity.
2. Open `File > Build Settings`.
3. Ensure these scenes are included:
   - `MainMenu`
   - `Level1`
   - `Level2`
   - `Level3`
4. Choose Windows as the target platform.
5. Build into the `Release` folder or another export folder.

Current project settings indicate:

- Product name: `The Dark Dungeon`
- Version: `1.0`
- Default resolution: `1920x1080`

---

## How To Play

### Objective

Clear rooms, survive encounters, choose buffs, and finish the final boss fight on Level 3.

### Basic strategy

- use dash to reposition and avoid damage
- pick up stronger weapons when available
- use item rooms to improve your build
- collect potions for survival and mana sustain
- choose buffs that strengthen damage, survivability, or mana regeneration
- save mobility for the boss projectile and summon phases

### Boss strategy

- avoid standing too close for too long
- watch for summon phases
- clear summoned skeletons first
- attack the boss during openings when minions are gone

---

## Editable Designer-Friendly Values

One of the goals of the project was to make balancing easy in the Unity Inspector.

### Common things that can be tuned without code changes

- weapon stats on weapon prefabs
- enemy drop chance and loot weights through the loot catalog asset
- item room weapon pool through `ItemRoom`
- potion weights and prefabs through the loot catalog asset
- room counts through `RoomSet` assets
- boss cooldowns, summon limits, projectile values, and freeze window through the boss prefab

### Main places to edit

- `Assets/Prefabs/New Room Set.asset`
- `Assets/Prefabs/Level2 Room Set.asset`
- `Assets/Prefabs/Level3 Room Set.asset`
- loot catalog asset used by the project
- weapon prefabs in the weapon prefab folders
- boss prefab under the enemy boss content

---

## Release Folder Contents

The `Release` folder contains a standard Unity Windows export:

- `The Dark Dungeon.exe`
- `The Dark Dungeon_Data/`
- `MonoBleedingEdge/`
- `UnityPlayer.dll`
- `UnityCrashHandler64.exe`
- `D3D12/`

For distribution, all of these should remain together in the same packaged folder.

---

## Known Notes

- The project includes a shadow assassination player skill in code, but it is currently disabled for the final gameplay version.
- UI scaling and layout may still require anchor verification if the game is exported for unusual resolutions.
- The project is designed first for Windows desktop play.

---


