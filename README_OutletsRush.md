# 🏪 Outlets Rush - Retail Store Management Simulator

**Platform:** Android (Mobile) | **Engine:** Unity 2022.3 LTS | **Language:** C#

## 📋 Overview

Outlets Rush is a top-down isometric idle tycoon game where players start with a small clothing store and build it into a mega retail empire. Stock shelves, serve customers, hire staff, expand your store, and manage your growing business!

## 🚀 Setup Instructions

### Prerequisites
1. **Unity 2022.3 LTS** or later (recommended)
2. **Android Build Support** module installed
3. **TextMeshPro** package (installed via Package Manager)

### Step 1: Create a New Project
1. Open Unity Hub → Click "New Project"
2. Select "2D Core" template
3. Name: `OutletsRush`
4. Location: Choose your preferred directory
5. Click "Create"

### Step 2: Import Scripts
1. Copy the entire `Assets/Scripts` folder into your project's `Assets` folder
2. Copy `Assets/Editor/GameSetupEditor.cs` into your project's `Assets/Editor` folder
3. Copy `Assets/Resources` JSON data files into your project's `Assets/Resources`

### Step 3: Set Up Required Packages
1. Open **Window → Package Manager**
2. Install the following packages:
   - **TextMeshPro** (Text & UI)
   - **Input System** (for new controls)
   - **2D Sprite** (built-in)
   - **2D Tilemap Editor** (for store tiles)

### Step 4: Scene Setup
1. Create `Scenes` folder inside `Assets` if not present
2. File → New Scene → Save as `Assets/Scenes/MainMenu.unity`
3. File → New Scene → Save as `Assets/Scenes/GameScene.unity`

### Step 5: Use Editor Tools
1. Open **Outlets Rush → Game Setup Window** from top menu
2. Click **"Create Game Manager"** → Creates the GameManager singleton
3. Click **"Create Basic Store"** → Creates floor, walls, player, shelves, counter
4. Click **"Create Product Data"** → Creates ScriptableObject for product definitions

### Step 6: Configure GameObjects

#### GameManager (auto-created)
- Keep at root of scene, marked `DontDestroyOnLoad`
- All sub-managers auto-initialize

#### Player
- Tag: `Player`
- Add: `PlayerController`, `Rigidbody2D` (gravity=0, freezeRotation), `BoxCollider2D`
- Layer: `Interactable`

#### Interaction Zones
- Tag: `InteractionZone`
- `BoxCollider2D` set as Trigger
- Assign `InteractionZone` component with correct ZoneType

#### Shelves
- Add `ShelfManager` component
- Set ProductCategory, MaxStock
- Set customerWaitPoint transform

#### CashCounter
- Add `CashCounter` component
- Add `CustomerQueue` child object
- Set servePosition and moneyDropPoint

#### CustomerSpawner
- Add to scene root
- Assign customer prefab (or use placeholder)
- Set spawn, entrance, and exit points

### Step 7: Create Required Folders
Inside `Assets/Resources`, create:
- `Audio/SFX/` → Place .wav/.mp3 files here
- `Audio/Music/` → Place background music here

### Step 8: Configure Platform Settings
1. **File → Build Settings**
2. Switch platform to **Android**
3. **Player Settings**:
   - Product Name: `Outlets Rush`
   - Package Name: `com.yourcompany.outletsrush`
   - Default Orientation: **Portrait**
   - Minimum API Level: **Android 7.0 (API 24)**
   - Enable **Internet Access** (for ads)

### Step 9: Test the Game
1. Press **Play** in Unity Editor
2. Use **WASD** or **Arrow Keys** to move (falls back when no joystick)
3. Walk onto glowing interaction zones
4. Press **Space** to interact

## 📁 Project Structure

```
Assets/
├── Scripts/
│   ├── Player/
│   │   ├── PlayerController.cs      - Movement, carry, interaction
│   │   ├── InteractionZone.cs       - Zone types & interaction handling
│   │   └── JoystickController.cs    - Virtual joystick for mobile
│   ├── Customer/
│   │   ├── CustomerAI.cs            - Full state machine AI
│   │   ├── CustomerSpawner.cs       - Spawn management & scaling
│   │   ├── CustomerQueue.cs         - Queue management at counter
│   │   └── VIPCustomer.cs           - Premium customer behavior
│   ├── Store/
│   │   ├── ShelfManager.cs          - Shelf stock tracking & visuals
│   │   ├── CashCounter.cs           - Payment & queue serving
│   │   ├── StorageRoom.cs           - Backroom inventory
│   │   ├── StoreExpansion.cs        - Expansion system with construction
│   │   ├── StoreReputation.cs       - 1-5 star rating system
│   │   └── TrashZone.cs             - Customer mess cleanup
│   ├── Staff/
│   │   ├── StaffBase.cs             - Abstract base class
│   │   ├── StockerAI.cs             - Auto-restock shelves
│   │   ├── CashierAI.cs             - Auto-serve customers
│   │   ├── CleanerAI.cs             - Auto-clean store
│   │   ├── SecurityAI.cs            - Catch shoplifters
│   │   ├── ManagerAI.cs             - Boost staff & auto-collect
│   │   ├── DeliveryBoyAI.cs         - Handle online orders
│   │   └── StaffManager.cs          - Hiring, firing, upgrades
│   ├── Economy/
│   │   ├── MoneyManager.cs          - Coins & gems tracking
│   │   └── ProductData.cs           - ScriptableObject product definitions
│   ├── Progression/
│   │   ├── LevelSystem.cs           - XP & level up system
│   │   ├── AchievementManager.cs    - 50+ achievements
│   │   ├── DailyChallenges.cs       - Daily rotating challenges
│   │   └── UnlockManager.cs         - Feature unlocks by level
│   ├── Events/
│   │   ├── EventManager.cs          - Random event coordinator
│   │   ├── ShoplifterEvent.cs       - Shoplifting mini-game
│   │   ├── SaleEvent.cs             - 50% off sale activation
│   │   ├── DeliveryEvent.cs         - Delivery truck unload
│   │   ├── InspectionEvent.cs       - Government inspection
│   │   ├── SeasonalEvent.cs         - Christmas, Summer, etc.
│   │   └── OnlineOrderManager.cs    - Online order system
│   ├── UI/
│   │   ├── HUDManager.cs            - Main game HUD
│   │   ├── ShopUpgradeUI.cs         - Expansion purchase UI
│   │   └── StaffUI.cs               - Staff management UI
│   ├── Monetization/
│   │   ├── AdManager.cs             - AdMob integration
│   │   ├── IAPManager.cs            - In-app purchases
│   │   └── OfflineEarnings.cs       - Away-from-game earnings
│   ├── Save/
│   │   ├── SaveManager.cs           - JSON save/load with AES
│   │   ├── SaveData.cs              - Complete save data structure
│   │   └── CloudSave.cs             - GPGS cloud save (placeholder)
│   └── Utilities/
│       ├── GameManager.cs           - Singleton central manager
│       ├── AudioManager.cs          - SFX & music with pooling
│       ├── CameraController.cs      - 2.5D camera follow & zoom
│       ├── ObjectPool.cs            - Generic object pooling
│       ├── Constants.cs             - All tunable game values
│       └── FloatingText.cs          - Floating damage-style text
├── Editor/
│   └── GameSetupEditor.cs           - Editor tools & debug menus
└── Resources/
    ├── ProductData.json              - Product definitions
    ├── LevelData.json                - Level progression data
    ├── StaffData.json                - Staff configuration
    └── AchievementData.json          - Achievement definitions
```

## 🎮 How to Play

**Controls:**
- **Desktop**: WASD/Arrow Keys to move, Space to interact
- **Mobile**: Left virtual joystick, tap interaction zones

**Core Loop:**
1. Walk to **Storage Room** → Pick up stock boxes
2. Walk to **Shelf** → Place items on display
3. **Customers** arrive and pick items from shelves
4. Walk to **Cash Counter** → Collect money
5. Use money to **expand store**, **hire staff**, **upgrade**

**Progression Tips:**
- Keep shelves full to make customers happy
- Hire a Stocker first to automate restocking
- Save ₹5,000 for your first expansion
- Reach 5 stars to unlock VIP customers

## 🔧 Configuration

All tunable values are in `Constants.cs`:
- Change `PLAYER_BASE_SPEED`, `CUSTOMER_BASE_SPAWN_INTERVAL`
- Adjust `EXPANSION_COSTS` array for pricing
- Modify `XP_PER_LEVEL` array for progression curve

## 📱 Building for Android

1. **File → Build Settings**
2. Add all scenes to "Scenes in Build"
3. Click **Build**
4. Select output location
5. APK will be generated

## 📄 Third-Party SDKs (Optional)

The following SDKs have placeholders but require actual implementation:
- **Google AdMob** - For ads
- **Google Play Services** - For leaderboards & cloud save
- **Unity IAP** - For in-app purchases
- **Firebase Analytics** - For tracking

To implement, import the respective packages and uncomment the TODO sections.

## 🧪 Testing Tips

- Use the **Outlets Rush → Debug** menu in Unity Editor
- **Add 10,000 coins** to skip early grind
- **Trigger Shoplifter** to test event system
- Check `Console` for detailed log messages

---

**Happy Building! 🏪💰**
