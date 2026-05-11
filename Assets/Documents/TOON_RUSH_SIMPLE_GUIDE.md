# Toon Rush — simple guide (what things do + what you should set up)

This doc uses **very plain language**. Read the bold parts if you are in a hurry.

---

## Part A — GitHub / “what we changed” (big picture)

We made the game easier to grow:

1. **Race screen numbers** — You can see how many checkpoints you touched vs how many exist.
2. **Jump** — You can’t double-jump by accident anymore. You get **one jump** until you **land** again.
3. **Sounds & sparkles** — Instead of many small scripts on every object, the game sends **one kind of message** (“something happened here”). **Two listeners** play sound or particles from **one settings file** (like a recipe book).
4. **Online lobby (PUN2, partial)** — **`PhotonNetworkSession`** + main-menu **connect** (`PhotonMainMenuConnection`), **room list** (`OnlineRoomBrowserUI`), and **`02_OnlineLobby`** (`OnlineLobbyController`). Race play is still built for **local** runners first; see **`TOON_RUSH_PHASE_SETUP_AND_TEST.md` → Phase 5** and **`TOON_RUSH_MULTIPLAYER_PHASE.md`**.
5. **We removed** the Unity menu that **auto-built** a prototype race scene (you build scenes yourself now).

---

## Part B — Explain like you’re five 🧒

### What is `GameManager`?

Think of a **traffic light** for the whole game: “menu”, “lobby”, “racing”, “results”, etc.  
It **stays alive** when you change scenes (if you set it up that way), so it can remember where you are.

**You:** Put **one** `GameManager` in a scene that always loads first (or your only scene for now).  
**Optional:** Give it a **Game Scene Catalog** (see below) when you have more than one scene.

---

### What is `Game Scene Catalog`?

A **note card** that lists **scene names**: main menu, lobby, race track, etc.

**What it does:** When the traffic light says “go to race”, another helper reads the card and loads the **race scene name** from the card.

**You:**  
- Right-click in Project → **Create → Toon Rush → Game Scene Catalog**.  
- Type the **exact** scene names (same as in **File → Build Settings**).  
- Drag that asset onto **`GameManager` → Scene Catalog**.

**Important:** If a name is wrong or the scene is **not** in Build Settings, the game **will not** load it (and may print a warning in the Console).

---

### What is `Game Flow Coordinator`?

A **little robot** on the same object as `GameManager`. It listens when the traffic light changes and **loads the right scene** from the catalog.

**You:** Usually **nothing** — `GameManager` adds it for you if it’s missing.

---

### What is `Scene Loader`?

Not a MonoBehaviour in the scene — it’s **code helpers** to load a scene by name and to check “is this scene in the build list?”.

**You:** Call it from your own scripts later if you want async loads.

---

### What is `Offline Network Session`?

A **toy phone** that isn’t connected to anyone. Later we swap it for **Photon (real phone)**.

**You:** Usually **nothing** — `GameManager` adds it if missing. Later your PUN code can replace or wrap this.

---

### What is `Event Bus`?

A **school bell**. One part of the game rings the bell (“race started”, “checkpoint count changed”, “play a sound/sparkle cue”). Other parts listen **without** knowing each other.

**You:** Don’t delete it. Don’t put game rules inside it — only **signals**.

---

### What is `Presentation Cue` + `Presentation Catalog`?

**Cue** = “hey, something fun happened” (jump, land, countdown beep, finish line, …).  
**Catalog** = the **recipe book**: which sound and which particle prefab goes with that moment.

**`Presentation Audio Service`** — only plays **sounds** from the book.  
**`Presentation VFX Service`** — only plays **particles** from the book (and cleans up slide dust).

**You:**

1. Create asset: **Create → Toon Rush → Presentation Catalog**. Fill in clips/prefabs when you have art (empty is OK — nothing plays).  
2. In your **race** scene, add an empty object, e.g. `Presentation`.  
3. Add components **`Presentation Audio Service`** and **`Presentation VFX Service`**.  
4. Drag the **same** `Presentation Catalog` into **both** components.  
5. Optional: put an **`Audio Source`** on the same object for UI beeps (set **Spatial Blend** to **0** for 2D UI sound).

**Particles:** Put **prefabs** from the Project window, not random scene objects (the code **creates** them when needed).

---

### What is `Race Session Settings`?

A **small recipe** only for the race loop: how long between “3, 2, 1”, how often the HUD updates progress, tiny wait before countdown.

**You:** Optional. **Create → Toon Rush → Race Session Settings**, then drag it onto **`Race Manager` → Session Settings**. If empty, `Race Manager` uses its own numbers in the Inspector.

---

### Race / player / UI scripts (still the same job)

| Script | Job in simple words |
|--------|---------------------|
| `Player Controller` | Reads keys, moves the body, jump, slide. **Rings the bell** for jump/land/slide for sounds/sparkles. |
| `Player Animator` | Tells the character mesh how to look (run, jump, slide). |
| `Player Follow Camera` | Camera follows the player. |
| `Race Manager` | Starts countdown, race timer, finish, results, race again loop. Sets `GameManager` state to **Results** when you finish. |
| `Checkpoint System` | Knows all checkpoints and how far you are on the track. |
| `Checkpoint Trigger` | “I was touched” → tells the system; **rings the bell** the first time that gate counts. |
| `Finish Line` | You finished → **rings the bell** + tells `Race Manager`. |
| `Race HUD` | Text on screen: countdown, time, track %, **checkpoints X / Y**. |
| `Results UI` | Big panel: time + **Race Again** button. |

---

## Part C — What you should make sure ✅

1. **Build Settings** — Every scene you want to **load by name** must be in **File → Build Settings** with the **checkbox on**.  
2. **Scene names** — Must match **exactly** (including capitals) what you typed in **Game Scene Catalog** and what you call in `SceneLoader`.  
3. **One `Game Manager`** — If you use `DontDestroyOnLoad`, don’t make a **second** one in another scene (it will destroy itself or fight).  
4. **Race scene** needs: player, spawn point, floor, checkpoints in order, finish line, `Race Manager` wired, `Checkpoint System` wired (path start/end if you use track %), UI canvas with HUD + results, **optional** `Presentation` object with the two presentation services.  
5. **Tags** — Checkpoints / finish still use whatever tags your project expects (see your other setup doc).  
6. **Ground layer** — Player ground check uses a **layer mask**; set it so the floor is detected.

---

## Part D — What should exist in each scene (cheat sheet)

### Right now (one scene only, e.g. `SampleScene`)

| Object / area | Scripts / pieces |
|---------------|------------------|
| **Systems** (empty GameObject, e.g. `Systems`) | `Game Manager` (+ auto `Game Flow Coordinator`, `Offline Network Session`). Optional: assign **Game Scene Catalog** when you add more scenes. |
| **Presentation** (optional) | `Presentation Audio Service`, `Presentation VFX Service`, same **Presentation Catalog**. Optional `Audio Source` for UI. |
| **Player** | `Rigidbody`, `Capsule Collider`, `Player Controller`, `Player Animator`, `Animator` on model if used. |
| **Camera** | `Player Follow Camera` (target set by `Race Manager` or you). |
| **Race** | `Race Manager`, `Checkpoint System`, each gate: collider + `Checkpoint Trigger`, finish: collider + `Finish Line`. |
| **UI** | Canvas: `Race HUD`, `Results UI`, TMP texts wired. |
| **World** | Ground mesh/colliders on correct **layer** for the player mask. |

### Later (multi-scene, offline + Photon)

| Scene | What lives there |
|-------|-------------------|
| **Bootstrap / first load** | `Game Manager` + catalog + **no** race gameplay (or loads next scene once). |
| **Main menu** | UI; **`PhotonMainMenuConnection`** + **`OnlineRoomBrowserUI`** when **`GameManager` → Network Session Mode = Photon** (see Phase 5 setup doc). |
| **Lobby (`02_Lobby`)** | Couch / offline lobby (`OfflineLocalLobbyController`). |
| **Online lobby (`02_OnlineLobby`)** | Photon pre-race UI (`OnlineLobbyController`); opens after joining a Photon room. |
| **Race** | Everything from the one-scene table **except** duplicate `Game Manager` (DDOL one survives). |

---

## Part E — Tiny glossary

- **ScriptableObject (SO)** — A **settings file** in the Project window, not in the world.  
- **Prefab** — A **blueprint** object you drag from Project into scenes or into SO fields.  
- **DontDestroyOnLoad** — Object **survives** when you change scenes.  
- **PUN2 / Photon** — Cloud matchmaking and synced scene loads: session + room browser + **`02_OnlineLobby`** wired; **full networked race** still TBD. Setup: **`TOON_RUSH_PHASE_SETUP_AND_TEST.md` (Phase 5)**, details **`TOON_RUSH_MULTIPLAYER_PHASE.md`**, code map **`TOON_RUSH_PROJECT_AUDIT.md`**.

---

## Part F — If something is silent or invisible

- **No sounds / particles** — Check `Presentation` object exists, both services have the **same catalog**, and the catalog fields are filled.  
- **No scene change** — Catalog name wrong, scene not in Build Settings, or you’re **already** in that scene (on purpose for “Race Again”).  
- **HUD checkpoint count wrong** — Checkpoints need **order index** set; `Checkpoint System` must exist in the scene.

---

*End of simple guide. For animator / layer setup, keep using `TOON_RUSH_SETUP_AND_ANIMATION.md`.*
