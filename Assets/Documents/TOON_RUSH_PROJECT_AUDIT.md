# Toon Rush — Full Project Script Audit

**Generated:** 2026-04-29 (refresh: **Phase 5 Photon lobby complete**, **`MapData` / `MapRegistry` map selection** offline + online, manual UI prefabs for room/lobby rows; HUD / split-screen in §1 / §4 / §7 unchanged)  
**Scope:** Every **Toon Rush** `*.cs` under `Assets/Scripts/` and `Assets/Editor/` (**51** files: **50** runtime + **1** editor tool). Photon vendor/demo `*.cs` under `Assets/Photon/` are out of scope for the script table. **Build order** (`EditorBuildSettings`): `01_MainMenu` → `02_Lobby` → **`02_OnlineLobby`** → **`03_Race`** (additional race scenes allowed via **`MapData.sceneName`** when listed in Build Settings).

---

## 1. All scripts (filename → role, key API, connections)

| File | Purpose | Key methods / members | Connects to |
|------|---------|----------------------|-------------|
| `_Core/EventBus.cs` | Static pub/sub for race, HUD, presentation, loot toasts, **shared HUD mirror** (countdown/timer), **`OnCountdownTick` / `OnRaceStarted`** (per-camera HUD countdown backup). **Photon lobby:** **`OnPhotonRoomJoined`**, **`OnPhotonRoomFailed`** (cleared in **`ClearAll`**). | `Fire*`, `On*` events, `OnLootPickupToast(string,int)`, `OnSharedRaceHud*`, **`FireOnPhotonRoomJoined`**, **`FireOnPhotonRoomFailed`**, `ClearAll()` | `RaceHUD`, `Presentation*`, **`OnlineRoomManager`**, **`OnlineRoomBrowserUI`**, callers across gameplay |
| `_Core/GameFlowCoordinator.cs` | Loads scenes when `GameManager` state changes. **Race:** **`OfflineLocalMatchConfig.GetRaceSceneNameOrFallback(catalog.RaceSceneName)`** applies couch/solo **selected map** when set. | `Bind`, `HandleStateChanged` | `GameManager`, `GameSceneCatalog`, `SceneLoader`, **`OfflineLocalMatchConfig`** |
| `_Core/GameManager.cs` | Persistent FSM + `DontDestroyOnLoad`; coordinator + **`OfflineNetworkSession`** always; **Photon mode** requires **`PhotonNetworkSession`**; **reflectively** ensures child **`OnlineRoomManager`** when **`NetworkSessionMode.Photon`** (no compile-time type ref). | `SetState`, `StateChanged`, `Awake`/`Start`, **`ActiveNetworkSessionMode`**, **`NetworkSession`** | `GameFlowCoordinator`, `OfflineNetworkSession`, **`PhotonNetworkSession`**, `OfflineLocalLobbyUiTeardown`, `OfflineLocalMatchConfig` |
| `_Core/GameSceneCatalog.cs` | SO: scene strings + optional **`MapRegistry`**. | **`OnlineLobbyScene`**, **`MapRegistry`**, `RaceSceneName` | `GameManager`, lobbies, **`OnlineLobbyController`**, **`GameFlowCoordinator`** |
| `_Core/SceneLoader.cs` | Build-index scene load helpers. | `IsSceneInBuild`, `Load`, `LoadAsync` | UI controllers, `GameFlowCoordinator` |
| `Multiplayer/MapData.cs` | SO: **map display name**, **scene name** (Build Settings), optional **preview** sprite. | Fields | **`MapRegistry`**, **`OfflineLocalMatchConfig`**, lobby UI |
| `Multiplayer/MapRegistry.cs` | SO: **`MapData[] maps`** (offline cycle + online **`mapIndex`**). | `maps` | **`OfflineLocalLobbyController`**, **`OnlineLobbyController`**, **`GameSceneCatalog`** |
| `Multiplayer/OfflineLocalMatchConfig.cs` | Handshake + **`SelectedMap`**, **`SetSelectedMap`**, **`GetRaceSceneNameOrFallback`**; cleared **`ClearPending`**, **`SetGameModeOnlineFromMenu`**. | `SetPendingPlayerCount`, `TryConsume*`, **`GetRaceSceneNameOrFallback`**, **`SetGameModeOnlineFromMenu`** | Couch/online lobby, **`GameFlowCoordinator`**, **`LocalMultiplayerDirector`** |
| `Networking/INetworkGameSession.cs` | Session seam: init/shutdown + **Photon-oriented** connect/disconnect helpers. | `InitializeForAppLaunch`, `ConnectIfNeeded`, `Disconnect`, … | `GameManager`, **`PhotonNetworkSession`**, `OfflineNetworkSession` |
| `Networking/OfflineNetworkSession.cs` | Stub **`INetworkGameSession`** when **Offline** mode. | No-ops / safe defaults | `GameManager` |
| `Networking/PhotonNetworkSession.cs` | **PUN2** `INetworkGameSession`: connect using settings, **`ConnectedToMaster` / `Disconnected`** static events for UI on disabled objects; typically **`AutomaticallySyncScene`**. | `InitializeForAppLaunch`, `ShutdownForAppQuit`, `ConnectIfNeeded`, `Disconnect` | `GameManager`, **`PhotonMainMenuConnection`** |
| `Networking/OnlineRoomManager.cs` | PUN room API; props **`wager`**, **`mapIndex`** (default 0), **`status`**; **`OnJoinedRoom`** → **`EventBus.FireOnPhotonRoomJoined`**; failures → **`FireOnPhotonRoomFailed`**. | `CreateRoom`, `JoinRoom`, `JoinRandomRoom` | **`OnlineRoomBrowserUI`**, **`OnlineLobbyController`**, `EventBus`, `GameManager` |
| `Player/LocalMultiplayerDirector.cs` | Singleton: optional 2–4 split (or solo) spawn, viewport rects, collision ignore; **per-slot `RaceHUD`**. | `Awake` (consumes match config), `SetupCameraForSlot` → `Camera`, `WireRaceHudForCamera` → **`RaceHUD.Initialize(pc, cam)`** (forces **Screen Space — Camera** + `worldCamera` per viewport), `ResetAllPlayersToSpawns` | `OfflineLocalMatchConfig`, `PlayerController`, `PlayerFollowCamera`, `RaceHUD` (find or `Instantiate` `_raceHudPrefab` under slot camera), `RaceManager` |
| `Player/PlayerAnimator.cs` | Maps `PlayerController` state to Animator parameters + Jump trigger drain on land/reset. | `LateUpdate`, `OnMovementReset`, `PushIdleVisuals` | `PlayerController` |
| `Player/PlayerController.cs` | Rigidbody runner: forward/back, steer, jump, slide, ground checks; fires presentation cues. | `Update`/`FixedUpdate`, `ResetMovementState`, `SetPlayerSlotIndex`, `ConsumeJumpAnimationRequest` | `PlayerInputStore`, `PlayerGameplayModifiers`, `PlayerAnimator`, `EventBus` |
| `Player/PlayerFollowCamera.cs` | Third-person damped follow + look-at height. | `LateUpdate`, `SetTarget` | `RaceManager`, `LocalMultiplayerDirector`, scene camera on player |
| `Player/PlayerGameAction.cs` | Enum of six keyboard actions per slot. | — | `PlayerInputStore`, `PlayerController`, UI |
| `Player/PlayerGameplayModifiers.cs` | Boost/slow pads, timed muls, freeze, jump bonus; static radius debuffs. | `GetForwardSpeedMultiplier`, `Register*Source`, `FreezeOthersInRadius`, `SlowOthersInRadius` | `PlayerController`, `BoostPad`, `SpeedModifierZone`, `LootBoxPickup` |
| `Player/PlayerInputStore.cs` | Per-slot `KeyCode` in `PlayerPrefs`; poll helpers; conflict-safe rebind. | `GetBinding`, `TrySetBinding`, `GetKey`, `GetKeyDown`, `ResetSlotToDefaults` | `PlayerController`, `OfflineLocalLobbyController`, `ControlRebindingPanel` |
| `Race/CheckpointSystem.cs` | Singleton: ordered `CheckpointTrigger` list, progress along segment, checkpoint counts for HUD. | `RegisterCheckpointPassed`, `GetProgress01`, `ResetProgress`, `RefreshCheckpoints` | `CheckpointTrigger`, `RaceManager`, `EventBus` |
| `Race/CheckpointTrigger.cs` | Trigger reports order index to system. | `OnTriggerEnter` | `CheckpointSystem`, `PlayerController`, `EventBus` |
| `Race/FinishLine.cs` | Ends race for finishing `PlayerController`. | `OnTriggerEnter` | `RaceManager`, `EventBus` |
| `Race/RaceManager.cs` | Singleton race loop: countdown, **relay** HUD calls, finish, results, restart; **HUD standings API** for live place text. | `RaceFlowRoutine`, `NotifyPlayerFinished`, `ResetPlayerForRace`, **`TryGetHudStandings`**, **`GetHudFieldSize`**, **`IsRaceActiveForHud`**, `HudLeader` | `LocalMultiplayerDirector`, `CheckpointSystem`, **`RaceHUD` broadcast relay** (scene), `ResultsUI`, `PlayerFollowCamera`, `GameManager`, `EventBus` |
| `Race/RaceSessionSettings.cs` | SO: countdown / HUD interval tuning. | Serialized fields | Optional on `RaceManager` |
| `Environment/BoostPad.cs` | While overlapping: register forward speed multiplier ≥ 1 on modifiers. | `OnTriggerEnter`/`Exit` | `PlayerGameplayModifiers` |
| `Environment/JumpPad.cs` | One-shot impulse up + optional along-forward. | `OnTriggerEnter` | `Rigidbody`, `PlayerController` |
| `Environment/LinkedTeleportVolume.cs` | Teleport player root to exit; zero velocity. | `OnTriggerEnter` | `PlayerController`, `Rigidbody` |
| `Environment/SpeedModifierZone.cs` | While overlapping: register slow multiplier ≤ 1. | `OnTriggerEnter`/`Exit` | `PlayerGameplayModifiers` |
| `PowerUps/LootBoxPickup.cs` | Trigger: roll table, apply effect, optional consume, **slotted** toast. | `OnTriggerEnter`, `Apply`, `BuildToastMessage` | `LootBoxTable`, `PlayerGameplayModifiers`, `EventBus.FireLootPickupToast(message, playerSlot)` |
| `PowerUps/LootBoxTable.cs` | SO: weighted random `LootBoxEntry`. | `TryRoll` | `LootBoxPickup` |
| `PowerUps/LootBoxEntry.cs` | Serializable row: kind, weight, duration, value, radius. | Fields | `LootBoxTable`, `LootBoxPickup` |
| `PowerUps/PowerUpKind.cs` | Enum: SpeedBoost, BigJump, FreezeNearby, SlowNearby. | — | Loot pipeline |
| `Presentation/PresentationTypes.cs` | `PresentationCueKind` + `PresentationCue` struct. | — | `EventBus`, services |
| `Presentation/PresentationCatalog.cs` | SO: clips + particle prefabs for cues. | Fields | `PresentationVfxService`, `PresentationAudioService` |
| `Presentation/PresentationVfxService.cs` | Subscribes to cues; spawns burst/loop VFX (slide tracked per transform). | `HandleCue`, slide loop helpers | `EventBus`, `PresentationCatalog` |
| `Presentation/PresentationAudioService.cs` | Subscribes to cues; plays UI/world one-shots. | `HandleCue`, `PlayUi`, `PlayWorld` | `EventBus`, `PresentationCatalog` |
| `UI/MainMenuController.cs` | Menu buttons: solo (solo intent), local MP (clears solo/pending), controls overlay, quit. | `OnSoloRaceClicked`, `OnLocalMultiplayerClicked` | `OfflineLocalMatchConfig`, `GameManager`, `SceneLoader`, `GameSceneCatalog` |
| `UI/PhotonMainMenuConnection.cs` | **Photon** main-menu flow: nickname → **`PhotonNetwork.NickName`**, connect UI; subscribes **`PhotonNetworkSession.ConnectedToMaster` / `Disconnected`**. | Panel show/hide, connect button | **`PhotonNetworkSession`**, `PhotonServerSettings` |
| `UI/OnlineRoomBrowserUI.cs` | Main-menu Photon: **serialized** create/browse panels; **`OnlineRoomListRowView`** prefab for list; refresh via leave/rejoin lobby. | `TryJoinLobby`, `RefreshRoomList` | **`OnlineRoomManager`**, **`OnlineRoomListRowView`**, **`GameSceneCatalog`**, `EventBus` |
| `UI/OnlineRoomListRowView.cs` | Prefab row: room name, count, join. | `Bind` | **`OnlineRoomBrowserUI`** |
| `UI/OnlineLobbyController.cs` | In-room Photon lobby: **`OnlineLobbyPlayerRowView`** prefab rows; master **wager** + **map** (room **`mapIndex`**); **`PhotonNetwork.LoadLevel(ResolveRaceSceneForStart())`**; scene **overrides** optional. | `RequestCharDelta`, room/player props | **`OnlineRoomManager`**, **`MapRegistry`**, **`OfflineLocalMatchConfig`**, PUN, **`GameSceneCatalog`** |
| `UI/OnlineLobbyPlayerRowView.cs` | Prefab row: nick, char, ready, local char arrows. | `Bind`, `Refresh` | **`OnlineLobbyController`** |
| `UI/OfflineLocalLobbyController.cs` | Couch lobby + optional **map cycle** (`MapRegistry`, UI); **`GetRaceSceneNameOrFallback`** on direct load; **`OnEnable`** seeds map index **0**. | `OnStartClicked`, `CycleOfflineMap` | **`OfflineLocalMatchConfig`**, **`MapRegistry`**, `PlayerInputStore`, `GameManager`, `SceneLoader` |
| `UI/OfflineLocalLobbyUiTeardown.cs` | Destroys lobby roots; editor clears `Selection` before destroy. | `DestroyGeneratedLobbyRoots` | `OfflineLocalLobbyController`, `GameManager` (on Race) |
| `UI/ControlRebindingPanel.cs` | 4×6 rebind UI; listens to `Input.GetKeyDown` over `PlayerInputStore.PollOrder`. | `Update` (listen), `SelectSlot`, `ClosePanel` | `PlayerInputStore` |
| `UI/RaceHUD.cs` | **Per-player** HUD: **`Initialize(PlayerController, Camera?)`** tracks slot + **binds canvas to slot camera** (avoids stacked overlays); progress/speed/**live place `place/total`** (`TryGetHudStandings`); loot/AFK by `PlayerSlotIndex`; **countdown** via **`OnSharedRaceHud*`** *and* **`OnCountdownTick` + `OnRaceStarted`** (0.6s hide) so text works before `Initialize` completes; optional **`_positionText`**. | `Initialize`, `SetAllPerPlayerHudCanvasesActive`, `Set*` (relay fires shared events) | `LocalMultiplayerDirector`, `EventBus`, `RaceManager` (relay + standings), `CheckpointSystem` (read-only) |
| `UI/ResultsUI.cs` | Finish panel + rematch ready; **disables per-player HUD canvases** when results fire; re-enables on `Hide`. | `HandleRaceResultsReady`, `Hide`, `BeginPostRaceRematchListen`, `AreAllRematchReady` | `RaceManager`, `EventBus`, **`RaceHUD.SetAllPerPlayerHudCanvasesActive`** |
| `UI/RaceResultRowDisplay.cs` | Optional prefab row binder for `IResultsRowView`. | `Bind` | `ResultsUI`, `RaceResultTypes` |
| `UI/IResultsRowView.cs` | Interface for result row views. | `Bind` | `ResultsUI` |
| `Race/RaceResultTypes.cs` | `RaceResultEntry` + finish status enum for results table / `EventBus`. | — | `RaceManager`, `ResultsUI`, `EventBus` |
| `Editor/ToonRushMenuAndLobbyUIBuilder.cs` | Editor menu: generate `TR_Generated_MainMenu` / `TR_Generated_OfflineLobby` with wired components. | `GenerateMainMenuUi`, `GenerateOfflineLobbyUi` | `MainMenuController`, `OfflineLocalLobbyController`, `ControlRebindingPanel`, TMP, UI |

**Script count:** **50** runtime `.cs` under `Assets/Scripts/` + **1** editor `.cs` under `Assets/Editor/` = **51** Toon Rush–authored scripts (Photon package sources excluded).

---

## 2. Architecture overview

### Layers (conceptual)

1. **App shell:** `GameManager` (singleton, DDOL) + `GameFlowCoordinator` + **`OfflineNetworkSession`** (always) + optional **`PhotonNetworkSession`** when **`NetworkSessionMode.Photon`** + optional `GameSceneCatalog`. **`GameManager`** may add a child **`OnlineRoomManager`** at runtime in Photon mode.
2. **Offline match handshake:** `OfflineLocalMatchConfig` (static) between menu/lobby and `LocalMultiplayerDirector`; holds **`SelectedMap`** / race scene fallback from **`MapRegistry`** when the catalog assigns one.
3. **Race runtime:** `RaceManager` (singleton per race scene) orchestrates `PlayerController`(s), `CheckpointSystem`, **HUD relay + results**, `EventBus` timeline. **Per-camera `RaceHUD`** mirrors countdown/timer from `EventBus` (`OnSharedRaceHud*`) **and** subscribes to **`OnCountdownTick` / `OnRaceStarted`** for reliable countdown; **`TryGetHudStandings`** feeds optional place text (`1/4`, `—/4` pre-GO). `RaceManager` keeps a single serialized **relay** `RaceHUD` for direct `Set*` calls.
4. **Player stack:** `PlayerController` → `Rigidbody` + optional `PlayerAnimator` + auto-added `PlayerGameplayModifiers`; input from `PlayerInputStore`.
5. **World interactions:** Triggers on pads, loot, teleports, checkpoints, finish — mostly `GetComponentInParent<PlayerController>()`.
6. **Presentation:** Optional services listen to `EventBus.OnPresentationCue`; **not placed in current scenes** (see §4).

### Reference graph (high level)

```
GameManager ──► GameFlowCoordinator ──► SceneLoader ──► Scenes
     │                    ▲
     └── StateChanged      └── reads GameSceneCatalog (+ optional MapRegistry via race load fallback)

MainMenuController / OfflineLocalLobbyController ──► SceneLoader OR GameManager.SetState
     └── OfflineLocalMatchConfig (solo / pending count / **SelectedMap** from MapRegistry cycle)

MapData (SO) ◄── MapRegistry (SO) ◄── GameSceneCatalog, OfflineLocalLobbyController, OnlineLobbyController

PhotonMainMenuConnection ──► PhotonNetworkSession (connect / static events)
OnlineRoomBrowserUI ──► PhotonNetwork.JoinLobby + room list; OnlineRoomListRowView rows; EventBus.OnPhotonRoomJoined ──► 02_OnlineLobby
OnlineRoomManager ──► CreateRoom / Join / JoinRandom; room props wager / mapIndex / status; EventBus room joined / failed
OnlineLobbyController (02_OnlineLobby) ──► OnlineLobbyPlayerRowView rows; ready / wager / master map cycle; ResolveRaceSceneForStart ──► PhotonNetwork.LoadLevel; SetGameModeOnlineFromMenu

LocalMultiplayerDirector.Awake ◄── OfflineLocalMatchConfig.TryConsume*
     └── spawns prefab PlayerControllers + cameras + WireRaceHud (find / Instantiate _raceHudPrefab)

RaceManager ──► CheckpointSystem, RaceHUD (broadcast relay only), ResultsUI, PlayerFollowCamera, LocalMultiplayerDirector
     └── EventBus (countdown tick, race start/finish, checkpoint counts, shared HUD mirror, loot toast w/ slot)
     └── Per-camera RaceHUD ◄── EventBus.OnSharedRaceHud* + OnCountdownTick / OnRaceStarted (countdown); TryGetHudStandings (place/total)

PlayerController ──► PlayerInputStore, PlayerGameplayModifiers, EventBus
LootBoxPickup / pads / zones ──► PlayerGameplayModifiers (+ FindObjectsByType for AoE loot)
```

### Multiplayer / online readiness

- **Local couch:** `PlayerInputStore` slot index + `LocalMultiplayerDirector` spawn + viewport split. No replication.
- **Photon (partial):** **PUN2** session on `GameManager` (**`PhotonNetworkSession`**); main-menu **connect** + **`OnlineRoomBrowserUI`** (lobby list, create/join, **`OnlineRoomListRowView`**); **`02_OnlineLobby`** + **`OnlineLobbyController`** (**`OnlineLobbyPlayerRowView`**, ready, wager, master **map** via room **`mapIndex`** + **`MapRegistry`**); **`PhotonNetwork.LoadLevel(ResolveRaceSceneForStart())`** (falls back to catalog **`RaceSceneName`**). **Offline/couch** race load uses **`GameFlowCoordinator`** + **`OfflineLocalMatchConfig.GetRaceSceneNameOrFallback`**. **Race gameplay** is still authored for **local** `PlayerController` — networked prefab, sync, and authoritative **RaceManager** results are **not** in this audit revision.
- **`INetworkGameSession`:** Implemented by **`OfflineNetworkSession`** (stub) and **`PhotonNetworkSession`** (cloud).
- **Loot AoE:** `FreezeOthersInRadius` / `SlowOthersInRadius` use **`FindObjectsByType<PlayerController>`** — correct for local, wrong for networked remote players without rewrite.

---

## 3. Scene breakdown

Build order: `01_MainMenu` → `02_Lobby` → **`02_OnlineLobby`** → **`03_Race`** (and any **`MapData.sceneName`** entries added in Build Settings).

### `03_Race.unity` (race)

- **Notable GameObject names (partial):** `Ground`, `Directional Light`, `Main Camera`, `PlayerSpawn`, `Spawn_P0`–`Spawn_P3`, `LocalMultiplayerDirector`, `PathStart`, `PathEnd`, `Checkpoints` / `Checkpoint_0..2`, `FinishLine`, `RaceManager` (child **`RaceHudBroadcastRelay`** — `RaceHUD` with `_raceManagerBroadcastRelay` only), **`RaceHudCanvasTemplate`** (inactive **Screen Space — Camera** canvas; **RaceUI** only; referenced by director as `_raceHudPrefab` for `Instantiate` per slot), **`ResultsOverlayCanvas`** (Screen Space **Overlay**; hosts **`ResultsUI`** + existing `ResultUI` hierarchy), `LootRoot` (loot prefab instances), player prefab hierarchy, etc.
- **Toon Rush scripts present:** `CheckpointSystem`, `RaceManager`, `RaceHUD` (template + relay), `ResultsUI`, `LocalMultiplayerDirector`, `PlayerController`, `PlayerAnimator`, `PlayerFollowCamera`, `CheckpointTrigger` (multiple), `FinishLine`.
- **Not in scene YAML as MonoBehaviour GUIDs:** `PresentationVfxService`, `PresentationAudioService` (no matches in `Assets/Scenes`).

### `SampleScene.unity` (legacy)

- Older docs may refer to a race scene named `SampleScene`. **Current build uses `03_Race.unity` only.** A `SampleScene.unity` file is not present in this repo snapshot; keep this audit aligned with `EditorBuildSettings`.

### `01_MainMenu.unity`

- **Typical roots:** `Main Camera`, `Directional Light`, `EventSystem`, generated UI root (e.g. `TR_Generated_MainMenu` pattern from builder), `Canvas` hierarchy (buttons, controls overlay, TMP).
- **Toon Rush scripts (typical):**
  - `GameManager`, `GameFlowCoordinator`, **`OfflineNetworkSession`** on a persistent-style object.
  - **`PhotonNetworkSession`** on the **same** object when **`Network Session Mode`** is **Photon**.
  - `MainMenuController` on menu root.
  - **`PhotonMainMenuConnection`** on an **always-active** object (recommended: **Canvas** root); wire nickname / panels / connect button refs.
  - **`OnlineRoomBrowserUI`** for Photon room list, create, join (assign **`GameSceneCatalog`**); optional button refs.
  - `ControlRebindingPanel` on controls overlay.
- **Also:** Unity UI/TMP/Layout/Button/Image, `UniversalAdditionalLightData`-style GUIDs, etc.

### `02_Lobby.unity`

- **Typical roots:** `Main Camera`, `Directional Light`, `EventSystem`, `Canvas` → `LobbyPanel`, `Slot_0..3`, `Buttons` (`Btn_Start`, `Btn_Back`), `LobbyTitle`.
- **Toon Rush scripts:** `OfflineLocalLobbyController` on lobby canvas/root (GUID `bede4333…`).

### `02_OnlineLobby.unity` (Photon pre-race lobby)

- **Purpose:** Shown after joining a **Photon room** (`EventBus.OnPhotonRoomJoined` loads this scene). Not used for couch flow (`02_Lobby` remains the offline lobby).
- **Typical setup:** Same general layout reference as couch lobby clone; **`OfflineLocalLobbyController`** should be **disabled** on the Canvas (only in this scene); **`OnlineLobbyController`** enabled with **`GameSceneCatalog`** (and optional **`MapRegistry`** on the catalog) for race scene resolution / **`mapIndex`** mapping.
- **Toon Rush scripts:** **`OnlineLobbyController`**; **`OnlineLobbyPlayerRowView`** assigned as the player-row prefab (manual UI, not runtime-generated chrome).

### Prefabs using gameplay scripts (`Assets/`)

| Prefab | Scripts |
|--------|---------|
| `Prefabs/Player_LocalMulti.prefab` | Player stack for split spawn |
| *(Race HUD)* | **Inactive `RaceHudCanvasTemplate` in `03_Race`** (or prefab) on `LocalMultiplayerDirector._raceHudPrefab` — duplicated under each slot camera; **`Initialize(player, slotCamera)`** sets **`Canvas.renderMode`** + **`worldCamera`** so UI maps to split viewports (not full-screen stack). Wire optional **`_positionText`** in the template for `place/total`. |
| `Boosts & Hazards/Boosts/BoostPad.prefab` | `BoostPad` |
| `Boosts & Hazards/Boosts/JumpPad.prefab` | `JumpPad` |
| `Boosts & Hazards/Boosts/Teleport.prefab` | `LinkedTeleportVolume` |
| `Boosts & Hazards/Hazards/StickyGoo.prefab` | `SpeedModifierZone` |
| `Boosts & Hazards/LootBoxes/*.prefab` | `LootBoxPickup` (+ table refs in asset) |

---

## 4. What’s working (from code paths)

- **Menu → lobby → race** via `GameManager` + `GameSceneCatalog` when catalog/build settings align; direct `SceneLoader` fallback when `GameManager` is absent. **Race scene** for couch/solo follows **`OfflineLocalMatchConfig.GetRaceSceneNameOrFallback`** when a **`MapRegistry`** map is selected.
- **Solo intent:** `MainMenuController` + `OfflineLocalMatchConfig.RequestSoloRaceForNextDirectorAwake` consumed in `LocalMultiplayerDirector.Awake` before pending count.
- **Couch pending count:** Lobby `SetPendingPlayerCount` → director enables split and clamps 2–4.
- **Race loop:** Countdown → input enable → `EventBus.FireRaceStarted` → **shared HUD mirror** + **`OnCountdownTick` / post-GO hide coroutine** on each per-camera `RaceHUD` → finish line → **`EventBus.OnRaceResultsReady`** → **`ResultsUI`** disables per-player HUD canvases, then shows panel → rematch keys / “Race Again” → `ResultsUI.Hide` re-enables HUD canvases → `GameManager` race state for coordinator reload/skip-same-scene behavior.
- **Live place (per HUD):** While racing, **`RaceManager.TryGetHudStandings`** + **`GetHudFieldSize`** → `RaceHUD` optional **`_positionText`** (`2/4`, `—/4` before GO). Finished slots use stored **placement**; still-racing slots rank by **`CheckpointSystem.GetProgress01`** after all finished drivers.
- **Checkpoints + progress %:** `CheckpointSystem` + **`RaceHUD`** polls **`GetProgress01(tracked player position)`** (global `OnRaceProgressUpdated` from `RaceManager` is leader-based and no longer used for per-HUD progress text).
- **Pads / hazards / jump pad / teleport:** Logic is complete for **local** `PlayerController` + `Rigidbody`.
- **Loot table roll + apply + HUD toast:** `LootBoxPickup` + `LootBoxTable` + **`EventBus.OnLootPickupToast(message, slot)`** → only the collecting slot’s `RaceHUD` shows the toast.
- **Rebinding:** `ControlRebindingPanel` + persisted `PlayerInputStore`.
- **Lobby UI teardown:** Destroys objects with `OfflineLocalLobbyController` + name `TR_Generated_OfflineLobby`; editor selection clear to reduce Inspector null errors.
- **Photon (when enabled):** **`PhotonMainMenuConnection`** connects to cloud; **`OnlineRoomBrowserUI`** lists rooms after **ConnectedToMaster** + **`JoinLobby`** (rows via **`OnlineRoomListRowView`**); **`EventBus.OnPhotonRoomJoined`** loads **`02_OnlineLobby`**; **`OnlineLobbyController`** can start **`PhotonNetwork.LoadLevel(ResolveRaceSceneForStart())`** after **`SetGameModeOnlineFromMenu`**, with host **map** stored as room **`mapIndex`** (actual networked race play is still limited; see §5).
- **Map selection (offline + online):** Couch **`OfflineLocalLobbyController`** cycles **`MapRegistry`** into **`OfflineLocalMatchConfig.SelectedMap`**; **`GameFlowCoordinator`** loads **`GetRaceSceneNameOrFallback`**. Online host cycles **`mapIndex`** on **`OnlineRoomManager`**; start uses **`ResolveRaceSceneForStart()`** (registry + fallback).

---

## 5. Incomplete, stubbed, or fragile

| Area | Detail |
|------|--------|
| `OfflineNetworkSession` | **Stub** when `GameManager` is **Offline** — no cloud I/O. |
| **Online race vs local race** | **`SetGameModeOnlineFromMenu`** flags **online** mode before **`PhotonNetwork.LoadLevel`**; **`LocalMultiplayerDirector`** can skip couch split — **networked player spawn / sync** still a **gap**. |
| `GameFlowCoordinator` | **No scene transition** for `GameState.Results` (only MainMenu, Lobby, Race, optional Bootstrap). Results is a **state** without its own load target. |
| `PresentationVfxService` / `PresentationAudioService` | **Not referenced in any scene** under `Assets/Scenes` — audio/VFX from `PresentationCue` will not play unless you add these to a scene or bootstrap. |
| `RaceManager` | If `_resultsUi` is **null**, first `RunCountdownAndRace` logs an error but the outer `while(true)` still reaches **`WaitForRestart`**, which dereferences `_resultsUi` → **null reference**. |
| `RaceManager` / split | Finish condition uses **first** `NotifyPlayerFinished` among “our” racers; **no global mini-map / full standings panel** — **per-HUD `place/total`** covers live order only. |
| **`03_Race` / online path** | If `LocalMultiplayerDirector` returns early (**online** mode) without spawning, **no per-camera `RaceHUD`** is created from the director; only the **`RaceHudBroadcastRelay`** receives `RaceManager` direct HUD calls (countdown/timer still broadcast if any HUD subscribed). |
| `CheckpointSystem.RegisterCheckpointPassed` | Does not enforce strict sequential order (only tracks max index + distinct count); design may allow out-of-order touches depending on trigger layout. |
| `LinkedTeleportVolume` | Does not call `PlayerAnimator.OnMovementReset` / `PlayerController.ResetMovementState` — can leave animator triggers/state inconsistent after teleport. |
| `EventBus.ClearAll` | **No automatic caller** on scene unload — static events can retain subscribers across domain reload scenarios in Editor (mitigated by `OnDisable` unsubs where implemented). **`ClearAll` must clear `OnSharedRaceHud*` and slotted loot** if used in tests. **Also clear `OnPhotonRoomJoined` / `OnPhotonRoomFailed`** when resetting Photon UI tests. |
| `LootBoxPickup._debugLogs` | Default **true** — noisy in production if unchanged. |

No `TODO`/`FIXME`/`stub` string matches in `.cs` files (grep).

---

## 6. Red flags

| Flag | Why it matters |
|------|----------------|
| **Static `EventBus` + static `OfflineLocalMatchConfig`** | Easy to leave stale subscribers or flags across play sessions / tests; document lifecycle. |
| **`FindObjectsByType<PlayerController>` in loot AoE** | Breaks for networked remotes; also includes inactive hierarchy check inconsistent with “nearby” semantics. |
| **`PlayerInputStore` + `ControlRebindingPanel` use legacy `Input` API** | Fine for desktop prototype; gamepad / new Input System / mobile need separate work. |
| **`RaceManager` ↔ `GameManager.Instance` optional chaining** | Scenes work without `GameManager`, but then results → restart path depends on `ResultsUI` only. |
| **Split-screen cameras** | `LocalMultiplayerDirector` may create `AudioListener` on slot 0 only when it creates a camera; scene-dependent duplicate listeners if main camera still active. |
| **Hardcoded / serialized defaults** | Many tunables on `PlayerController` / pads / loot — fine for prototype; central balance SOs not universal. |
| **`RaceManager` → `RaceHUD` relay + `EventBus.OnSharedRaceHud*`** | Countdown/timer stay in sync while relay exists and **`RaceHUD`** instances subscribe; **`OnCountdownTick` / `OnRaceStarted`** on each HUD reduce reliance on relay-only ordering (`Initialize` vs `OnEnable`). |

---

## 7. Current state — requested systems

### Player movement

- **Model:** `FixedUpdate` sets horizontal velocity from facing × `_currentForwardSpeed`; `_currentForwardSpeed` moves toward target from W/S with `_acceleration`; caps `_maxSpeed` / `_maxReverseSpeed`, multiplied by `PlayerGameplayModifiers.GetForwardSpeedMultiplier()`.
- **Steer:** A/D yaw via `Rigidbody.MoveRotation` when not sliding (optional ground-only).
- **Ground:** Sphere + `RaycastNonAlloc` from feet; ignores self/children; empty `LayerMask` falls back to **Default layer only** (warning in `Start`).

### Jump

- **Input:** `Update`: `GetKeyDown(Jump)` + `CanJump()`.
- **Rules:** grounded, `|_currentForwardSpeed| >= _minForwardSpeedToJump`, not `_jumpConsumedUntilLanding`, `Time.time` spacing `_minSecondsBetweenJumps`, impulse up + optional bonus from modifiers, `PresentationCue` fired.
- **Landing:** `_jumpConsumedUntilLanding` cleared in `FixedUpdate` on landed edge.
- **Animator:** `PlayerAnimator` sets Jump trigger when `ConsumeJumpAnimationRequest()`; on land / `OnMovementReset` drains trigger multiple times.

### Slide

- **Input:** Hold slide + forward > 0.1, grounded, coroutine not running → `SlideRoutine`: capsule height halved, wait `_slideDuration`, restore; `PresentationCue` start/end; speed multiplier while sliding forward.

### Split screen

- **`LocalMultiplayerDirector`:** If solo consumed → early exit with split off. Else if pending consumed → count + split on. If `_enableSplitScreen` false or count < 2 or no prefab → no spawn; `RaceManager` uses scene `_player`.
- **Viewports:** 2 = horizontal halves; 3 = 2 top + 1 bottom center; 4 = quadrants.
- **Cameras:** Disables assigned main camera when split; per-player camera + `PlayerFollowCamera` or adds child camera.
- **HUD:** After each camera is ready, **`WireRaceHudForCamera`**: use existing `RaceHUD` under that camera, or **`Instantiate(_raceHudPrefab)`** as a child of the camera, then **`RaceHUD.Initialize(player, slotCamera)`** — forces **Screen Space — Camera**, sets **`worldCamera`**, registers for results-time canvas toggling. **Solo** uses the same path for slot 0. **`RaceHudCanvasTemplate`** in `03_Race` is the default instantiate source (inactive **Screen Space — Camera** root).

### Hazards

- **`SpeedModifierZone`:** Registers slow multiplier on enter, unregisters on exit (sticky goo pattern).
- **Indirect:** `FreezeNearby` / `SlowNearby` loot applies timed effects via `PlayerGameplayModifiers` (radius scan).

### Boosts

- **`BoostPad`:** Register/unregister boost multiplier on overlap.
- **`JumpPad`:** One-shot impulse (not a sustained “boost” but environment boost).
- **Loot `SpeedBoost`:** Timed forward multiplier on collector.

### Loot box system

- **`LootBoxTable` (SO) + `LootBoxEntry`:** Weighted roll.
- **`LootBoxPickup`:** Validates trigger, player, table, `TryRoll`, `LootBoxPickup.Apply` → modifiers / static AoE helpers, **`EventBus.FireLootPickupToast(message, playerSlotIndex)`**, optional collider disable.
- **Kinds:** SpeedBoost, BigJump, FreezeNearby, SlowNearby — **no extensibility switch default** beyond toast string for unknown enum.
- **Scene:** `03_Race` references at least **freeze** and **slow** loot prefabs under `LootRoot`; other loot prefabs exist as assets.

---

## 8. Appendix — file list audited

All files read in full for this report:

`BoostPad.cs`, `CheckpointSystem.cs`, `CheckpointTrigger.cs`, `ControlRebindingPanel.cs`, `EventBus.cs`, `FinishLine.cs`, `GameFlowCoordinator.cs`, `GameManager.cs`, `GameSceneCatalog.cs`, `IResultsRowView.cs`, `INetworkGameSession.cs`, `JumpPad.cs`, `LinkedTeleportVolume.cs`, `LocalMultiplayerDirector.cs`, `LootBoxEntry.cs`, `LootBoxPickup.cs`, `LootBoxTable.cs`, **`MapData.cs`**, **`MapRegistry.cs`**, `MainMenuController.cs`, `OfflineLocalLobbyController.cs`, `OfflineLocalLobbyUiTeardown.cs`, `OfflineLocalMatchConfig.cs`, `OfflineNetworkSession.cs`, **`OnlineLobbyController.cs`**, **`OnlineLobbyPlayerRowView.cs`**, **`OnlineRoomBrowserUI.cs`**, **`OnlineRoomListRowView.cs`**, **`OnlineRoomManager.cs`**, **`PhotonMainMenuConnection.cs`**, **`PhotonNetworkSession.cs`**, `PlayerAnimator.cs`, `PlayerController.cs`, `PlayerFollowCamera.cs`, `PlayerGameAction.cs`, `PlayerGameplayModifiers.cs`, `PlayerInputStore.cs`, `PowerUpKind.cs`, `PresentationAudioService.cs`, `PresentationCatalog.cs`, `PresentationTypes.cs`, `PresentationVfxService.cs`, `RaceHUD.cs`, `RaceManager.cs`, `RaceResultRowDisplay.cs`, `RaceResultTypes.cs`, `RaceSessionSettings.cs`, `ResultsUI.cs`, `SceneLoader.cs`, `SpeedModifierZone.cs`, `ToonRushMenuAndLobbyUIBuilder.cs` (Editor) — **51** Toon Rush scripts under `Assets/Scripts` + `Assets/Editor` (Photon package code excluded).

---

*This document reflects the repository as of the audit date (per-camera race HUD, `03_Race`, **`02_OnlineLobby`**, PUN2 session + room/lobby UI with **manual row prefabs**, **`MapData` / `MapRegistry`** offline + online **`mapIndex`**, slotted loot toasts, **explicit per-slot `worldCamera`**, **dual countdown path**, **`TryGetHudStandings` / place text**). Step-by-step Photon wiring: **`TOON_RUSH_PHASE_SETUP_AND_TEST.md`** (Phase 5). Re-run or diff after major gameplay or scene changes.*
