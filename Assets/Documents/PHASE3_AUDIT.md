# Phase 3 audit — multiplayer race scene (post–map selection)

This report documents **only** the **online race scene** multiplayer work: spawning networked racers, local authority on `PlayerController`, `RaceManager` registration/waits, finish-line gating, and **`03_Race`** wiring. It does **not** re-audit map registry, lobby UI, or `GameSceneCatalog` map flow unless they interact with this phase.

---

## 1. Every file modified or created (full list)

| Path | Role in this phase |
|------|---------------------|
| `Assets/Scripts/Networking/PhotonRaceSpawnDirector.cs` | **Created** — PUN instantiate + register local presentation |
| `Assets/Scripts/Player/LocalMultiplayerDirector.cs` | **Modified** — online mode bootstrap, spawn pose API, online registration, reset-by-slot |
| `Assets/Scripts/Player/PlayerController.cs` | **Modified** — PhotonView, authority gates, slot from actor list, `ComputeRaceSlotForPhotonActor` |
| `Assets/Scripts/Race/RaceManager.cs` | **Modified** — online player discovery, waits, input enable, `Start` follow-camera skip online |
| `Assets/Scripts/Race/FinishLine.cs` | **Modified** — gate finish reporting to owning client |
| `Assets/Scenes/03_Race.unity` | **Modified** — second component on `LocalMultiplayerDirector` GameObject |
| `Assets/Resources/ToonRush/NetworkPlayer.prefab` | **Created asset** — `PhotonNetwork.Instantiate` target (copy of player + Photon components) |
| `Assets/Resources/ToonRush/NetworkPlayer.prefab.meta` | **Exists** — Unity asset meta for above prefab |

**Related tooling (not gameplay logic):** `Assembly-CSharp.csproj` includes `PhotonRaceSpawnDirector.cs` for IDE/MSBuild; Unity may regenerate this file. `PhotonRaceSpawnDirector.cs.meta` exists for script GUID registration.

---

## 2. Per-file: what changed, methods added/modified, what stayed the same

### 2.1 `PhotonRaceSpawnDirector.cs`

**Purpose:** When `PhotonNetwork.InRoom`, call `OfflineLocalMatchConfig.SetGameModeOnlineFromMenu()`, `PhotonNetwork.Instantiate` the Resources prefab, then `LocalMultiplayerDirector.RegisterOnlineLocalPlayer`.

**Added / present API:**
- Class attribute: `[DefaultExecutionOrder(-100)]`
- `[AddComponentMenu("Toon Rush/Networking/Photon Race Spawn Director")]`
- Fields: `_networkPlayerResourcesPath`, `_localDirector`, `_pairwiseIgnoreDelayFrames`
- **`Awake()`** — full online spawn path (see §3; there is no `Start` coroutine anymore)
- **`PairwiseIgnoreAfterDelay()`** — private `IEnumerator`; waits `_pairwiseIgnoreDelayFrames` then calls static ignore helper
- **`PairwiseIgnoreNetworkedRacers()`** — static; finds all `PlayerController` with `PhotonView`, pairwise `Physics.IgnoreCollision` on non-trigger colliders

**Untouched concepts:** No `NetworkedPlayerSpawner` type; no `SpawnLocalPlayer` method exists in this codebase.

---

### 2.2 `LocalMultiplayerDirector.cs`

**Added / modified:**
- `[DefaultExecutionOrder(-200)]`
- `using Photon.Pun`
- **`Awake()`** — immediately after `Instance = this`, if `PhotonNetwork.InRoom` then `OfflineLocalMatchConfig.SetGameModeOnlineFromMenu()` (before solo / online / couch branches). Comment explains joining clients may never have set online mode from menu.
- **`RegisterOnlineLocalPlayer(PlayerController localHuman)`** — sets `_enableSplitScreen = false`, `_players = [localHuman]`, disables `_disableMainCameraIfSplit`, runs `SetupCameraForSlot(..., 0, 1)` + `WireRaceHudForCamera`
- **`TryGetSpawnPose(int slotIndex, out Vector3, out Quaternion)`** — returns transform fallback position/rotation; `true` if `_spawnPoints[slotIndex]` non-null in range
- **`ResetAllPlayersToSpawns()`** — uses **`pc.PlayerSlotIndex`** (not loop index `i`) to pick spawn transform

**Unchanged:** Couch split spawn loop, `SpawnSingleLocalPlayerAtSpawnIndex0`, `IgnoreCollisionsAmongSpawnedPlayers`, `OnDestroy`, `SetupCameraForSlot`, `WireRaceHudForCamera`, `GetViewportRect`, singleton `Instance` pattern, serialized fields `_playerPrefab`, `_spawnPoints`, etc.

---

### 2.3 `PlayerController.cs`

**Added / modified:**
- `using Photon.Pun`, `using Photon.Realtime`, `using System.Collections.Generic`
- Fields: `_photonView`; properties **`ShouldReportRaceEventsLocally`**, **`HasLocalMovementAuthority`**
- **`Awake()`** — `GetComponent<PhotonView>()` before existing Rigidbody setup
- **`Start()`** — if `_photonView != null && PhotonNetwork.InRoom`, `SetPlayerSlotIndex(ComputeRaceSlotForPhotonActor(_photonView.OwnerActorNr))`
- **`AnimSpeed`** — for non-owners, does not treat `!InputEnabled` as blocking animation speed (remotes still get velocity-based anim contribution)
- **`Update()`** — authority gate + input slot 0 for `IsMine` (see §4)
- **`FixedUpdate()`** — authority guard before simulation (see §4)
- **`ComputeRaceSlotForPhotonActor(int ownerActorNr)`** — `public static`; sorts `PhotonNetwork.PlayerList` by `ActorNumber`, returns index clamped 0–3

**Unchanged:** Jump/slide/ground/movement math after guards, `ResetMovementState`, `SetPlayerSlotIndex`, `CopyGroundLayerFrom`, etc.

---

### 2.4 `RaceManager.cs`

**Added / modified:**
- `using Photon.Pun`
- **`RebuildRegisteredPlayers()`** — if `OfflineLocalMatchConfig.CurrentGameMode == OnlineMultiplayer`, registers every `PlayerController` that has a `PhotonView` via `FindObjectsByType`; else previous director / `_player` logic
- **`IsOurRacer()`** — online: `_registeredPlayers.Contains(player)`; else unchanged
- **`SetAllRaceInputEnabled()`** — online: only sets `InputEnabled` on players where `PhotonView` missing or `IsMine`
- **`Start()`** — skips `_followCamera.SetTarget` when `CurrentGameMode == OnlineMultiplayer`
- **`WaitForNetworkedRacers()`** — if not `InRoom`, exit; **8-frame warm-up** `yield return null`; then loop up to 600 frames until `_registeredPlayers.Count >= PhotonNetwork.PlayerList.Length`
- **`RunCountdownAndRace()`** — if online mode, `yield return WaitForNetworkedRacers()` before `RebuildRegisteredPlayers` and countdown

**Unchanged:** Broad race loop, countdown, `BeginRaceTracking`, finish/DNF/AFK, HUD standings helpers (aside from who is registered), singleton `Awake`/`OnDestroy`, serialized refs like `_player`, `_raceHud`, etc.

---

### 2.5 `FinishLine.cs`

**Modified `OnTriggerEnter`:** After resolving `PlayerController`, if `!player.ShouldReportRaceEventsLocally`, return early (no presentation cue, no `NotifyPlayerFinished`). Otherwise unchanged cue + `RaceManager.Instance?.NotifyPlayerFinished(player)`.

---

### 2.6 `03_Race.unity` (serialized state as in repo)

**GameObject `LocalMultiplayerDirector` (fileID `1422153805`):**
- **Active:** `m_IsActive: 1`
- **Components (order on GameObject):** Transform `1422153807`, then `LocalMultiplayerDirector` `1422153806`, then `PhotonRaceSpawnDirector` `1422153808`

**`LocalMultiplayerDirector` component (`1422153806`):**
- `_enableSplitScreen: 1`, `_localPlayerCount: 2` *(serialized defaults; online path forces split off when `InRoom` / online mode in `Awake`)*
- `_playerPrefab` → `Player_LocalMulti` prefab guid `300a684e93f2d1049a099b9f78eaca58`
- **`_spawnPoints`:** four non-null references — fileIDs `1882266914`, `976139286`, `1819918902`, `1376477397`
- `_disableMainCameraIfSplit` → fileID `795370914`
- `_raceHudPrefab` → guid `e23677b150f3eaf40a5c268e20506347`

**`PhotonRaceSpawnDirector` component (`1422153808`):**
- `_networkPlayerResourcesPath: ToonRush/NetworkPlayer`
- `_localDirector: {fileID: 1422153806}` (the `LocalMultiplayerDirector` on same GameObject)
- `_pairwiseIgnoreDelayFrames: 4`

**No separate GameObject** named `NetworkedPlayerSpawner` exists in this scene excerpt; spawner logic is **`PhotonRaceSpawnDirector`** on **`LocalMultiplayerDirector`**.

---

### 2.7 `NetworkPlayer.prefab` (Resources)

**Purpose:** Target of `PhotonNetwork.Instantiate("ToonRush/NetworkPlayer", ...)`.

This audit does not re-validate every component YAML line; the design intent in code is **root `PlayerController` + `PhotonView` + `PhotonRigidbodyView`**. Exact component list should be confirmed in the Unity Editor on the prefab.

---

## 3. `NetworkedPlayerSpawner` / `SpawnLocalPlayer` / `Start`

**There is no class `NetworkedPlayerSpawner` and no method `SpawnLocalPlayer` in the repository.**

The multiplayer spawn type is **`PhotonRaceSpawnDirector`**. It has **no `Start()`** method. Logic lives in **`Awake()`** and a coroutine started from `Awake`.

**Full current logic of `PhotonRaceSpawnDirector.Awake()` (as in file):**

```csharp
private void Awake()
{
    if (_localDirector == null)
    {
        _localDirector = GetComponent<LocalMultiplayerDirector>();
    }

    if (!PhotonNetwork.InRoom || _localDirector == null)
    {
        return;
    }

    OfflineLocalMatchConfig.SetGameModeOnlineFromMenu();

    int slot = PlayerController.ComputeRaceSlotForPhotonActor(PhotonNetwork.LocalPlayer.ActorNumber);
    Vector3 pos;
    Quaternion rot;
    if (!_localDirector.TryGetSpawnPose(slot, out pos, out rot))
    {
        Debug.LogWarning("[PhotonRaceSpawnDirector] Missing spawn for slot " + slot + "; using director transform.", this);
        pos = _localDirector.transform.position;
        rot = _localDirector.transform.rotation;
    }

    GameObject instance = PhotonNetwork.Instantiate(_networkPlayerResourcesPath, pos, rot, 0);
    if (instance == null)
    {
        return;
    }

    PlayerController pc = instance.GetComponent<PlayerController>();
    if (pc == null)
    {
        Debug.LogError("[PhotonRaceSpawnDirector] Network player prefab needs PlayerController on root.", instance);
        return;
    }

    _localDirector.RegisterOnlineLocalPlayer(pc);
    StartCoroutine(PairwiseIgnoreAfterDelay());
}
```

**`PairwiseIgnoreAfterDelay`** (invoked from `Awake`, not `Start`):

```csharp
private IEnumerator PairwiseIgnoreAfterDelay()
{
    for (int i = 0; i < _pairwiseIgnoreDelayFrames; i++)
    {
        yield return null;
    }

    PairwiseIgnoreNetworkedRacers();
}
```

---

## 4. `PlayerController` — authority guard (`IsMine` via `HasLocalMovementAuthority`)

Guards use **`HasLocalMovementAuthority`** ⇒ `_photonView == null || _photonView.IsMine` (not a raw `IsMine` check at every call site).

### `Update()` — insertion point

Immediately at the start of `Update()`, before `InputEnabled` / frozen checks:

```csharp
private void OnDisable()
{
    ...
}

private void Update()
{
    if (!HasLocalMovementAuthority)
    {
        _inputForward = 0f;
        _steerAxis = 0f;
        return;
    }

    if (!InputEnabled || (_modifiers != null && _modifiers.IsFrozen))
    {
        ...
```

Later in the same `Update()`, local online owners read keyboard as **slot 0**:

```csharp
    int inputSlot = _playerSlotIndex;
    if (_photonView != null && _photonView.IsMine)
    {
        inputSlot = 0;
    }
```

### `FixedUpdate()` — insertion point

After null `Rigidbody` check, before grounded evaluation and movement:

```csharp
private void FixedUpdate()
{
    if (_rigidbody == null)
    {
        return;
    }

    if (!HasLocalMovementAuthority)
    {
        return;
    }

    _groundedThisPhysicsStep = EvaluateGroundedFromFeet();
    ...
```

**Effect:** Non-owning clients do not run local steering, acceleration, or grounded-driven logic in `FixedUpdate`; remotes rely on **`PhotonRigidbodyView`** (and network stream) as configured on the prefab.

---

## 5. `03_Race` scene summary

| Item | Actual state in `03_Race.unity` |
|------|----------------------------------|
| New GameObjects | **None** added solely for spawner; spawner is an **extra component** on existing **`LocalMultiplayerDirector`** object |
| Modified GO | **`LocalMultiplayerDirector`** — hosts Transform + `LocalMultiplayerDirector` + `PhotonRaceSpawnDirector` |
| Components on spawner object | **`Transform`**, **`LocalMultiplayerDirector`**, **`PhotonRaceSpawnDirector`** |
| `_spawnPoints` | **Yes — four entries assigned** (see §2.6) |
| `NetworkedPlayerSpawner` | **Does not exist**; **`PhotonRaceSpawnDirector`** is used |

---

## 6. Broken, incomplete, or risky (from reading this code only)

1. **Authoritative race / results / rematch** — `RaceManager` still drives countdown, finish, and `WaitForRestart` as a **local** loop; rematch and reload are not described as master-only RPCs in this phase. Online “race over” sync is partial (owner reports finish; aggregation is local per machine’s `RaceManager`).

2. **`ResetPlayerForRace`** — For online, `LocalMultiplayerDirector.ResetAllPlayersToSpawns()` only moves **`_players`** (the local human in `RegisterOnlineLocalPlayer`); **remote** `PhotonNetwork.Instantiate` actors are **not** reset by this path. No networked respawn/RPC.

3. **`WaitForNetworkedRacers` expectation** — Assumes `PhotonNetwork.PlayerList.Length` equals the count of scene `PlayerController` **with** `PhotonView`. Late joiners, failed instantiates, or mismatched prefabs can still hit the timeout warning.

4. **`PairwiseIgnoreNetworkedRacers`** — Ignores collisions between networked racers **without** later reverting `IgnoreCollision` on unload/destroy (intentional simplification; can interact oddly if scenes reload).

5. **`PhotonNetwork.InRoom` ⇒ `SetGameModeOnlineFromMenu()`** in `LocalMultiplayerDirector` / `PhotonRaceSpawnDirector` — Forces online mode and **clears** couch/solo handshake fields as defined in `OfflineLocalMatchConfig`; if someone loads the race scene **in a room** but wanted offline behavior, this overrides that.

6. **Animators / presentation** — No `PhotonAnimatorView` (or similar) in the audited scripts; remote animation may not match owner beyond `AnimSpeed` heuristics.

7. **Loot / AoE** — Not changed in this phase; prior project notes still apply (`FindObjectsByType<PlayerController>` for AoE is not network-correct).

---

## 7. Assumptions (not stated in original prompts)

1. **Resources path** `ToonRush/NetworkPlayer` is valid and the prefab is network-ready (`PhotonView` observes rigidbody sync).

2. **PUN scene load / room state** — When the race scene loads, clients are still **`InRoom`** and message queue is suitable for `PhotonNetwork.Instantiate` from `Awake`.

3. **`PlayerList.Count`** is the right “expected racer count” — equals number of human players who each instantiate one `NetworkPlayer` prefab.

4. **Execution order** — `[DefaultExecutionOrder(-200)]` on `LocalMultiplayerDirector` and `(-100)` on `PhotonRaceSpawnDirector` is sufficient for mode setup before spawn on all loaded instances.

5. **Slot assignment** — Sorted `ActorNumber` order yields acceptable spawn index ↔ spawn point mapping for up to 4 players.

6. **Finish line** — Only the **owner** of each avatar should report finish; other clients may still see physics triggers but suppress duplicate `NotifyPlayerFinished` calls.

---

*End of Phase 3 (race scene multiplayer) audit. Generated from repository file contents as read for this report.*
