# Toon Rush — Multiplayer (PUN2) phase audit

**Scope:** Online session layer (PUN2), main-menu Photon connect, **room browser**, **`02_OnlineLobby`**, and **planned** full race networking. Offline solo and couch flows are unchanged (`OfflineLocalMatchConfig`, `LocalMultiplayerDirector`).

**Setup:** Step-by-step checklist → [`TOON_RUSH_PHASE_SETUP_AND_TEST.md`](Assets/Documents/TOON_RUSH_PHASE_SETUP_AND_TEST.md) **Phase 5**. Project-wide script/scene map → [`TOON_RUSH_PROJECT_AUDIT.md`](Assets/Documents/TOON_RUSH_PROJECT_AUDIT.md).

---

## Done (this phase)

| Area | Files / notes |
|------|----------------|
| Session seam | [`INetworkGameSession`](Assets/Scripts/Networking/INetworkGameSession.cs) extended with room-ish queries + `ConnectIfNeeded` / `Disconnect`. |
| PUN session | [`PhotonNetworkSession`](Assets/Scripts/Networking/PhotonNetworkSession.cs) on DDOL with `GameManager`; `AutomaticallySyncScene`; logs master connect / disconnect. **Static events** `ConnectedToMaster` and `Disconnected` so UI on disabled GameObjects still receives success/failure. |
| GameManager | [`GameManager`](Assets/Scripts/_Core/GameManager.cs) `NetworkSessionMode` (Offline / Photon), `NetworkSession` + `ActiveNetworkSessionMode`. |
| Main menu connect UI | [`PhotonMainMenuConnection`](Assets/Scripts/UI/PhotonMainMenuConnection.cs) — nickname → `PhotonNetwork.NickName`, pre-connect → connecting → main; subscribes to **`PhotonNetworkSession`** events (not `MonoBehaviourPunCallbacks` alone). |
| Offline stub | [`OfflineNetworkSession`](Assets/Scripts/Networking/OfflineNetworkSession.cs) implements new interface members as no-ops. |

---

## Known Photon / editor warnings

| Message | Meaning |
|---------|---------|
| **PUN is in development mode … 'dev region' is not empty (e.g. uae) it overrides the found best region** | In **PhotonServerSettings** (Resources), **Dev Region** is set. Development builds use it instead of ping-based best region. Clear **Dev Region** for production-like region selection, or keep it on purpose for fixed-region testing. |

---

## Wiring checklist (main menu)

1. **`GameManager`:** `Network Session Mode` = **Photon**; same GameObject has **`PhotonNetworkSession`** (and **`OfflineNetworkSession`** is still added automatically for the interface).
2. **`PhotonMainMenuConnection`:** Put on a GameObject that **stays active** while showing the connecting panel (e.g. **Canvas root**), **not** as the only component on **`PreConnectRoot`** — disabling that parent would stop callbacks if the script lived only there. (Events from `PhotonNetworkSession` fix the success path even if hierarchy is wrong; disconnect uses the same channel.)
3. **`OnlineRoomBrowserUI`:** On the same menu (or another **active** object under the Canvas), assign **`GameSceneCatalog`**. Optional: wire **Open Create / Confirm / Join Random / Refresh** buttons; list UI can be generated at runtime if parent refs are null.
4. **`GameSceneCatalog` asset:** `MainMenuSceneName`, `LobbySceneName`, **`OnlineLobbyScene`** (`02_OnlineLobby`), **`RaceSceneName`** (`03_Race`) must match **File → Build Settings** names exactly.
5. **PhotonServerSettings** (`Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.asset`): valid **App Id** from the [Photon Dashboard](https://dashboard.photonengine.com/); optional **Game Version** bump when breaking protocol. See **Known Photon / editor warnings** for dev region.

### Full setup (step by step)

See **[`TOON_RUSH_PHASE_SETUP_AND_TEST.md`](Assets/Documents/TOON_RUSH_PHASE_SETUP_AND_TEST.md) → Phase 5 — Photon account, connect, room list, online lobby.**

---

## Phase 2 — Online lobby (implemented)

| Piece | Location |
|-------|----------|
| Online game mode flag | `OfflineLocalMatchConfig.SetGameModeOnlineFromMenu()` — sets `GameMode.OnlineMultiplayer`, clears couch/solo pending flags. |
| Room API | [`OnlineRoomManager`](Assets/Scripts/Networking/OnlineRoomManager.cs) — `CreateRoom` / `JoinRoom` / `JoinRandomRoom`, room props `wager` + `status`, `OnJoinedRoom` → `EventBus.FireOnPhotonRoomJoined`, failures → `FireOnPhotonRoomFailed`. Auto-created under [`GameManager`](Assets/Scripts/_Core/GameManager.cs) when `NetworkSessionMode` is Photon (if none exists). |
| In-room lobby UI | [`OnlineLobbyController`](Assets/Scripts/UI/OnlineLobbyController.cs) on `02_OnlineLobby` Canvas: disables [`OfflineLocalLobbyController`](Assets/Scripts/UI/OfflineLocalLobbyController.cs) on the same object only in that scene; player props `charIndex` / `isReady`; master wager + `PhotonNetwork.LoadLevel(RaceScene)` after `SetGameModeOnlineFromMenu()`. Builds rows + chrome at runtime if references are unset. |
| Room browser | [`OnlineRoomBrowserUI`](Assets/Scripts/UI/OnlineRoomBrowserUI.cs) — `JoinLobby`, `OnRoomListUpdate`, create/join/random; subscribes to `EventBus.OnPhotonRoomJoined` → loads `GameSceneCatalog.OnlineLobbyScene`. |
| Events | [`EventBus`](Assets/Scripts/_Core/EventBus.cs) — `OnPhotonRoomJoined`, `OnPhotonRoomFailed`, cleared in `ClearAll`. |
| Catalog | [`GameSceneCatalog.OnlineLobbyScene`](Assets/Scripts/_Core/GameSceneCatalog.cs) default `02_OnlineLobby`. |
| Build | [`02_OnlineLobby.unity`](Assets/Scenes/02_OnlineLobby.unity) (copy of couch lobby with offline lobby component **disabled** + `OnlineLobbyController` added). Listed in **Editor Build Settings** after `02_Lobby`. |

Wire **`OnlineRoomBrowserUI`** on the main menu (Photon path): assign `GameSceneCatalog`; optional UI refs — list + create panel are created at runtime if null. Use **Open Create / Confirm / Join Random / Refresh** buttons in the inspector when you add them.

## Next (later)

- Networked player prefab (`PhotonView` + sync), input `IsMine`, spawn at race scene.
- `RaceManager` / master authority for start time and results; rematch over RPCs or room props.

---

## References

- [`OfflineLocalMatchConfig`](Assets/Scripts/Multiplayer/OfflineLocalMatchConfig.cs) — couch only; do not couple Photon room flow to this static handshake.
- [`LocalMultiplayerDirector`](Assets/Scripts/Player/LocalMultiplayerDirector.cs) — skips couch split when `CurrentGameMode == OnlineMultiplayer` (set via `OfflineLocalMatchConfig.SetGameModeOnlineFromMenu()` before race load).
- Project-wide script map: [`TOON_RUSH_PROJECT_AUDIT.md`](Assets/Documents/TOON_RUSH_PROJECT_AUDIT.md).
