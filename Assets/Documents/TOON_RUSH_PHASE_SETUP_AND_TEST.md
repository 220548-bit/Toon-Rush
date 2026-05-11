# Toon Rush — Phase setup & testing (step by step)

Use this after your normal race scene works (player, floor, `RaceManager`, HUD, checkpoints, finish). Each phase builds on the last.

**Also (online):** For **Photon / PUN2** account, main menu wiring, room browser, and **`02_OnlineLobby`**, see **Phase 5** at the end of this document and **[`TOON_RUSH_MULTIPLAYER_PHASE.md`](Assets/Documents/TOON_RUSH_MULTIPLAYER_PHASE.md)**.

---

1. Open your **race** scene.
2. Press **Play** once and confirm: countdown, run, finish, **Race Again** still work.
3. Your player prefab or scene player should have **Rigidbody**, **Capsule Collider**, **Player Controller** (it auto-adds **Player Gameplay Modifiers** if missing).

---

## Phase 1 — Environment boosts & hazards & teleport

**What it is:** Pads and zones change speed or jump you; a teleport volume sends you to another point.

### Step 1 — Boost pad

1. **GameObject → 3D Object → Cube** (or empty + **Box Collider**).
2. Scale/place it flat on the track like a strip.
3. Add component **`Boost Pad`** (`BoostPad`).
4. On the **Box Collider**: turn **Is Trigger** **ON**.
5. Set **Speed Multiplier** (e.g. `1.35`).

**Test:** Run through it. You should feel faster while **inside** the trigger; normal speed when you leave.

### Step 2 — Jump pad

1. New object with **Box Collider**, **Is Trigger** ON.
2. Add **`Jump Pad`**.
3. Set **Upward Impulse** (e.g. `9`). Optional **Forward Impulse** along the pad’s blue **Z** arrow (rotate the object).

**Test:** Walk into it. You should get a bounce impulse.

### Step 3 — Sticky goo / slow zone

1. New trigger volume.
2. Add **`Speed Modifier Zone`**.
3. Set **Forward Speed Multiplier** below `1` (e.g. `0.45` = slower).

**Test:** Stand inside — slower; step out — speed returns.

**Anti-boost idea:** Same script; use a **lower** multiplier (e.g. `0.25`) on a second volume.

### Step 4 — Linked teleport (A → B)

1. Create an empty **“TeleportExit”** and place it where players should land (note position/rotation).
2. Create a trigger volume at the **start**.
3. Add **`Linked Teleport Volume`** (`LinkedTeleportVolume`).
4. Drag **Exit Point** = your `TeleportExit` transform.
5. Toggle **Apply Exit Rotation** if you want facing to match.

**Test:** Run into the start volume — you snap to the exit; velocity clears so you don’t shoot off weirdly.

### If Phase 1 does nothing

- Collider must be **Trigger**.
- Player needs **`Player Controller`** (modifiers are added automatically).
- Player **Rigidbody** must not be **kinematic** (jump pad / move need physics).

---

## Phase 2 — Loot box (random power-up)

**What it is:** A trigger rolls one row from a **table asset** and applies speed / big jump / freeze nearby / slow nearby.

### Step 1 — Create the table asset

1. In **Project**: right-click → **Create → Toon Rush → Loot Box Table**.
2. Name it e.g. `LootTable_Default`.
3. In the Inspector, expand **Entries** and add **4 rows** (one per kind is easiest to test):

| Kind            | Weight | Duration | Value A | Radius (freeze/slow) |
|-----------------|--------|----------|---------|----------------------|
| Speed Boost     | 1      | 3        | 1.5     | 0                    |
| Big Jump        | 1      | 0        | 5       | 0                    |
| Freeze Nearby   | 1      | 2        | 0       | 8                    |
| Slow Nearby     | 1      | 3        | 0.5     | 8                    |

*(Exact fields: **Kind**, **Weight**, **Duration Seconds**, **Value A**, **Radius**.)*

### Step 2 — Place a loot box

1. New object, **Box Collider**, **Is Trigger** ON.
2. Add **`Loot Box Pickup`** (`LootBoxPickup`).
3. Assign **Table** = `LootTable_Default`.
4. Leave **Consume On Pickup** checked so it only fires once (good for testing).
5. Leave **Debug Logs** ON (default). Open **Window → General → Console**, press Play, and run through a box — you should see lines starting with `[LootBox:YourObjectName]` explaining each step or why it skipped.

**Test:** Run into the box with a **live** player (`Input Enabled` on). You should get a random effect:

- **Speed boost** — faster for a few seconds.
- **Big jump** — next jump goes higher once.
- **Freeze / slow nearby** — only hits **other** players in range (verify with **Phase 4** split-screen: two runners near the box).

### If the box never triggers

- Watch **Console** for `[LootBox:…]` messages (requires **Debug Logs** enabled on `LootBoxPickup`).
- **No log at all** when you touch the box → Unity is not firing the trigger (collider not **Trigger**, box buried inside floor, layer matrix, or player has **no Rigidbody** / wrong collider setup).
- **"InputEnabled=false"** → you are in **countdown**, **results**, or race not started yet; wait until you can move, or test with a small delay after GO.
- **"TryRoll failed"** → open the **Loot Box Table** asset: **Entries** size must be **> 0**, each row needs **Weight > 0**, and **Kind** set.
- **Table** must be assigned on every loot box instance (duplicates need the reference too).

---

## Phase 3 — Per-player keys (rebind foundation)

**What it is:** Each **player slot** (0–3) has its own six keys, saved in **Player Prefs**. The **main menu** scene uses scene-built UI (generate once): menu **Toon Rush → UI → Generate Main Menu UI** with `01_MainMenu` open, then **Save** — same for the offline lobby: open `02_Lobby`, run **Toon Rush → UI → Generate Offline Local Lobby UI**, then **Save**. Exiting Play Mode keeps all references.

**Flow:** **Race (solo)** clears couch pending and loads the race scene. **Local multiplayer** opens the lobby; each player presses their **Forward** key **in slot order** (P2 only after P1 is in, etc.); **Start** needs at least two joined players by default; race scene **LocalMultiplayerDirector** reads <c>OfflineLocalMatchConfig</c> for the player count.

### Defaults (no setup)

- **Player 1 (slot 0):** WASD, Space (jump), Left Ctrl (slide).
- **Player 2 (slot 1):** IJKL, T (jump), Y (slide).
- **Player 3 (slot 2):** Arrow keys, Right Ctrl (jump), Right Alt (slide).
- **Player 4 (slot 3):** Numpad 5 / 1 / 2 / 3 (forward / back / left / right), Numpad 0 (jump), Numpad Enter (slide).

### Step 1 — Change a binding from code (quick test)

Use **`PlayerInputStore.TrySetBinding`** so the same key cannot be assigned twice. Example:

```csharp
if (PlayerInputStore.TrySetBinding(0, PlayerGameAction.Jump, KeyCode.E, out string err))
{
    Debug.Log("OK");
}
else
{
    Debug.LogWarning(err);
}
```

Or reset one slot to defaults:

```csharp
PlayerInputStore.ResetSlotToDefaults(0);
```

### Step 2 — Split-screen slots

When **Local Multiplayer Director** spawns players, it sets **slot 0, 1, 2…** on each **`Player Controller`**. Each uses different defaults automatically.

**Test:** In split mode (Phase 4), two players should not steal each other’s keys if defaults are unchanged.

### If keys feel “wrong”

- Delete PlayerPrefs keys starting with **`TR_bind_s`** in the Registry / plist / Unity prefs (or add a small “Reset controls” button calling **`ResetSlotToDefaults`** for each slot).

---

## Phase 4 — Local split-screen (2–4 players)

**What it is:** One machine, several viewports, several runners.

### Step 1 — Make a player prefab

1. Duplicate your working **player** hierarchy from the scene (or copy the object).
2. Drag it into **Project** to make a **Prefab** (e.g. `Player_LocalMulti`).
3. On the prefab root: **Player Controller**, **Rigidbody**, **Capsule Collider**, **Player Gameplay Modifiers**, animator if you use it.
4. **Remove or disable** any **Camera** on the prefab that would fight the main camera **unless** you want the director to reuse it (director can add a camera if none).

### Step 2 — Spawn points

1. Create **4 empty objects** along the start line: `Spawn_P0` … `Spawn_P3` (positions + rotations facing the track).

### Step 3 — Director object

1. Empty GameObject: **`LocalMultiplayerDirector`**.
2. Add **`Local Multiplayer Director`** component.
3. **Enable Split Screen** = ON.
4. **Local Player Count** = `2` (or 3 / 4).
5. **Player Prefab** = your `Player_LocalMulti`.
6. **Spawn Points** size = 4; assign the four transforms in order.
7. **Disable Main Camera If Split** = drag your scene’s **Main Camera** (so only split cameras render).

### Step 4 — Hide the old solo player

If your scene still has the **original** player used before split:

- **Disable** that GameObject (or remove **`Player Controller`** from it) so you don’t have two “brains” on the track.

### Step 5 — Race flow

**`Race Manager`** already uses **`LocalMultiplayerDirector.Instance`** when split is active: HUD progress uses **player 0**, finish works for **any** spawned racer, reset moves everyone to spawn points.

**Test:**

1. Play: you should see **2 (or more)** viewports (stacked or grid).
2. Each player moves with **their slot’s** keys (Phase 3 defaults).
3. Finish the race — results should still appear; **Race Again** should reset all spawns.

### If the screen is black or duplicated

- Exactly **one** active **Audio Listener** (the director turns on listener only on the first split camera; disable extra listeners on other cameras if you added them manually).
- **Main Camera** should be **disabled** when split is on (assigned on the director).
- **Viewport rects:** if a camera’s rect is wrong, check **Local Multiplayer Director** player count (2 vs 4 changes layout).

### If only one player moves

- Check each spawned **`Player Controller`** **Player Slot Index** (director sets 0,1,2…).
- Confirm no two slots use the same keys after rebinding.

---

## Quick “did I break the build?” checklist

| Check | Action |
|--------|--------|
| Compile errors | **Console** — fix missing scripts / prefab references. |
| Player stuck | Ground **layer mask** on `Player Controller`; floor on correct layer. |
| Loot never fires | **Loot Box Table** assigned; **entries** have weight. |
| Split black screen | **Main Camera** assigned on director and disabled; split cameras exist. |

---

## Order to learn / demo

1. **Phase 1** pads/zones/teleport (no assets except scene objects).  
2. **Phase 2** loot table + pickup.  
3. **Phase 3** only if you change keys or use slots.  
4. **Phase 4** split when prefab + spawns are ready (needed to properly test freeze/slow on another runner).

---

## Phase 5 — Photon (PUN2): account, connect, room browser, online lobby

**What it is:** Cloud matchmaking **lobby + room list**, **create/join room**, then an **in-room lobby** (`02_OnlineLobby`) with ready check and host **Start Race** (`PhotonNetwork.LoadLevel` to the race scene). Offline **solo** and **couch** flows are unchanged; this path is optional until you enable Photon on `GameManager`.

**Prereqs:** Phases 0–4 behave as before. **Race scene** (`03_Race`) should load from the menu for local play first.

### Step 1 — Photon app id

1. Sign in at [Photon Dashboard](https://dashboard.photonengine.com/) and create (or open) a **Photon PUN** application.
2. Copy the **App Id**.
3. In Unity: **`Window` → `Photon Unity Networking` → `Highlight Photon Server Settings`** (or select **`PhotonServerSettings`** under `Assets/Photon/PhotonUnityNetworking/Resources/`).
4. Paste **App Id** into **App Id PUN**.
5. Note **Fixed Region** / **Dev Region** (see [`TOON_RUSH_MULTIPLAYER_PHASE.md`](TOON_RUSH_MULTIPLAYER_PHASE.md) if you see region override warnings in the Console).

### Step 2 — Build Settings and `GameSceneCatalog`

1. **`File` → `Build Settings`:** include these scenes **in order** (indices may differ; names must match the catalog):
   - `01_MainMenu`
   - `02_Lobby` (couch lobby; still used for local multiplayer)
   - `02_OnlineLobby` (Photon pre-race lobby UI)
   - `03_Race` (or your race scene)
2. Select the **`GameSceneCatalog`** asset (e.g. `Assets/Scriptable Objects/GameSceneCatalog.asset`).
3. Set **`MainMenuSceneName`** = `01_MainMenu`, **`LobbySceneName`** = `02_Lobby`, **`OnlineLobbyScene`** = `02_OnlineLobby`, **`RaceSceneName`** = exact race scene name (e.g. `03_Race`).
4. Assign this asset on **`GameManager`** (inspector **`Scene Catalog`**) and on **`OnlineLobbyController`** / **`OnlineRoomBrowserUI`** if they do not find it via `FindFirstObjectByType` at runtime.

### Step 3 — GameManager and Photon session

1. Open **`01_MainMenu`** (or your bootstrap scene that holds **`GameManager`**).
2. Select the **`GameManager`** GameObject (`DontDestroyOnLoad` / persistent root).
3. Set **`Network Session Mode`** = **Photon**.
4. Ensure **`Photon Network Session`** component exists on the **same** GameObject (add if missing). Optionally verify **`Automatically Sync Scene`** is enabled there for host-driven scene loads.
5. Enter Play Mode once: **`GameManager`** should create a child **`OnlineRoomManager`** when in Photon mode (no duplicate in scene needed).

### Step 4 — Main menu: connect UI + room browser

1. Add **`Photon Main Menu Connection`** (`PhotonMainMenuConnection`) to a GameObject that stays **enabled** when the user sees nick / connect UI (recommended: **Canvas root**), not only under a disabled “pre-connect” panel. Wire its serialized **panel / button / input** refs per your hierarchy.
2. Add **`Online Room Browser UI`** (`OnlineRoomBrowserUI`) to an active object (same Canvas is fine).
3. Assign **`Game Scene Catalog`** on **`OnlineRoomBrowserUI`**.
4. **Optional:** Assign **Create panel**, **room name / wager** TMP fields, and **Open Create / Confirm / Join Random / Refresh** buttons. If left empty, the script still creates a **scroll list** at runtime; you may still want buttons for create/join/random — hook them in the inspector or extend UI later.
5. **Flow:** User enters nickname and connects via **`PhotonMainMenuConnection`** → when **`PhotonNetwork`** reaches **ConnectedToMaster**, **`OnlineRoomBrowserUI`** joins the **lobby** and receives **`OnRoomListUpdate`** for the room list. Use **Refresh** if the list stays empty after connect.

### Step 5 — Room create / join → online lobby scene

1. From the browser, **Create** (name + wager), **Join** a listed room, or **Join Random** (`OnlineRoomManager`).
2. On **`OnJoinedRoom`**, **`EventBus.FireOnPhotonRoomJoined`** runs and **`OnlineRoomBrowserUI`** loads **`GameSceneCatalog.OnlineLobbyScene`** (`02_OnlineLobby`).
3. In **`02_OnlineLobby`**, the Canvas should have **`OnlineLobbyController`** and **`OfflineLocalLobbyController`** **disabled** on that scene copy only (couch lobby logic off). Assign **`Game Scene Catalog`** on **`OnlineLobbyController`** so **Start Race** knows **`RaceSceneName`**.

### Step 6 — In-room lobby → race

1. Each player: character arrows + **Ready** (custom properties `charIndex` / `isReady`).
2. **Master client** only: **wager** field (room property `wager`); all clients see read-only wager.
3. When everyone is ready, host **Start Race** calls **`OfflineLocalMatchConfig.SetGameModeOnlineFromMenu()`** then **`PhotonNetwork.LoadLevel(RaceSceneName)`**. Clients follow if **Automatically Sync Scene** is on.
4. **Back** leaves the room and returns to main menu state (see `OnlineLobbyController` + `GameManager`).

### Step 7 — What is not wired yet (next phases)

- **Networked player prefab** (`PhotonView`, ownership, input only on **IsMine**).
- **Race authority** (start line, finish, results) replicated for online.
- **Rematch / disconnect** polish.

More detail: **[`TOON_RUSH_MULTIPLAYER_PHASE.md`](Assets/Documents/TOON_RUSH_MULTIPLAYER_PHASE.md)** and the project-wide map **[`TOON_RUSH_PROJECT_AUDIT.md`](Assets/Documents/TOON_RUSH_PROJECT_AUDIT.md)**.

### If Photon does nothing

| Symptom | Check |
|---------|--------|
| Never connects | **App Id** in **PhotonServerSettings**; internet / firewall; Console for PUN errors. |
| No room list | Must be **ConnectedToMaster**; **`OnlineRoomBrowserUI`** calls **`JoinLobby`** only then. Connect first via **`PhotonMainMenuConnection`**. |
| Join OK but wrong scene | **`OnlineLobbyScene`** in catalog + **Build Settings**; **`SceneLoader.IsSceneInBuild`**. |
| Start Race loads wrong level | **`RaceSceneName`** on **`GameSceneCatalog`** matches build; **`OnlineLobbyController`** has catalog assigned. |

---

For more general project wiring (Game Manager, presentation, scenes), see **`TOON_RUSH_SIMPLE_GUIDE.md`**.
