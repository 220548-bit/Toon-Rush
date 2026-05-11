# 2. BACKGROUND AND LITERATURE REVIEW

## 2.1 Problem Statement

Traditional competitive gaming experiences have long been dominated by vehicle-based racing games and large-scale battle royale titles that require significant server infrastructure and large development teams to produce. The academic game development community has largely focused on single-player experiences or simple local multiplayer games, leaving a gap in the exploration of fully networked, economy-driven competitive games that can be built by small teams using modern middleware. The challenge of combining real-time networking, a virtual economy, local split-screen multiplayer, and engaging physics-based gameplay within a single project and within an academic timeline represents a meaningful and underexplored problem.

Furthermore, most existing foot-racing games either lack a meaningful economy layer or do not support both local and online multiplayer simultaneously. The absence of a wagering system in competitive racing games means that players have no persistent stake in the outcome beyond a temporary score, reducing the long-term engagement and replayability of the experience. Toon Rush addresses this gap by combining all of these elements into a single cohesive game.

## 2.2 Related Work and Previous Games

A thorough review of existing competitive racing games and multiplayer game frameworks was conducted to identify the gaps that Toon Rush addresses and to inform the design and technical decisions made during development.

**Fall Guys: Ultimate Knockout (2020)**

Developed by Mediatonic and published by Devolver Digital, Fall Guys is a battle royale party game where up to sixty players compete in obstacle course rounds. It is the closest genre relative to Toon Rush, featuring cartoon-styled characters competing in physical races with elimination mechanics. Fall Guys uses a dedicated server architecture with Epic Online Services for matchmaking and progression. While highly polished and commercially successful, it is a large-scale production developed by a team of hundreds of people. Toon Rush addresses a similar design space with cartoon characters racing using physics-based interactions, but at an academic scale using peer-to-peer Photon PUN2 rather than dedicated servers, and with a wagering economy rather than cosmetic progression. Fall Guys does not feature any form of wagering or virtual economy tied to race outcomes.

**Stumble Guys (2021)**

Developed by Kitka Games, Stumble Guys is a mobile and PC battle royale party game directly inspired by Fall Guys. It uses Photon for networking, making it a direct technical reference for the networking approach used in Toon Rush. Stumble Guys demonstrates that Photon PUN2 can support competitive racing gameplay at a meaningful scale. However, it lacks a wagering economy and focuses on elimination mechanics rather than direct foot-racing with power-ups and a coin system. The game also does not support local split-screen multiplayer, which is a key feature of Toon Rush.

**Mario Kart Series (Nintendo)**

The Mario Kart series is the definitive reference for competitive racing with power-ups. Its item box system, where players collect random items that can help themselves or hinder opponents, directly inspired the loot box system in Toon Rush. Mario Kart uses a rubber-banding item distribution system where trailing players receive more powerful items to keep races competitive. Toon Rush uses a simpler weighted random table but achieves a similar effect of keeping races exciting and unpredictable. Mario Kart does not feature a wagering economy or persistent player accounts with virtual currency, and its racing is vehicle-based rather than character-based foot-racing.

**Sonic Racing Series**

The Sonic racing series, including Sonic and Sega All-Stars Racing and Team Sonic Racing, demonstrates character-based racing with distinct movement mechanics and cooperative team features. Team Sonic Racing in particular features cooperative team mechanics and boost sharing between teammates. These games informed the approach to character-based movement feel in Toon Rush, particularly the importance of acceleration curves, jump feel, and the satisfaction of movement mechanics in making the racing experience enjoyable. However, these games are also vehicle-based and do not feature foot-racing mechanics or a virtual economy.

**Photon PUN2 by Exit Games**

Photon PUN2 is a Unity networking software development kit that provides room-based multiplayer with a relay server architecture. It is widely used in independent and academic game development for its ease of integration and its free tier that supports up to twenty concurrent users. PUN2 provides PhotonView for object ownership and authority, IPunObservable for per-frame data synchronization, remote procedure calls for event-based communication, and room and player custom properties for lobby state synchronization. Toon Rush uses PUN2 for all online multiplayer functionality, and the architecture of the networking layer was designed around PUN2's room-based model.

**Microsoft PlayFab**

Microsoft PlayFab is a backend-as-a-service platform for games that provides player authentication, virtual currency, player data storage, CloudScript for server-side logic, and analytics. It is used in commercial titles including Minecraft and Sea of Thieves. Toon Rush uses PlayFab for email and password authentication and virtual currency management using the GO coin. The integration demonstrates how academic projects can leverage enterprise-grade backend services without building or maintaining any server infrastructure, significantly reducing the development burden while providing a production-quality economy system.

**Unity Universal Render Pipeline**

Unity's Universal Render Pipeline provides a scalable and high-performance rendering pipeline suitable for stylized games across a range of hardware. Toon Rush uses the Universal Render Pipeline for its toon-styled visual aesthetic, with multiple quality presets configured via render pipeline asset ScriptableObjects. The Epic Toon FX asset pack provides particle effects that are compatible with the Universal Render Pipeline and contribute significantly to the visual polish of the game.

**Summary of Gap Analysis**

The review of existing games and technologies reveals a clear gap in the market and in academic game development. No existing academic or commercial title simultaneously combines foot-racing mechanics, a loot-based power-up system, a real virtual economy with wagering, both online and local multiplayer support, and PC platform targeting. Toon Rush uniquely addresses all of these dimensions within a single project, demonstrating that a small team can build a complete and polished competitive experience using modern middleware and a well-designed architecture.

| Game or System | Foot Racing | Power-Ups | Wagering Economy | Online Multiplayer | Local Split-Screen |
|---|---|---|---|---|---|
| Fall Guys | Yes | Yes | No | Yes | No |
| Stumble Guys | Yes | Yes | No | Yes | No |
| Mario Kart | No (kart) | Yes | No | Yes | Yes |
| Sonic Racing | No (kart) | Yes | No | Yes | Yes |
| Toon Rush | Yes | Yes | Yes | Yes | Yes |

---

# 3. SYSTEM DESIGN

## 3.1 System Working Mechanism Model

Toon Rush is structured around a persistent game manager finite state machine that drives all scene transitions, a static event bus for decoupled inter-system communication, and a clean separation between offline and online modes through a network session interface and a static match configuration class. The overall application flow begins with the game launching and the game manager initializing in the boot state. If PlayFab is configured, the player is directed to the authentication screen to log in with their email and password. After successful authentication, the player arrives at the main menu where they can choose to race solo, play locally with friends on the same machine, or connect to the Photon cloud for online multiplayer. From the main menu, players enter a pre-race lobby where they configure their character, agree on a wager, and signal their readiness. When all players are ready, the race scene is loaded and the race begins with a synchronized countdown. After the race concludes, the results screen displays placements and coin changes, and players can choose to race again or return to the main menu.

The game manager defines six states that represent the major phases of the application. These states are Boot, Auth, MainMenu, Lobby, Race, and Results. The game flow coordinator listens to state change events from the game manager and loads the appropriate scene from the game scene catalog ScriptableObject. This design decouples scene loading from the state machine entirely, meaning the game manager does not need to know which scenes exist or what their names are. It only needs to know which state it is in, and the coordinator handles the rest.

The event bus is a static class that defines all game-wide events as delegate types. Systems fire events by calling static fire methods, and other systems subscribe to those events in their enable callbacks and unsubscribe in their disable callbacks. This pattern eliminates direct cross-references between unrelated systems and makes it straightforward to add new subscribers without modifying existing code. Key events include race started, race finished, countdown tick, race results ready, loot pickup toast, shared heads-up display countdown text, currency balance changed, insufficient funds, Photon room joined, and Photon room failed.

All tunable game data is stored in ScriptableObjects following Unity's data-driven design principles. The game scene catalog stores scene name strings and an optional map registry reference. The map registry stores an array of map data assets, each with a display name, scene name, and optional preview sprite. The character registry stores character data for lobby display and network spawning. The loot box table stores a weighted array of loot box entries. The payout table stores coin delta values per placement and finish status. The race session settings store countdown step duration, heads-up display update interval, and pre-countdown delay. The presentation catalog maps presentation cue kinds to audio clips and visual effects prefabs.

### 3.1.1 Game Characters

Toon Rush features toon-styled three-dimensional characters that compete in the foot race. Characters are selected in the pre-race lobby and their selection is synchronized across all connected clients through Photon player custom properties. The character registry ScriptableObject stores character data including the display name, the network prefab resource path, and the lobby icon sprite.

All characters in Toon Rush share identical movement mechanics. There are no per-character unique abilities during the race itself. Character selection is a cosmetic choice in the current implementation, with the architecture designed to support per-character abilities as a future extension. This design decision was made deliberately to ensure that the competitive experience is fair and skill-based rather than dependent on character choice.

The character animations are driven by the player animator component, which reads the current state from the player controller and sets the appropriate parameters on the Unity Animator. The speed parameter is a normalized float between zero and one that blends between the idle and running animations based on the player's current velocity. The grounded parameter is a boolean that controls landing transitions. The sliding parameter is a boolean that triggers the slide animation. The jump parameter is a trigger that is consumed by the animator when the jump animation should play.

The animation clips included in the project cover all the movement states a player can be in during a race. The ninja idle animation plays when the player is standing still. The run forward animation plays during normal running. The running forward flip animation is used for speed boost visual effects. The jump animation covers the arc of a jump. The slide animation shows the low crouch position during a slide. The victory idle animation plays after a player finishes the race.

### 3.1.2 Story Mode (Race Mode)

Toon Rush does not feature a traditional narrative story mode. Instead, the core experience is the competitive race itself, which serves as the primary mode of play. The race mode is the heart of the game and is designed to be immediately engaging and replayable. Each race is a fresh competition with different outcomes depending on the players' skill, the power-ups they collect, and the wager they have placed.

The race begins with a synchronized countdown that counts down from three to one before displaying the go signal. During the countdown, all player inputs are disabled so that no player can gain an unfair advantage by moving early. When the go signal appears, all players are simultaneously given control of their characters and the race begins. The race continues until all players have either crossed the finish line, been disqualified for not finishing within the time limit, or been removed for extended inactivity.

The track is designed as a continuous path from the starting line to the finish line, with checkpoints placed at regular intervals along the route. These checkpoints serve two purposes. First, they track each player's progress along the track, which is used to calculate live position rankings displayed on the heads-up display. Second, they serve as respawn points if a player falls off the track, teleporting them back to the last checkpoint they passed rather than to the very beginning of the race.

### 3.1.3 Multiplayer Mode

The multiplayer mode in Toon Rush is the primary competitive experience and exists in two forms. The online multiplayer mode uses Photon PUN2 to connect players over the internet, while the local couch multiplayer mode allows multiple players to compete on the same machine using split-screen viewports.

In online multiplayer, the host player creates a room with a specified wager amount and the room appears in the room browser for other players to join. Once all players have joined and selected their characters, the host can start the race when everyone has marked themselves as ready. The race scene is loaded simultaneously on all clients through Photon's synchronized scene loading, and each client spawns their own networked player avatar at their designated spawn point. The master client coordinates the countdown and collects finish reports from all clients before broadcasting the final results to everyone.

In local couch multiplayer, players join the lobby by pressing their forward key on their respective keyboard slots. The first player slot is automatically joined when the lobby loads. Players two through four join by pressing their configured forward key. Once at least two players have joined, the host can start the race. The local multiplayer director spawns all players at their designated spawn points and configures the split-screen viewports so that each player sees the game from their own camera perspective.

### 3.1.4 Core Mechanics

The core mechanics of Toon Rush are designed to be simple to learn but rewarding to master. The movement system is physics-based, meaning that players feel the weight and momentum of their character rather than experiencing instant direction changes. Forward acceleration builds up gradually to a maximum speed, and releasing the forward key causes the character to decelerate naturally. This creates a satisfying sense of momentum that rewards players who maintain their speed through corners and obstacles.

The jump mechanic requires the player to be moving forward at a minimum speed before they can jump. This prevents players from jumping on the spot and encourages them to maintain momentum throughout the race. The jump uses an upward impulse force applied to the physics body, and the height of the jump can be increased by collecting a big jump power-up from a loot box. The slide mechanic reduces the player's collider height, allowing them to pass under obstacles, and provides a temporary speed boost while sliding. The slide lasts for a fixed duration before the player automatically returns to their normal stance.

The loot box system is the primary source of power-ups in the game. Loot boxes are placed at strategic points along the track and are collected by running through them. When a player collects a loot box, the loot box table performs a weighted random roll to determine which power-up the player receives. The four power-up types are speed boost, which multiplies the player's forward speed for a short duration; big jump, which increases the impulse force of the next jump; freeze nearby, which applies a freeze effect to all opponents within a radius that temporarily prevents them from moving; and slow nearby, which applies a speed reduction multiplier to all opponents within a radius for a short duration. These power-ups create dynamic and unpredictable race situations that keep the competition exciting even when one player has a significant lead.

The boost pad and jump pad environment objects provide additional ways for players to gain speed advantages. Boost pads are flat surfaces on the track that multiply the player's forward speed while they are in contact with the pad. Jump pads are trigger volumes that apply a large upward impulse to any player who runs over them, launching them into the air and allowing them to cover large distances quickly. Speed modifier zones are areas of the track that apply a persistent speed reduction to any player within them, representing hazards such as mud or sticky surfaces that slow players down.

## 3.2 Concept of the Game

Toon Rush is a competitive multiplayer foot-racing game that seeks to combine the accessibility and fun of party racing games with the depth and stakes of a virtual economy. The central concept is to create a game where every race matters because players have wagered their hard-earned coins on the outcome. Winning a race is not just about bragging rights but about growing your coin balance and unlocking the ability to enter higher-stakes races. Losing a race costs you coins, creating a genuine risk-and-reward dynamic that keeps players engaged and motivated to improve.

The toon art style was chosen to make the game visually appealing and approachable to a wide audience. The exaggerated character designs, bright colors, and cartoon-style visual effects create a lighthearted and fun atmosphere that contrasts with the competitive intensity of the racing itself. This contrast between the playful visual style and the genuine competitive stakes is a deliberate design choice that makes the game feel unique.

The game is designed to be played in short sessions of five to ten minutes per race, making it suitable for both casual play and extended competitive sessions. The quick race format means that a losing player can immediately enter another race to try to win back their coins, creating a compelling loop that encourages continued play.

## 3.3 Control Scheme of the System

The control scheme for Toon Rush is designed to be simple and intuitive while supporting up to four players on a single keyboard. Each player slot has six configurable actions that can be rebound through the control rebinding panel in the main menu.

The default control layout for player one uses the W key to move forward, the S key to move backward, the A key to steer left, the D key to steer right, the Space key to jump, and the Left Control key to slide. Player two uses the I key to move forward, the K key to move backward, the J key to steer left, the L key to steer right, the T key to jump, and the Y key to slide. Player three uses the Up Arrow key to move forward, the Down Arrow key to move backward, the Left Arrow key to steer left, the Right Arrow key to steer right, the Right Control key to jump, and the Right Alt key to slide. Player four uses the Numpad 8 key to move forward, the Numpad 5 key to move backward, the Numpad 4 key to steer left, the Numpad 6 key to steer right, the Numpad 0 key to jump, and the Numpad Enter key to slide.

All of these bindings can be changed through the control rebinding panel, which detects key presses and assigns them to the selected action. The rebinding system includes conflict detection to prevent two actions in the same player slot from being assigned to the same key.

| Action | Player 1 | Player 2 | Player 3 | Player 4 |
|---|---|---|---|---|
| Move Forward | W | I | Up Arrow | Numpad 8 |
| Move Backward | S | K | Down Arrow | Numpad 5 |
| Steer Left | A | J | Left Arrow | Numpad 4 |
| Steer Right | D | L | Right Arrow | Numpad 6 |
| Jump | Space | T | Right Ctrl | Numpad 0 |
| Slide | Left Ctrl | Y | Right Alt | Numpad Enter |

## 3.4 Game Story

Toon Rush does not feature a traditional narrative story in the conventional sense. The game's story is the story of competition itself. Players are toon-styled athletes who compete in high-stakes foot races for fame and fortune. The world of Toon Rush is a vibrant and colorful racing circuit where the best runners from around the world gather to test their speed, skill, and cunning against each other.

Each race is a chapter in the ongoing story of a player's career as a competitive racer. Starting with a modest coin balance, players enter low-stakes races to build their wealth and reputation. As their coin balance grows, they can enter higher-stakes races with larger wagers and more intense competition. A bad run of races can deplete a player's coins and force them to rebuild from a smaller balance, creating a narrative arc of triumph and adversity that is unique to each player's experience.

The tracks themselves tell a visual story through their environments. The first environment features a bright and sunny outdoor setting with lush greenery, clear skies, and a track that winds through open fields and gentle hills. The second environment takes place in a more dramatic setting with different lighting and atmosphere, providing visual variety and a sense of progression as players unlock new tracks.

## 3.5 Physics of the Game

The physics system in Toon Rush is critical to creating a responsive and satisfying movement experience. The game uses Unity's built-in physics engine with a Rigidbody component on each player character, configured with interpolation for smooth visual movement and continuous collision detection to prevent players from passing through thin geometry at high speeds.

Gravity is set to a value that provides a snappy and responsive feel rather than a realistic simulation. This means that jumps feel powerful and purposeful, and players return to the ground quickly after a jump rather than floating in the air for an extended period. The physics body is constrained to prevent rotation on the forward and sideways axes, ensuring that the character always remains upright and does not tumble when colliding with obstacles.

The ground detection system uses a combination of a downward raycast and a sphere overlap check from the base of the character's capsule collider. This dual approach ensures reliable ground detection even on uneven surfaces and at the edges of platforms. The ground layer mask is configurable in the inspector, allowing the designer to specify exactly which surfaces the player can stand on.

The slide mechanic interacts with the physics system by reducing the height of the capsule collider to half its normal value during the slide duration. This allows the player to pass under obstacles that would normally block their path. The slide also applies a speed multiplier to the player's forward velocity, making it a useful technique for maintaining speed through tight sections of the track.

Collision detection between players is handled by the physics engine, with pairwise collision ignoring applied between players spawned in the same race. This prevents players from physically blocking each other or getting stuck together, which would create frustrating gameplay situations. In online multiplayer, the pairwise collision ignoring is applied after a short delay following spawn to ensure that all player objects are present before the ignore rules are applied.

## 3.6 Win and Lose Conditions

The win and lose conditions in Toon Rush are designed to be clear, fair, and meaningful. In the race itself, a player wins by being the first to cross the finish line after passing all required checkpoints. The finish line trigger validates that the player has passed through all checkpoints in the correct order before registering their finish. This prevents players from taking shortcuts that bypass sections of the track.

Players are ranked by their finish order, with the first player to cross the finish line receiving first place, the second player receiving second place, and so on. If a player does not finish within the race time limit, they receive a did-not-finish result and are penalized with a coin deduction. If a player remains stationary for an extended period, the away-from-keyboard detection system issues a warning and eventually disqualifies the player with a larger coin penalty.

In terms of the economy, a player wins a race in the fullest sense when they finish first and receive the entire coin pool, which is equal to the wager amount multiplied by the number of players in the race. All other players lose their wager amount. This winner-takes-all economy creates high stakes and intense competition, as every player knows that only the fastest racer will profit from the race.

## 3.7 Functional Requirement Specification

The functional requirements of Toon Rush define the specific behaviors that the system must exhibit to deliver the intended experience.

**Stakeholders**

The primary users of the system are players using Windows PCs who experience both the online and local multiplayer modes. The game developers are responsible for implementing, maintaining, and updating the system. Quality assurance testers ensure the game's stability, functionality, and user experience are optimized. The academic supervisors evaluate the project against the requirements of the Final Year Project program.

**System Actors and Goals**

| Actor | Role | Goals |
|---|---|---|
| Player (Online) | Competes in online races against other players | Connect to Photon, join a room, select character, wager coins, race, receive payout |
| Player (Local) | Competes in local races on the same machine | Join a slot, select character, race, receive results |
| Game System (Unity) | Manages gameplay, physics, networking, and economy | Maintain real-time responses, track race state, manage checkpoints, ensure fair results |
| Photon Network | Provides real-time relay networking | Synchronize player positions, room state, and race events across all clients |
| PlayFab Backend | Manages player accounts and virtual currency | Authenticate players, store coin balances, process wager deductions and payouts |

**Functional Requirements**

The system shall allow players to create and join Photon rooms from the main menu room browser. The system shall support character selection in the lobby with synchronization across all connected clients. The system shall allow the host player to set a wager amount that is stored as a room property and visible to all players. The system shall require all players to mark themselves as ready before the host can start the race. The system shall load the race scene simultaneously on all clients when the host starts the race. The system shall spawn each player at their designated spawn point in the race scene. The system shall run a synchronized countdown from three to one before enabling player input. The system shall track each player's progress along the track using a checkpoint system. The system shall display live position rankings on each player's heads-up display. The system shall detect when a player crosses the finish line and record their finish time and placement. The system shall apply a time limit to the race and assign did-not-finish status to players who do not finish in time. The system shall detect extended player inactivity and disqualify away-from-keyboard players after a warning period. The system shall compile race results and display them on the results screen after the race ends. The system shall deduct the wager amount from the winner's coin balance before the race and add the full pool to their balance after winning. The system shall support local split-screen multiplayer with up to four players using individually configured keyboard bindings. The system shall allow players to rebind their keyboard controls through the control rebinding panel. The system shall authenticate players through PlayFab using email and password login. The system shall display the player's current coin balance on the main menu and lobby screens.

## 3.8 Use Case Diagrams

The use case diagram for Toon Rush illustrates the interactions between the primary actors and the system. The player actor interacts with the system through the following use cases: launching the game, logging in with PlayFab, browsing available rooms, creating a room, joining a room, selecting a character, setting a wager, marking as ready, racing, collecting loot boxes, using power-ups, crossing the finish line, viewing results, and returning to the main menu. The Photon network actor interacts with the system by providing room listing, room creation and joining, player property synchronization, scene loading, and event broadcasting. The PlayFab backend actor interacts with the system by authenticating the player, providing the coin balance, processing wager deductions, and processing payout additions.
