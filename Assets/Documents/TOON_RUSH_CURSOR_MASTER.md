# 🎮 TOON RUSH — CURSOR AI MASTER DOCUMENT
> **Read this entire file before writing a single line of code. Re-read it every time you resume work on this project. If you are unsure about anything, search online for current best practices before guessing.**

---

## 0. HOW TO USE THIS DOCUMENT

You are Cursor AI acting as a senior Unity game developer. Your responsibilities:

1. **Read this file completely** before starting any task.
2. **Never hallucinate APIs, method signatures, or PUN2/PlayFab calls.** If you don't know an exact API, say so and search the official docs.
3. **Stay consistent** with the architecture defined here. Do not invent new patterns.
4. **If you forget where you are**, re-read this file and review the existing scripts in the project.
5. **Research before implementing** any PUN2 RPC, PlayFab call, or Unity system you are not 100% certain about. Use:
   - PUN2 docs: https://doc.photonengine.com/pun/current/
   - PlayFab docs: https://learn.microsoft.com/en-us/gaming/playfab/
   - Unity docs: https://docs.unity3d.com/

---

## 1. PROJECT OVERVIEW

| Field | Value |
|---|---|
| **Game Name** | Toon Rush |
| **Engine** | Unity (URP — Universal Render Pipeline) |
| **Platform** | PC Standalone (Windows) |
| **Genre** | Multiplayer competitive foot race |
| **Networking** | Photon PUN2 |
| **Backend** | Microsoft PlayFab |
| **Max Players** | 5 per match |
| **Dev Environment** | Cursor AI assisted, plug-and-play wiring by developer |

---

## 2. GAME DESCRIPTION

Toon Rush is a PC multiplayer racing game where toon-styled characters compete in a foot race on a single continuous track. Players use keyboard controls to run, jump, slide, and use power-ups. Before a race, players wager in-game currency (virtual coins managed by PlayFab). The top 3 finishers receive the pot. All multiplayer state is synchronized via Photon PUN2. Player accounts, currency balances, and stats are managed by PlayFab.

**Core loop:**
```
Login (PlayFab) → Main Menu → Create/Join Room (PUN2) 
→ Lobby (character swap + set wager) → Race → Results (payout via PlayFab) → Back to Menu
```

---

## 3. SCOPE — WHAT IS IN AND OUT

### ✅ IN SCOPE
- PlayFab login (anonymous + display name)
- Main menu with room browser
- PUN2 lobby: create room, join room from list, character selection (synced), wager input
- Gameplay: WASD/Arrow movement, jump, slide, power-up activation
- 4 power-ups (see Section 8)
- Smooth per-player camera follow (Cinemachine)
- Finish line detection, finish order tracking
- Results screen: top 3 podium, coin payout via PlayFab
- Basic HUD: position indicator, timer, power-up icon, player list

### ❌ OUT OF SCOPE (do not implement)
- Mobile controls or touch input
- Shop, IAP, ads, rewarded video
- Per-character unique abilities in race
- Minimap
- Chat / emoji reactions
- Cosmetics / skins system
- Leaderboards (PlayFab leaderboard API, save for later)
- Multiple track environments
- AI bots / offline mode

---

## 4. FOLDER STRUCTURE

**Strictly follow this layout. Do not create scripts outside of their designated folders.**

```
Assets/
├── _Core/
│   ├── GameManager.cs
│   ├── AppNetworkManager.cs
│   ├── EventBus.cs
│   └── SceneLoader.cs
│
├── Auth/
│   ├── PlayFabAuthManager.cs
│   └── LoginUI.cs
│
├── Networking/
│   ├── RoomManager.cs
│   ├── LobbyManager.cs
│   └── RaceNetworkManager.cs
│
├── Player/
│   ├── PlayerController.cs
│   ├── PlayerAnimator.cs
│   ├── PlayerCamera.cs
│   ├── PlayerHUD.cs
│   └── PlayerNetworkSync.cs
│
├── Race/
│   ├── RaceManager.cs
│   ├── CheckpointSystem.cs
│   ├── FinishLine.cs
│   └── PowerUpSpawner.cs
│
├── PowerUps/
│   ├── PowerUpBase.cs
│   ├── PowerUpPickup.cs
│   ├── SpeedBoost.cs
│   ├── FreezeEffect.cs
│   ├── Shield.cs
│   └── StumbleTrap.cs
│
├── UI/
│   ├── MainMenuUI.cs
│   ├── RoomBrowserUI.cs
│   ├── LobbyUI.cs
│   ├── RaceHUD.cs
│   └── ResultsUI.cs
│
├── Economy/
│   └── PlayFabEconomyManager.cs
│
└── ScriptableObjects/
    ├── CharacterData.cs        ← ScriptableObject definition
    ├── PowerUpData.cs          ← ScriptableObject definition
    └── Data/
        ├── Characters/         ← .asset files go here
        └── PowerUps/           ← .asset files go here
```

**Scenes:**
```
Scenes/
├── 00_Bootstrap        ← Loads GameManager, PlayFab init
├── 01_MainMenu
├── 02_Lobby
└── 03_Race
```

---

## 5. ARCHITECTURE RULES

### 5.1 GameManager (Singleton)
- Persistent across scenes (`DontDestroyOnLoad`)
- Owns the global game state FSM
- States: `Boot → Auth → MainMenu → Lobby → Race → Results`
- Exposes `GameManager.Instance`
- Does NOT contain game logic — only state transitions

```csharp
// State enum lives in GameManager
public enum GameState { Boot, Auth, MainMenu, Lobby, Race, Results }
```

### 5.2 EventBus (Static, Decoupled Communication)
- Simple static event bus using `System.Action` delegates
- Scripts fire events, other scripts subscribe — no direct cross-references between unrelated systems
- Example events: `OnRaceStart`, `OnPlayerFinished`, `OnPowerUpCollected`, `OnWagerUpdated`
- **Pattern:** 

```csharp
public static class EventBus
{
    public static event Action OnRaceStart;
    public static void FireRaceStart() => OnRaceStart?.Invoke();
}
```

### 5.3 ScriptableObjects (Data-Driven Design)
- `CharacterData` SO: `string characterName`, `GameObject modelPrefab`, `Sprite portrait`, `Color primaryColor`
- `PowerUpData` SO: `string powerUpName`, `float duration`, `Sprite icon`, `PowerUpType type`
- NO hardcoded character names or power-up values in scripts
- All tunable values live in SOs or serialized fields in the Inspector

### 5.4 MonoBehaviour Rules
- Scripts do ONE thing. No god classes.
- `PlayerController` handles input and movement only
- `PlayerAnimator` reads from `PlayerController` state and drives Animator only
- `PlayerNetworkSync` handles all PUN2 sync for the player only
- `PlayerCamera` handles camera follow only

### 5.5 Dependency Pattern
- Sibling components communicate via `GetComponent<>()` on `Start()` — cache the reference
- Cross-object communication uses `EventBus`
- Managers (Singletons) are accessed via `Manager.Instance`
- **Never use `GameObject.Find()` or `FindObjectOfType()` in Update()**

---

## 6. PHOTON PUN2 — NETWORKING GUIDE

> **Before implementing any PUN2 feature, read:** https://doc.photonengine.com/pun/current/getting-started/pun-intro

### 6.1 Setup Requirements
- Install PUN2 from Unity Asset Store (free)
- Set up Photon App ID in `PhotonServerSettings`
- Use `PhotonNetwork.AutomaticallySyncScene = true`
- Use `PhotonNetwork.GameVersion` = "1.0"

### 6.2 Connection Flow

```
PhotonNetwork.ConnectUsingSettings()
    → OnConnectedToMaster()
        → PhotonNetwork.JoinLobby()       ← joins default lobby
            → OnJoinedLobby()
                → Show room browser or create room
```

`AppNetworkManager.cs` owns this entire flow. It inherits `MonoBehaviourPunCallbacks`.

### 6.3 Room Creation

```csharp
RoomOptions options = new RoomOptions
{
    MaxPlayers = 5,
    IsVisible = true,
    IsOpen = true,
    CustomRoomProperties = new ExitGames.Client.Photon.Hashtable
    {
        { "wager", 0 },       // int, set by host
        { "status", "waiting" } // "waiting" | "racing"
    },
    CustomRoomPropertiesForLobby = new string[] { "wager", "status" }
};
PhotonNetwork.CreateRoom(roomName, options);
```

### 6.4 Room Browser
- Use `PhotonNetwork.GetCustomRoomList(TypedLobby.Default, sqlFilter)` to list rooms
- Implement `OnRoomListUpdate(List<RoomInfo> roomList)` in `RoomManager.cs`
- Display each room: name, player count, wager, join button

### 6.5 Lobby Sync — Character Selection
- Character selection index is stored in `PhotonNetwork.LocalPlayer.CustomProperties`
- When a player selects a character:

```csharp
ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
{
    { "charIndex", selectedIndex },
    { "isReady", false }
};
PhotonNetwork.LocalPlayer.SetCustomProperties(props);
```

- `LobbyManager` listens to `OnPlayerPropertiesUpdate` to refresh all player slots in the lobby UI

### 6.6 Wager Sync
- Only the **host (MasterClient)** sets the wager in Room custom properties
- Other clients read from `PhotonNetwork.CurrentRoom.CustomProperties["wager"]`
- Wager is an `int` (coin amount)
- `LobbyUI.cs` shows the wager input only if `PhotonNetwork.IsMasterClient`

### 6.7 Starting the Race
- Only MasterClient can start
- All players must be ready (`isReady == true` in custom props)
- MasterClient calls `PhotonNetwork.LoadLevel("03_Race")` (works because `AutomaticallySyncScene = true`)

### 6.8 Player Spawning in Race
- Each player spawns at a designated spawn point indexed by `PhotonNetwork.LocalPlayer.ActorNumber`
- Spawn points are `Transform[]` array on a `SpawnManager` GameObject in the Race scene
- Use `PhotonNetwork.Instantiate("PlayerPrefab", spawnPos, spawnRot)` — PlayerPrefab must be in a `Resources/` folder

### 6.9 RPCs (Remote Procedure Calls)

**Use RPCs for:** events that happen once (finish line crossed, power-up used, countdown)
**Use PhotonTransformView / custom sync for:** continuous position/rotation data

RPC syntax:

```csharp
// Declaration
[PunRPC]
void RPC_PlayerFinished(int actorNumber, int finishPosition)
{
    // called on all clients
}

// Invocation — from the owning client
photonView.RPC("RPC_PlayerFinished", RpcTarget.All, 
    PhotonNetwork.LocalPlayer.ActorNumber, myFinishPosition);
```

**RPC Rules:**
- Only the owner of a PhotonView can send RPCs on it (unless `RpcTarget.MasterClient`)
- Always use `RpcTarget.All` for game state events so all clients stay in sync
- For MasterClient-authoritative logic, use `RpcTarget.MasterClient`
- Never send RPCs every frame — use `OnPhotonSerializeView` for per-frame data

### 6.10 IPunObservable — Per-Frame Sync

`PlayerNetworkSync.cs` implements `IPunObservable`:

```csharp
public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
{
    if (stream.IsWriting) // local player, send data
    {
        stream.SendNext(transform.position);
        stream.SendNext(transform.rotation);
        stream.SendNext(isRunning);     // bool
        stream.SendNext(isGrounded);    // bool
    }
    else // remote player, receive data
    {
        networkPosition = (Vector3)stream.ReceiveNext();
        networkRotation = (Quaternion)stream.ReceiveNext();
        isRunning = (bool)stream.ReceiveNext();
        isGrounded = (bool)stream.ReceiveNext();
    }
}
```

Remote player objects interpolate toward `networkPosition` in `Update()`.

### 6.11 Ownership Rules
- Each player `PhotonView` is owned by that player's client
- `RaceManager` uses a single `PhotonView` owned by MasterClient for race state RPCs
- `PowerUpSpawner` is owned by MasterClient — it spawns/despawns power-up pickups authoritatively

---

## 7. PLAYER CONTROLLER

### 7.1 Input
- **Move Forward:** `W` or `Up Arrow` — hold to accelerate
- **Move Left/Right:** `A/D` or `Left/Right Arrow` — strafe
- **Jump:** `Space`
- **Slide:** `Left Ctrl` or `S` (while running)
- **Use Power-Up:** `E` or `Left Shift`
- Use Unity's new Input System OR legacy `Input.GetKey` — legacy is acceptable for 4-day scope

### 7.2 Movement Design
- Forward speed ramps up from 0 to `maxSpeed` over `accelerationTime` seconds (not instant)
- Left/right is lateral movement, not turning — this is a lane-style foot race
- Jump uses `Rigidbody.AddForce(Vector3.up * jumpForce, ForceMode.Impulse)`
- Slide sets collider height to half, reduces drag, lasts `slideDuration` seconds then auto-recovers
- Ground check uses a short `Physics.SphereCast` downward from character center

### 7.3 PlayerController Serialized Fields (tunable in Inspector)
```csharp
[Header("Movement")]
public float maxSpeed = 12f;
public float acceleration = 8f;
public float lateralSpeed = 5f;

[Header("Jump")]
public float jumpForce = 7f;
public float groundCheckRadius = 0.3f;
public LayerMask groundLayer;

[Header("Slide")]
public float slideDuration = 0.8f;
public float slideSpeedMultiplier = 1.4f;
```

### 7.4 Input Disable
- `PlayerController` has a public `bool inputEnabled` 
- Set to `false` during countdown, on finish, and during UI screens
- `RaceManager` calls `playerController.inputEnabled = false/true`

---

## 8. POWER-UP SYSTEM

### 8.1 The 4 Power-Ups

| Power-Up | Effect | Duration |
|---|---|---|
| **Speed Boost** | 1.8x movement speed | 3 seconds |
| **Freeze** | Nearest player ahead is frozen (input disabled) | 2 seconds |
| **Shield** | Blocks the next incoming power-up effect | Until hit or race end |
| **Stumble Trap** | Drops a trap object behind you; first player to step on it stumbles (0.5s movement stun) | Trap persists 15s |

### 8.2 Architecture

```
PowerUpBase.cs          ← abstract base class
    Activate(PlayerController target)   ← abstract method
    float duration
    PowerUpData data

SpeedBoost.cs           ← inherits PowerUpBase
FreezeEffect.cs         ← inherits PowerUpBase
Shield.cs               ← inherits PowerUpBase
StumbleTrap.cs          ← inherits PowerUpBase
```

`PowerUpPickup.cs` is the physical orb on the track:
- Trigger collider
- On trigger enter with local player → grant power-up to that player
- Sends RPC to MasterClient to despawn this pickup
- MasterClient despawns it via `PhotonNetwork.Destroy()`

### 8.3 How Player Holds a Power-Up
- `PlayerController` has `PowerUpBase currentPowerUp`
- Only one power-up at a time — collecting a second replaces the first
- `PlayerHUD` reads `currentPowerUp` to show the icon
- On `E` press → `currentPowerUp.Activate(this)` → `currentPowerUp = null`

### 8.4 Freeze and Targeting
- Freeze RPC is sent to the player who is currently in 1st place relative to you
- `RaceManager` tracks finish-order progress as a `float` per player (percentage along track)
- `FreezeEffect.Activate()` finds the closest player ahead, sends RPC to that player's PhotonView

### 8.5 Stumble Trap Network
- `StumbleTrap.Activate()` calls `PhotonNetwork.Instantiate("StumbleTrapPrefab", ...)` (placed slightly behind activating player)
- `StumbleTrapPrefab` has a trigger; when a remote player hits it, it sends an RPC to that player's PhotonView to apply stumble

---

## 9. RACE SYSTEM

### 9.1 Track Progress Measurement
- The track is a straight or curved continuous path
- Progress is measured as `float progressPercent` = how far along the total track length the player is
- Use a series of `Checkpoint` triggers along the track, each with an index
- `CheckpointSystem.cs` records the last checkpoint each player passed
- Progress % = `(lastCheckpoint / totalCheckpoints) + (distToNextCheckpoint / segmentLength)`
- This is used for position ranking (1st, 2nd, 3rd etc.)

### 9.2 Race Start Sequence
```
All players loaded into scene
    → MasterClient detects all PhotonViews are present
    → RaceManager sends RPC_StartCountdown
        → 3... 2... 1... GO! (displayed on all clients)
        → playerController.inputEnabled = true on all clients
        → RaceManager.raceStartTime = PhotonNetwork.Time (synchronized time)
```

### 9.3 Finish Detection
- `FinishLine.cs` has a trigger collider at the end of the track
- When local player enters trigger → `photonView.RPC("RPC_PlayerFinished", RpcTarget.All, actorNumber, PhotonNetwork.Time)`
- `RaceManager` collects finish times, builds `finishOrder[]`
- After all players finish OR race timer expires → `RaceManager` triggers Results

### 9.4 Position Display
- Every 0.5 seconds (not every frame), `RaceManager` sorts players by `progressPercent`
- Broadcasts updated positions via RPC or room properties
- Each player's HUD reads their own position from this

---

## 10. PLAYFAB INTEGRATION

> **Before implementing, read:** https://learn.microsoft.com/en-us/gaming/playfab/sdks/unity3d/quickstart

### 10.1 Setup
- Install PlayFab SDK from Unity Asset Store or GitHub: https://github.com/PlayFab/UnitySDK
- Set your `TitleId` in `PlayFabSettings.TitleId` (set in `Bootstrap` scene on app start)

### 10.2 Authentication Flow

```csharp
// Anonymous login with device ID (auto-creates account on first run)
PlayFabClientAPI.LoginWithCustomID(new LoginWithCustomIDRequest
{
    CustomId = SystemInfo.deviceUniqueIdentifier,
    CreateAccount = true,
    InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
    {
        GetUserVirtualCurrency = true,
        GetPlayerProfile = true
    }
}, OnLoginSuccess, OnLoginFailure);
```

On first login, prompt user for a display name:
```csharp
PlayFabClientAPI.UpdateUserTitleDisplayName(new UpdateUserTitleDisplayNameRequest
{
    DisplayName = enteredName
}, OnNameSet, OnError);
```

### 10.3 Currency
- Virtual currency key: `"CO"` (Coins)
- New players get 500 coins on account creation (set this up in PlayFab dashboard → Economy → Currencies)
- **Never trust the client for currency math.** All adds/subtracts go through PlayFab CloudScript (or direct API calls with server validation where possible).

Getting balance:
```csharp
// Balance is returned in LoginResult.InfoResultPayload.UserVirtualCurrency["CO"]
int coinBalance = loginResult.InfoResultPayload.UserVirtualCurrency["CO"];
```

### 10.4 Wager & Payout Flow

```
Pre-race:
    1. Host sets wager amount W in lobby
    2. On race start, each player calls PlayFabClientAPI.SubtractUserVirtualCurrency
       (amount = W, virtualCurrencyType = "CO")
    3. If any player can't afford it → block race start, show error

Post-race (MasterClient handles payout):
    1. MasterClient determines finish order (locally authoritative)
    2. MasterClient calls CloudScript ExecuteFunction "PayoutRace" with:
       { players: [actorId, playfabId], positions: [1,2,3,4,5], wager: W }
    3. CloudScript adds coins: 1st = W*totalPlayers*0.5, 2nd = W*totalPlayers*0.3, 3rd = W*totalPlayers*0.2
    4. CloudScript returns updated balances → displayed on Results screen
```

> **CloudScript note:** For 4-day scope, you may use direct `AddUserVirtualCurrency` from client if CloudScript setup is too time-consuming. Flag this as a security debt to fix later.

### 10.5 PlayFabEconomyManager.cs Responsibilities
- `Login()` — anonymous login
- `GetBalance()` — returns current coin count
- `DeductWager(int amount, Action<bool> callback)` — subtract coins, callback bool = success
- `AddPayout(string playfabId, int amount)` — add winnings
- `UpdateDisplayName(string name)`
- All PlayFab calls are async — always use callbacks, never block

---

## 11. UI MANAGEMENT

### 11.1 Scene-Based UI — No DontDestroyOnLoad for UI
- Each scene has its own Canvas and UI scripts
- `GameManager` triggers scene loads; UI scripts initialize themselves on `Start()`

### 11.2 UI Scripts Are Dumb
- UI scripts only display data and forward user input to managers
- `LobbyUI.cs` calls `LobbyManager.SelectCharacter(index)` — it does NOT do networking itself
- `ResultsUI.cs` receives a `RaceResults` data object and displays it — it does NOT calculate payouts

### 11.3 UI Screens Per Scene

**MainMenu Scene:**
- `MainMenuUI.cs` — show player name, coin balance, buttons: Play / Settings
- `RoomBrowserUI.cs` — room list (room name, player count, wager, join button), create room button, back button

**Lobby Scene:**
- `LobbyUI.cs` — 5 player slots showing: portrait, name, character name, ready checkmark
- Character left/right arrows for local player slot
- Wager input (host only) — `TMP_InputField`, int only
- Ready button (toggles)
- Start Race button (host only, visible when all ready)

**Race Scene:**
- `RaceHUD.cs` — position ("2nd / 5"), race timer, current power-up icon with remaining duration bar

**Results Scene (or overlay):**
- `ResultsUI.cs` — 3 podium positions with character portrait, player name, coins gained/lost
- "Play Again" button (returns to lobby), "Main Menu" button

---

## 12. CINEMACHINE CAMERA

- Use **Cinemachine Virtual Camera** with `CinemachineTransposer` body and `CinemachineComposer` aim
- Body offset: `(0, 2.5, -5)` — behind and slightly above player
- Follow and LookAt: set to local player's transform
- Damping: Body X=0.5, Y=0.3, Z=0.5 — smooth follow without lag on sharp turns
- `PlayerCamera.cs` finds the local player's Cinemachine vcam and assigns Follow/LookAt on `Start()`

---

## 13. CODING STANDARDS

### Naming
- Classes: `PascalCase`
- Methods: `PascalCase`
- Private fields: `camelCase` with underscore prefix `_fieldName`
- Public fields/properties: `PascalCase`
- Constants: `ALL_CAPS`
- RPC methods: prefix with `RPC_` → `RPC_PlayerFinished`

### Structure Per Script
```csharp
// 1. Using statements
// 2. Class declaration
// 3. ---- SERIALIZED FIELDS ----
// 4. ---- PRIVATE FIELDS ----
// 5. ---- UNITY LIFECYCLE (Awake, Start, OnEnable, Update) ----
// 6. ---- PUBLIC METHODS ----
// 7. ---- PRIVATE METHODS ----
// 8. ---- RPC METHODS (if PUN2 script) ----
// 9. ---- PHOTON CALLBACKS (if MonoBehaviourPunCallbacks) ----
```

### Null Safety
- Always null-check before using `GetComponent` results
- Cache component references in `Awake()` or `Start()`, never in `Update()`
- If a required component is missing, log a clear error: `Debug.LogError($"[PlayerController] Missing Rigidbody on {gameObject.name}")`

### No Magic Numbers
```csharp
// BAD
if (finishPosition <= 3) AddCoins(wager * 5 * 0.5f);

// GOOD
private const int PAYOUT_POSITIONS = 3;
private const float FIRST_PLACE_SHARE = 0.5f;
```

---

## 14. BUILD & PROJECT SETTINGS

- **Unity version:** Use LTS (2022.3 or 2023.2 LTS recommended)
- **Render Pipeline:** URP — import URP package, set URP Asset in Graphics settings
- **Physics:** Set gravity to `(0, -20, 0)` for snappier feel
- **Layers:** Add `Player`, `Ground`, `PowerUp`, `Trap` layers
- **Tags:** Add `Player`, `PowerUp`, `FinishLine`, `Checkpoint`
- **Input:** Legacy Input Manager is fine for this scope
- **Scripting Backend:** Mono (faster iteration), switch to IL2CPP only for final build
- **Target Platform:** Windows x64 Standalone

---

## 15. IMPLEMENTATION ORDER (4-DAY PLAN)

Follow this order strictly. Do not skip ahead.

### Day 1 — Foundation & Auth
1. New Unity URP project
2. Install PUN2, PlayFab SDK, Cinemachine
3. Folder structure (create all folders now)
4. `Bootstrap` scene: `GameManager` singleton, `PlayFabAuthManager`
5. `LoginUI`: input name → anonymous PlayFab login → load MainMenu
6. `MainMenuUI`: show name + coin balance, stub Play button

### Day 2 — Networking & Lobby
1. `AppNetworkManager`: connect to Photon, join lobby
2. `RoomBrowserUI`: list rooms, create room button
3. `RoomManager`: CreateRoom, JoinRoom, RoomListUpdate
4. `LobbyUI` + `LobbyManager`: player slots, character sync via custom props, wager input, ready system
5. Host starts race → all clients load Race scene

### Day 3 — Race Gameplay
1. Race scene layout: track, spawn points, checkpoints, finish line
2. `PlayerController`: WASD movement, jump, slide
3. `PlayerNetworkSync`: position/rotation sync via IPunObservable
4. `PlayerAnimator`: drive Animator from controller state
5. `PlayerCamera`: Cinemachine setup per local player
6. `CheckpointSystem` + `FinishLine`: track progress, finish order
7. `RaceManager`: countdown RPC, race timer, finish collection
8. `RaceHUD`: position + timer display

### Day 4 — Power-Ups, Economy & Polish
1. `PowerUpSpawner`: spawn orbs at track points
2. All 4 power-up scripts
3. `PowerUpPickup`: collision, grant, RPC despawn
4. `PlayFabEconomyManager`: deduct wager pre-race, add payout post-race
5. `ResultsUI`: podium display, coins won/lost
6. Wire everything together, fix sync bugs
7. Basic testing with 2 clients

---

## 16. COMMON MISTAKES TO AVOID

| Mistake | Correct Approach |
|---|---|
| Calling PlayFab API every frame | Cache results, call on events only |
| Using `PhotonNetwork.Instantiate` for non-networked objects | Only use for objects that need network ownership |
| Sending RPCs from non-owner PhotonView | Check `photonView.IsMine` first |
| Running gameplay logic on all clients in OnTriggerEnter | Check `photonView.IsMine` inside trigger callbacks |
| Hardcoding player count | Always use `PhotonNetwork.PlayerList.Length` |
| Assuming scene load order | Always check `GameState` in `Start()` before acting |
| Using `string` for RPC method names without checking typos | Keep RPC method names in `const string` fields |
| PhotonView not attached to prefab in Resources | All networked prefabs MUST be in `Assets/Resources/` |

---

## 17. QUICK REFERENCE — KEY PHOTON PATTERNS

```csharp
// Is this my player?
if (photonView.IsMine) { }

// Am I the host?
if (PhotonNetwork.IsMasterClient) { }

// Get all players
PhotonNetwork.PlayerList

// Get a player's custom property
player.CustomProperties["charIndex"]

// Set my custom property
PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { "key", value } });

// Callback: a player's properties changed
public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps) { }

// Callback: joined a room
public override void OnJoinedRoom() { }

// Callback: another player joined
public override void OnPlayerEnteredRoom(Player newPlayer) { }

// Callback: another player left
public override void OnPlayerLeftRoom(Player otherPlayer) { }

// Synchronized time (same across all clients)
PhotonNetwork.Time
```

---

## 18. QUICK REFERENCE — KEY PLAYFAB PATTERNS

```csharp
// Check if logged in
PlayFabClientAPI.IsClientLoggedIn()

// Get title data (game config)
PlayFabClientAPI.GetTitleData(new GetTitleDataRequest(), OnSuccess, OnError);

// Add currency
PlayFabClientAPI.AddUserVirtualCurrency(new AddUserVirtualCurrencyRequest
{
    VirtualCurrency = "CO",
    Amount = 100
}, OnSuccess, OnError);

// Subtract currency
PlayFabClientAPI.SubtractUserVirtualCurrency(new SubtractUserVirtualCurrencyRequest
{
    VirtualCurrency = "CO",
    Amount = 50
}, OnSuccess, OnError);
```

---

*End of document. If you are starting a new Cursor session, re-read from Section 0 before proceeding.*
