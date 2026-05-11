# Technical Design Document

MDC/QMS/PROC/430

---

# TOON RUSH: A MULTIPLAYER COMPETITIVE RACING GAME WITH REAL-TIME NETWORKING AND VIRTUAL ECONOMY

**Fakhar Amjad – 210260**
**Abdullah Bin Masood – 210264**

Session 2021–25

Supervisor: Dr Imran Ihsan
Industrial Supervisor: Sardar Danial Nasir

DEPARTMENT OF COMPUTER GAMES DEVELOPMENT
FACULTY OF COMPUTING & AI
AIR UNIVERSITY ISLAMABAD
2025

---

## APPROVAL

The Department of Computer Games Development, Faculty of Computing & AI, Air University Islamabad, accepts this thesis submitted by the following group members in its present form, and it satisfies the dissertation requirements for the degree of BS in Computer Games Development.

| S.No | Reg. No | Student Name | CGPA | Signature |
|------|---------|--------------|------|-----------|
| 01 | 210260 | Fakhar Amjad | 3.35 | |
| 02 | 210264 | Abdullah Bin Masood | 2.71 | |

**Approved by**

Name of Supervisor: Professor Dr Imran Ihsan
Designation: Chair, Department of Creative Technologies, Air University
Signature: ___________________________

Name of Industrial Supervisor: Sardar Danial Nasir
Designation: CEO Portsea Games
Signature: ___________________________

HOD
Department of Computer Games Development
Faculty of Computing & AI
Air University Islamabad

---

## CERTIFICATE

It is certified that the following project group members have carried out all the work related to the thesis titled "TOON RUSH: A MULTIPLAYER COMPETITIVE RACING GAME WITH REAL-TIME NETWORKING AND VIRTUAL ECONOMY" under my supervision at the Department of Computer Games Development, Faculty of Computing & AI, Air University Islamabad, in partial fulfillment for the award of a degree of BS in Computer Games Development.

| S.No | Reg. No | Student Name |
|------|---------|--------------|
| 01 | 210260 | Fakhar Amjad |
| 02 | 210264 | Abdullah Bin Masood |

Name of Supervisor: Professor Dr Imran Ihsan
Designation: Chair, Department of Creative Technologies, Air University
Signature: ___________________________

Name of Industrial Supervisor: Sardar Danial Nasir
Designation: CEO Portsea Games
Signature: ___________________________

HOD
Department of Computer Games Development
Faculty of Computing & AI
Air University Islamabad

---

## AUTHORS' DECLARATION

We hereby declare that we have produced the work presented in this thesis during the scheduled period of study. We also declare that this thesis does not incorporate, without acknowledgment, any material previously submitted for a degree in any university and that, to the best of our knowledge and belief, it does not contain any material previously published or written by another person where due reference is not made in the text. If a violation of Higher Education Commission (HEC) rules on research has occurred in this thesis, we shall be liable to punishable action under the plagiarism rules of the HEC.

Fakhar Amjad ___________________________

Abdullah Bin Masood ___________________________

---

## ACKNOWLEDGEMENT

We would like to express our sincere appreciation to all those who have contributed to the successful completion of our final year project, Toon Rush.

First and foremost, we would like to thank Allah, the Almighty, for granting us the strength, patience, and wisdom to complete this project. Without His countless blessings and guidance, none of this would have been possible. All praise is due to Him, our Creator and Sustainer.

We would like to express our gratitude to Professor Dr. Imran Ihsan, our project supervisor, for his invaluable guidance, advice, and support throughout the project. His expert knowledge, counsel, and insightful feedback have been instrumental in shaping the direction of our work and keeping us focused on our goals throughout the development process.

We would also like to extend our heartfelt gratitude to our industrial supervisor and tech advisor, Sardar Danial Nasir, who is the CEO of Portsea Games, for his exceptional technical guidance, visionary input, and unwavering support throughout the development. His industry expertise and innovative perspective greatly enriched our project and helped us align our vision with real-world game development standards.

We also want to express our sincere gratitude to Professor Dr. Hameedur Rehman, Chair of the Department of Computer Games Development at Air University, for providing us with the knowledge, skills, and expertise we needed to complete this project successfully.

We would like to thank our families and friends for their constant support, inspiration, and motivation during our academic journey. Their encouragement kept us going during the most challenging phases of development.

Last but not least, we would like to thank all the participants who took part in our playtesting sessions and provided us with useful feedback and insights into their experience with the game. Their honest opinions helped us improve the game significantly.

Without the support and assistance of all the above individuals, this project would not have been possible. Thank you.

---

## ABSTRACT

The rapid growth of online multiplayer gaming has created a strong demand for competitive experiences that combine real-time networking, virtual economies, and engaging gameplay mechanics. Toon Rush is a PC multiplayer competitive foot-racing game developed in Unity using the Universal Render Pipeline, Photon PUN2 for real-time cloud networking, and Microsoft PlayFab for backend account management and virtual currency. The game places up to five toon-styled characters on a single continuous track where players compete using keyboard controls to run, jump, slide, and activate power-ups collected from loot boxes scattered along the track. Before each race, players wager in-game coins managed by PlayFab, and the top finishers receive a share of the total pool. The system supports both local couch multiplayer with split-screen viewports for up to four players and online multiplayer through Photon cloud rooms for up to five players. This thesis documents the technical architecture, system design, gameplay mechanics, networking implementation, economy integration, and evaluation of Toon Rush, demonstrating how a data-driven and event-driven architecture can support both offline and online multiplayer modes within a single unified codebase. Playtesting results confirmed that the game delivers an engaging and competitive experience with stable networking performance and a rewarding economy loop.

Keywords: Multiplayer Game, Unity, Photon PUN2, PlayFab, Virtual Economy, Competitive Racing, Real-Time Networking, Split-Screen, Game Development

---

## TABLE OF CONTENTS

1. INTRODUCTION
   - 1.1 Introduction
   - 1.2 Game-Based System
   - 1.3 Problem Statement and Proposed System
   - 1.4 Aims and Objectives
   - 1.5 Scope of the Proposed System
   - 1.6 Software Development Life Cycle

2. BACKGROUND AND LITERATURE REVIEW
   - 2.1 Problem Statement
   - 2.2 Related Work and Previous Games

3. SYSTEM DESIGN
   - 3.1 System Working Mechanism Model
   - 3.2 Game Characters
   - 3.3 Game Modes
   - 3.4 Core Mechanics
   - 3.5 Concept of the Game
   - 3.6 Control Scheme of the System
   - 3.7 Game Story
   - 3.8 Physics of the Game
   - 3.9 Win and Lose Conditions
   - 3.10 Functional Requirement Specification
   - 3.11 Use Case Diagrams

4. DEVELOPMENT AND DEPLOYMENT

5. EXPERIMENTS AND EVALUATION TESTING

6. RESULTS AND DISCUSSION

7. CONCLUSION AND FUTURE WORK

REFERENCES

APPENDICES

---

# 1. INTRODUCTION

## 1.1 Introduction

The competitive multiplayer gaming genre has experienced explosive growth over the past decade, driven by the widespread availability of broadband internet, cloud-based backend services, and powerful cross-platform game engines that have made it easier than ever for developers to create connected experiences. Players increasingly seek games that combine fast-paced, skill-based gameplay with social interaction, competitive ranking, and meaningful economic stakes. Racing games in particular have a long and celebrated history of competitive appeal, from arcade classics to modern online titles, because they offer clear and measurable outcomes. The question of who crosses the finish line first is universally understood, yet the journey to that finish line can be filled with strategy, rivalry, and excitement through the use of power-ups, environmental hazards, and player interaction.

Despite this rich history, the majority of competitive racing games focus on vehicles such as cars, karts, or motorcycles. Foot-racing games that place human characters in direct competition on a shared track, combined with real-time power-up interactions and a wagering economy, represent a relatively underexplored niche in the gaming landscape. The combination of character-based movement mechanics such as running, jumping, and sliding with real-time multiplayer networking and a virtual coin economy creates a unique and compelling design space that this project sets out to explore.

Toon Rush is a PC multiplayer competitive foot-racing game developed as a Final Year Project at the Department of Computer Games Development, Air University Islamabad. The game is built in Unity using the Universal Render Pipeline for visual quality and performance, Photon PUN2 for real-time cloud multiplayer, and Microsoft PlayFab for player account management and virtual currency. Up to five players compete on a single continuous toon-styled 3D track, using keyboard controls to run, jump, slide, and activate power-ups. Before each race, players wager in-game coins, and the top finishers receive a share of the total pool. The project demonstrates how modern game development tools and cloud services can be combined to produce a complete, networked, and economy-driven competitive game within an academic development timeline.

## 1.2 Game-Based System

Toon Rush is a competitive multiplayer foot-racing game designed for PC on the Windows platform. Players connect to a shared Photon cloud room from the main menu, enter a pre-race lobby where they select their character and agree on a wager amount, and then race on a toon-styled three-dimensional track filled with boost pads, jump pads, loot boxes, and environmental hazards. The game supports two distinct multiplayer modes. The first is local couch multiplayer, which allows up to four players to share a single screen using split-screen viewports and individually configured keyboard controls. The second is online multiplayer through Photon PUN2, which allows up to five players to connect over the internet from separate machines.

The core gameplay loop is straightforward and immediately understandable. Players run forward as fast as possible, use the environment to gain speed advantages, collect loot boxes to receive randomly rolled power-ups, and use those power-ups to hinder opponents or boost their own performance. The first player to cross the finish line wins, and the top three finishers receive coin payouts proportional to their placement. This creates a compelling risk-and-reward dynamic where the wager system adds genuine stakes to every race.

The game uses a data-driven architecture built around ScriptableObjects for all configurable data, a static event bus for decoupled communication between systems, and a persistent game manager singleton that drives a finite state machine across all scenes. This architecture ensures that the offline and online modes share the same core race logic while differing only in how players are spawned and how race events are synchronized across the network.

## 1.3 Problem Statement and Proposed System

Competitive multiplayer games typically require significant infrastructure to function correctly. Real-time networking, account management, currency systems, and matchmaking are all complex problems that have historically required large teams and significant resources to solve. For independent developers and academic projects, building all of these systems from scratch within a limited timeframe is impractical. At the same time, simply using off-the-shelf solutions without a deep understanding of their integration creates fragile systems that are difficult to maintain, extend, or debug.

The specific problem this project addresses is how a small development team can build a complete, networked, and economy-driven competitive game that supports both local and online multiplayer within an academic project timeline, using modern middleware and a clean and maintainable architecture. The challenge is not just technical but also architectural, requiring careful decisions about how systems communicate, how data flows between scenes, and how the offline and online modes can coexist without duplicating logic.

The proposed system, Toon Rush, addresses these challenges through several key design decisions. Photon PUN2 is used for real-time room-based multiplayer, handling player synchronization, room properties, and synchronized scene loading across all connected clients. Microsoft PlayFab is used for player authentication through email and password login, virtual currency management using the GO coin, and balance tracking across sessions. A static event bus pattern is used for decoupled communication between gameplay systems, so that networking, user interface, audio, and visual effects layers can all subscribe to game events without requiring direct references to each other. ScriptableObjects are used for all data-driven configuration including map catalogs, character registries, loot tables, and payout tables, so that designers can tune the game without modifying any code. The system supports both local couch multiplayer and online multiplayer from the same codebase, with a clean mode-switching mechanism that allows the race scene to behave correctly regardless of how it was entered.

## 1.4 Aims and Objectives

The aim of this project is to develop a PC multiplayer competitive foot-racing game that demonstrates the integration of real-time networking through Photon PUN2, cloud backend services through Microsoft PlayFab, and a data-driven game architecture in Unity, producing a complete and playable competitive experience for both local and online players.

The objectives of the project are as follows. The first objective is to design and implement a competitive foot-racing game with running, jumping, sliding, and power-up mechanics using Unity's physics engine. The second objective is to implement real-time online multiplayer using Photon PUN2, including room creation, lobby management, character synchronization, and synchronized race start across all clients. The third objective is to implement local couch multiplayer with split-screen viewports and per-player keyboard input rebinding for up to four players sharing a single machine. The fourth objective is to integrate Microsoft PlayFab for player authentication, virtual currency management, and pre-race wagering with post-race payout distribution. The fifth objective is to design a data-driven architecture using ScriptableObjects, a static event bus, and a persistent game manager finite state machine that cleanly separates concerns across all systems. The sixth objective is to implement a loot box system with weighted random power-up rolls that affect player speed, jump height, and nearby opponents. The seventh objective is to implement a checkpoint-based race progress system that tracks player positions in real time and displays live standings on per-player heads-up displays. The eighth and final objective is to evaluate the game through playtesting sessions and gather feedback on gameplay balance, network performance, and overall user experience.

## 1.5 Scope of the Proposed System

The scope of Toon Rush covers a well-defined set of systems and features that together deliver a complete competitive racing experience. On the authentication and economy side, the game includes PlayFab login with email and password, display name management, and virtual currency management using the GO coin. Players can wager coins before each race, and the winner receives the entire pool while other participants see a net loss equal to their wager.

On the networking side, the game includes a Photon main menu connection flow with nickname entry, a room browser that lists available rooms with their wager and player count, room creation and joining, an online lobby with character selection synchronized across all clients, a ready system, map selection controlled by the host, and synchronized race start via PhotonNetwork.LoadLevel. In the race scene, each client spawns their own networked player avatar, and the master client coordinates the countdown and collects finish reports from all clients before broadcasting the final results.

On the gameplay side, the game includes keyboard-based movement with forward acceleration, steering, jumping, and sliding. The environment includes boost pads that increase speed, jump pads that launch players into the air, speed modifier zones that slow players down, and loot boxes that award random power-ups. The four power-up types are speed boost, big jump, freeze nearby opponents, and slow nearby opponents. A checkpoint system tracks each player's progress along the track and is used for live position ranking on the heads-up display. A finish line trigger ends the race for each player as they cross it.

The local multiplayer mode supports up to four players with split-screen viewports, individually configured keyboard bindings, and a couch lobby where players join by pressing their forward key. Multiple race tracks are supported through a map registry system that allows the host to select the track before the race begins.

Features that are explicitly outside the scope of this project include mobile controls and touch input, in-app purchases or real-money transactions, a minimap, in-game chat or voice communication, a cosmetics or skins system, persistent leaderboards, artificial intelligence bots for offline play, and console platform support.

## 1.6 Software Development Life Cycle

### 1.6.1 RAD Model

Toon Rush was developed using the Rapid Application Development model. This iterative approach was chosen because the project requirements evolved significantly as the team gained hands-on experience with Photon PUN2 and PlayFab integration, and because the gameplay mechanics required frequent playtesting and tuning cycles that a traditional waterfall model would not accommodate. The RAD model allowed the team to build working prototypes of each major system independently, test them in isolation, and then integrate them progressively into the full game. Each iteration produced a playable build that could be evaluated against the design goals, with feedback incorporated into the next development cycle.

### 1.6.2 Development Timeline of Toon Rush

The development of Toon Rush was completed over a period of approximately twelve months, divided into focused phases that each targeted a specific set of systems and features.

The first month was dedicated to foundation and planning. The project began with ideation sessions and meetings with supervisors to finalize the game concept and define the technical approach. Research was conducted on competitive racing game design, Photon PUN2 architecture, and PlayFab integration. The team created the initial Game Design Document, defined the folder structure, and set up the Unity project with the Universal Render Pipeline, Photon PUN2, and the PlayFab SDK. Core architecture decisions were made during this phase, including the game manager singleton finite state machine, the static event bus pattern, ScriptableObject-driven data, and the network session interface that separates offline and online modes.

The second and third months focused on player movement and local multiplayer. The player controller was implemented with physics-based movement including forward acceleration, steering through yaw rotation, jumping with impulse force, and sliding with capsule collider height reduction. The player animator was wired to drive the animation state machine from controller state. The player follow camera provided a third-person damped follow experience. The local multiplayer director was implemented to spawn one to four players at designated spawn points, configure split-screen viewport rectangles, and wire per-camera heads-up display canvases. The player input store was implemented with per-slot key bindings saved in PlayerPrefs, and the control rebinding panel provided a full rebinding interface for all four player slots.

The fourth and fifth months focused on the race system and environment. The race scene was built with a continuous track, checkpoint triggers, boost pads, jump pads, speed modifier zones, and a finish line. The checkpoint system tracked each player's progress as a normalized value along the track. The race manager implemented the countdown sequence, race loop, finish detection, did-not-finish and away-from-keyboard handling, and results generation. The heads-up display was implemented with per-player canvases showing live position, race timer, and loot toast notifications. The results screen showed placement, coins won or lost, and a rematch option.

The sixth and seventh months focused on the loot box system and power-ups. The loot box pickup and loot box table ScriptableObject were implemented with weighted random rolls. The player gameplay modifiers component handled timed speed multipliers, freeze effects, jump bonuses, and area-of-effect radius effects on nearby players. Visual effects prefabs from the Epic Toon FX asset pack were wired to event bus presentation cues for jump, land, slide, speed boost, checkpoint, and finish events.

The eighth and ninth months focused on online multiplayer through Photon PUN2. The Photon network session was implemented as a network game session backed by PUN2, with static events for connected-to-master and disconnected callbacks so that user interface components on disabled game objects could still receive them. The main menu connection handler managed nickname entry and the connection user interface. The room browser listed available rooms with prefab row views. The room manager handled room creation, joining, and random joining with room properties for wager, map index, and status. The online lobby controller implemented the in-room lobby with player rows, character selection synchronized via player custom properties, wager input for the host, map selection via room properties, a ready system, and level loading to start the race.

The tenth month focused on the networked race scene. The Photon race spawn director was implemented to spawn the local player's networked player prefab when entering the race scene inside a Photon room. The player controller was updated with Photon view authority gates so that remote players do not run local physics simulation. The race manager was updated to wait for all networked racers to register before starting the countdown. The networked race coordinator was added to handle master-client-authoritative countdown broadcast, ensuring all clients start the race at the same synchronized time.

The eleventh month focused on PlayFab economy integration. The PlayFab currency service was implemented to handle email and password login, virtual currency balance retrieval, wager deduction, and payout addition. The main menu authentication controller provided login and signup user interface. The currency display showed the live coin balance. The wager manager handled pre-race wager deduction and post-race payout distribution.

The twelfth and final month was dedicated to polish, testing, and documentation. Final playtesting sessions were conducted with two to five players in both local and online modes. Bugs were fixed, gameplay balance was tuned including movement speeds, loot weights, and the payout table, and audio and visual effects polish was applied throughout. The project was documented and prepared for submission.
