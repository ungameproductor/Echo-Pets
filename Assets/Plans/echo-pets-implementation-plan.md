# Project Overview
- **Game Title**: Echo Pets
- **High-Level Concept**: A cozy, Tamagotchi-style modern virtual pet simulator where players adopt a unique procedural pet, care for it over time, decorate its 2D room, play mini-games, complete daily events, and progress through generations.
- **Players**: Single-player (with mock/offline social room visits & public profile previews).
- **Inspiration / Reference Games**: Animal Crossing, Pokémon cozy interiors, Tamagotchi, Nintendo casual games.
- **Tone / Art Direction**: Warm, soft, toy-like cozy 2D aesthetic with soft pastel color palette (peach, sage, sky blue, lilac, mint, cream, warm brown).
- **Target Platform**: PC Standalone (Windows, macOS, Linux) with Steamworks alignment.
- **Screen Orientation / Resolution**: Landscape 16:9 (1920x1080 native canvas reference).
- **Render Pipeline**: Universal Render Pipeline 2D (URP 2D with Light2D day/night lighting).

---

# Game Mechanics

## Core Gameplay Loop
1. **Adoption & Hatching**: Player chooses from 5 themed eggs in a 3D/2D carousel (Fire, Plant, Water, Thunder, Aurora). Hatching procedural generates DNA (species, rarity, colors, features, mutations, personality traits, hidden favorite food/toys).
2. **Care & Simulation**: Pet lives in a customizable 2D room. 6 primary stats (Hunger, Energy, Happiness, Hygiene, Boredom, Health) decay/recover in real-time (and offline up to max hours cap). Care actions (Feed, Clean, Bath, Sleep, Play, Cure) restore stats and earn coins/XP.
3. **Room Decoration**: Drag-and-drop decor items onto Floor or Wall surfaces with tile/placement validation, rotation, and recall to inventory.
4. **Mini-Games**: 3 distinct mini-games (Reaction Time, Memory Match, Endless Runner) across 5 difficulty levels yielding coins, XP, and stat boosts.
5. **Economy & Progression**: Soft currency (Coins) and hard currency (Gems) earned via care, mini-games, daily login streak (7-day calendar), seasonal events, and achievements. Spent in Shop for consumables, equipment (3 slots), and decor.
6. **Life Cycle & Generations**: If health reaches 0 for too long, a gentle farewell overlay opens. Inventory, room items, and economy persist, and the player hatches a new egg with incremented generation counter.

## Controls and Input Methods
- **Input System**: Unity New Input System (`UnityEngine.InputSystem`).
- **Interactions**:
  - Mouse click / Touch tap on Pet for dialogue bubble based on mood and state.
  - Hover / Focus over Care buttons to preview stat changes on HUD bars.
  - Drag and Drop for food/consumables from inventory directly onto pet, and furniture onto room walls/floors.
  - Keyboard shortcuts for quick navigation and mini-game controls (Space to jump in Endless Runner, keys for Memory Match/Reaction Time).

---

# UI Design & Layout Wireframes

## Main HUD (Home Screen)
```
+-------------------------------------------------------------------------------+
| [Profile / DNA]  Pet: "Mochi" (Rare Fluffling)    Coins: 1,250   Gems: 45      |
| [Time: 14:30 - Day]                                              [Settings]   |
+-------------------------------------------------------------------------------+
|                                                                               |
|   (Stats Bar - Left Overlay)            (2D Interactive Room Area)            |
|   Hunger   [======---] 65%                                                    |
|   Energy   [=========-] 90%                       ( Pet Object )              |
|   Happiness[====------] 40%                    [Speech Bubble: "Hungry!"]     |
|   Hygiene  [=========-] 85%                                                   |
|   Boredom  [===-------] 30%                    [Decorations on floor/wall]    |
|   Health   [==========] 100%                                                  |
|                                                                               |
+-------------------------------------------------------------------------------+
| [ Feed ]  [ Clean ]  [ Bath ]  [ Sleep ]  [ Play ]  [ Cure ]  |  [Decorate]   |
| [Invent]  [ Shop  ]  [ Games]  [Events ]  [Achieve] [Social]  |  [Profile ]   |
+-------------------------------------------------------------------------------+
```

## Screen Flow & UI Windows
- **Main Menu**: New Game (overwrite prompt if save exists), Load Game (summary card), Quit Game confirmation.
- **Egg Carousel & Hatching**: Carousel of 5 themed eggs, hatch animation screen presenting pet rarity, DNA traits, base stats, and naming prompt with bad-words filter.
- **Home Room View**: Core game loop display with live 2D pet, day/night lighting, decor interaction, and HUD.
- **Inventory Window**: Grid view with tabs (Consumables, Equipment, Decor, Materials), item detail panel, Use/Equip/Sell buttons.
- **Shop Window**: Categories (All, Consumables, Equip, Decor, Materials, Premium), price tags (Coins/Gems), item detail preview, buy modal with capacity check.
- **Mini-Game Hub**: Game selection card (Reaction Time, Memory Match, Endless Runner), difficulty slider (1-5), high scores, rewards preview, Start button.
- **Events & Daily Rewards**: 7-day login streak calendar with claim buttons, seasonal event milestone progression bar.
- **Achievements**: List of progressive and hidden achievements with progress bars and reward claims.
- **Profile & Social**: Pet details (DNA, age, bond level, equip 3 slots: Head, Body, Accessory), public profile card, player search, room discovery (costs 1 gem), favorite rooms list.
- **Settings**: Audio volume sliders (Master, Music, SFX, test button), Graphics toggles (Quality, FPS limit, Day/Night toggle, VSync), Controls, Accessibility (High contrast, Large text, Reduce motion), Language dropdown (EN, IT, ES, FR), Save/Backup management.
- **Tutorial Overlay**: Guided spotlight steps highlighting HUD, feeding, inventory, shop, and closing.

---

# Key Asset & Context Architecture

## Folder Structure
```
Assets/
├── Scripts/
│   ├── Core/               # GameManager, TimeManager, SaveManager, EconomyManager
│   ├── Pet/                # PetDNA, PetStats, PetController, PetStateMachine, PetProfile
│   ├── Room/               # RoomManager, FurnitureItem, PlacementGrid, Light2DController
│   ├── Inventory/          # ItemData (SO), InventoryManager, ConsumableItem, EquipmentItem
│   ├── Shop/               # ShopManager, ShopItemData
│   ├── Minigames/          # MinigameManager, ReactionTimeGame, MemoryMatchGame, EndlessRunnerGame
│   ├── UI/                 # UIManager, HUDController, WindowView base class, Dialogs, Toasts
│   ├── Events/             # DailyRewardManager, SeasonalEventManager, AchievementManager
│   ├── Social/             # SocialManager, ProfileData
│   └── Audio/              # AudioManager, SoundEffectsSO
├── ScriptableObjects/      # Definitions for Species, Items, Eggs, Achievements, EventMilestones
├── Prefabs/                # UI screens, Pet views, Furniture objects, Minigame prefabs
├── Audio/                  # SFX & Music clips
├── Sprites/                # UI icons, Pet parts, Furniture tiles, Egg graphics
└── Settings/               # Preset settings, Input Actions, Render Pipeline config
```

## Key Classes & Data Interfaces
- `PetDNA`: `SpeciesType`, `Rarity`, `PrimaryColor`, `SecondaryColor`, `BodyShape`, `SpecialTraits` (list), `Mutations` (list), `PersonalityTraits` (list).
- `PetStats`: `float Hunger`, `Energy`, `Happiness`, `Hygiene`, `Boredom`, `Health`, `BondLevel`, `XP`, `Level`, `Age`, `Generation`.
- `SaveData`: Single comprehensive serializable data structure for pet stats, DNA, inventory items, installed furniture positions, currency balances, streak data, achievements, tutorial state, settings.
- `ItemData` (ScriptableObject): `ItemID`, `ItemName`, `ItemType` (Consumable, Equip, Decor, Material), `DecorSurfaceType` (Floor, Wall), `CostCoins`, `CostGems`, `StatModifiers` (Hunger, Energy, etc.), `Icon`.

---

# Implementation Steps

### Phase 1: Core Framework & Data Models
- **Step 1**: Implement core data structures (`PetDNA`, `PetStats`, `ItemData`, `SaveData`) and `SaveManager` with rotating backups and offline time delta calculation.
  - *Assigned role*: developer
  - *Dependencies*: None
  - *Parallelizable*: No
- **Step 2**: Implement `GameManager`, `TimeManager` (Day/Night cycle using system clock and URP 2D `Light2D`), and `EconomyManager` (Coins, Gems, daily cap, wallet cap).
  - *Assigned role*: developer
  - *Dependencies*: Step 1
  - *Parallelizable*: No

### Phase 2: Pet Logic & Care Systems
- **Step 3**: Implement `PetStateMachine` (Idle, Eating, Playing, Bathing, Sleeping, Sick, Dirty, Dead) and stat decay/recovery tick loops.
  - *Assigned role*: developer
  - *Dependencies*: Step 1, Step 2
  - *Parallelizable*: No
- **Step 4**: Implement procedural DNA generator (`PetDNAGenerator`) for species, rarities, colors, mutations, and hidden favorite foods/toys discovery logic.
  - *Assigned role*: developer
  - *Dependencies*: Step 1
  - *Parallelizable*: Yes (can run alongside Step 3)
- **Step 5**: Implement Care Action handlers (Feed, Clean, Bath, Sleep/Wake, Play, Cure) with condition checks, stat previews, and feedback.
  - *Assigned role*: developer
  - *Dependencies*: Step 3, Step 4
  - *Parallelizable*: No

### Phase 3: Room & Inventory Systems
- **Step 6**: Implement `InventoryManager` (slot capacity, item types, drag-and-drop support, favorites discovery toast).
  - *Assigned role*: developer
  - *Dependencies*: Step 1, Step 2
  - *Parallelizable*: Yes
- **Step 7**: Implement 2D Room Decoration system (`RoomManager`, floor vs wall placement surface validation, furniture dragging, rotation, recall).
  - *Assigned role*: developer
  - *Dependencies*: Step 6
  - *Parallelizable*: No

### Phase 4: Economy, Shop & Meta Systems
- **Step 8**: Implement `ShopManager` (Soft/Hard currency items, item previews, purchase validation with inventory capacity checks, premium bundles).
  - *Assigned role*: developer
  - *Dependencies*: Step 2, Step 6
  - *Parallelizable*: No
- **Step 9**: Implement `DailyRewardManager` (7-day login calendar, streak reset/claim logic) and `SeasonalEventManager`.
  - *Assigned role*: developer
  - *Dependencies*: Step 2, Step 8
  - *Parallelizable*: Yes
- **Step 10**: Implement `AchievementManager` (progressive & hidden achievement tracking, reward distribution).
  - *Assigned role*: developer
  - *Dependencies*: Step 2, Step 8
  - *Parallelizable*: Yes

### Phase 5: Mini-Games Subsystem
- **Step 11**: Implement `MinigameManager` base hub and the **Reaction Time** minigame (false start penalty, score calculation, rewards).
  - *Assigned role*: developer
  - *Dependencies*: Step 2
  - *Parallelizable*: Yes
- **Step 12**: Implement **Memory Match** minigame (card flip, match logic, move counter penalties, score & rewards).
  - *Assigned role*: developer
  - *Dependencies*: Step 11
  - *Parallelizable*: Yes
- **Step 13**: Implement **Endless Runner** 2D minigame (jump physics, obstacle spawning, increasing speed, score & rewards).
  - *Assigned role*: developer
  - *Dependencies*: Step 11
  - *Parallelizable*: Yes

### Phase 6: UI, Audio, Settings & Onboarding
- **Step 14**: Build UIManager and HUD Controller (stat bars with critical/low thresholds, currency headers, day/night indicator, care action bar with stat previews).
  - *Assigned role*: developer
  - *Dependencies*: Step 3, Step 5, Step 8
  - *Parallelizable*: No
- **Step 15**: Build UI Windows: Main Menu, Egg Carousel & Hatching, Inventory, Shop, Minigame Hub, Events, Achievements, Profile & Social view, Goodbye/New Egg overlay.
  - *Assigned role*: developer
  - *Dependencies*: Step 14
  - *Parallelizable*: No
- **Step 16**: Implement `AudioManager` (AudioMixer routing for Master, Music, SFX, UI clicks, care action sounds, minigame audio) and `SettingsManager` (Audio, Graphics, Accessibility, Localization EN/IT/ES/FR support).
  - *Assigned role*: developer
  - *Dependencies*: Step 14
  - *Parallelizable*: Yes
- **Step 17**: Implement `TutorialManager` (Interactive onboarding spotlight sequence covering HUD, feed action, inventory, shop).
  - *Assigned role*: developer
  - *Dependencies*: Step 14, Step 15
  - *Parallelizable*: No

### Phase 7: Verification & Final Polish
- **Step 18**: Complete end-to-end integration testing, offline progress simulation checks, save/load recovery verification, and play mode validation.
  - *Assigned role*: developer
  - *Dependencies*: Steps 1-17
  - *Parallelizable*: No

---

# Verification & Testing

## Key Test Cases
1. **Save/Load & Offline Progression**:
   - Save game, modify system time forward by 4 hours, boot game -> verify stats decayed accurately capped at max offline hours, and Pet state updated accordingly.
   - Force save corruption or missing file -> verify backup restoration recovers previous clean save.
2. **Pet DNA & Hatching**:
   - Hatch eggs from different themes -> verify unique visual DNA, species traits, rarity distribution, and favorite food/toy generation.
3. **Care Actions & Stat Locks**:
   - Try to play at night or while pet is sick/sleeping -> verify action is blocked with an informative UI toast.
   - Hover care buttons -> verify UI stat bars show green/red delta previews.
4. **Room Decoration Surface Validation**:
   - Attempt to place floor rug on wall or wallpaper on floor -> verify placement is rejected.
   - Drag furniture item back to inventory -> verify item is restored to inventory count.
5. **Mini-Games Verification**:
   - Complete Reaction Time, Memory Match, and Endless Runner mini-games on difficulty 1 and 5 -> verify accurate score, record updates, stat boosts, and coin/XP payouts.
6. **Localization & Accessibility**:
   - Toggle language between EN, IT, ES, FR in Settings -> verify all UI strings translate seamlessly without text clipping.
