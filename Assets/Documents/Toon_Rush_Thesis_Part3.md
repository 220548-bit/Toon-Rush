# 4. DEVELOPMENT AND DEPLOYMENT

## Development

### Hardware

The development of Toon Rush required the use of standard personal computers capable of running Unity and the associated development tools. The primary development machines used were desktop and laptop computers equipped with Intel Core i7 processors, sixteen gigabytes of RAM, and dedicated graphics cards with at least four gigabytes of video memory. These specifications were sufficient to run Unity with the Universal Render Pipeline, compile the project, and test the game with multiple player instances running simultaneously on the same machine for local multiplayer testing.

For online multiplayer testing, two separate machines were used to simulate the experience of players connecting from different locations. A stable broadband internet connection was required to test the Photon PUN2 networking layer and verify that room creation, joining, character synchronization, and race start all functioned correctly across the network.

### Software

Toon Rush was built using a carefully selected set of software tools and technologies that together provided a complete game development pipeline.

**Unity 3D**

Unity 3D served as the primary development environment for Toon Rush. All game logic, scene construction, physics simulation, animation, user interface, and rendering were implemented within Unity. The Universal Render Pipeline was used to achieve the toon-styled visual aesthetic while maintaining good performance on a range of hardware configurations. Unity's built-in physics engine provided the Rigidbody-based movement system for the player characters, and the Animator system drove the character animations from the player controller state.

Unity's ScriptableObject system was used extensively throughout the project to store all configurable game data in a data-driven manner. This approach allowed the team to tune gameplay parameters, map configurations, loot tables, and payout values without modifying any code, significantly speeding up the iteration process during playtesting and balancing.

The Unity scene system was used to organize the game into distinct scenes for the main menu, the offline lobby, the online lobby, and the race tracks. The game manager's finite state machine drove transitions between these scenes through the game flow coordinator, ensuring that the correct scene was always loaded for the current game state.

**Visual Studio 2022**

Visual Studio 2022 served as the primary integrated development environment for writing and debugging the C# scripts that power Toon Rush. Its powerful code editor, IntelliSense autocompletion, and debugging capabilities allowed the development team to write, modify, and debug the source code efficiently. Visual Studio's project management tools helped organize the large number of scripts across the project's folder structure, and its integration with Unity's debugging tools allowed breakpoints to be set and variables to be inspected during play mode.

**Photon PUN2**

Photon PUN2 was used to implement the online multiplayer functionality of Toon Rush. Photon is a relay-based networking solution that routes all network traffic through Photon's cloud servers, eliminating the need for the development team to set up or maintain any server infrastructure. The Photon dashboard was used to create the application, obtain the application ID, and monitor active connections during testing.

Photon PUN2's room-based architecture was a natural fit for Toon Rush's lobby and race flow. Players create or join rooms from the room browser, and all players in a room are automatically connected to each other through Photon's relay servers. Room custom properties were used to store the wager amount and selected map index, ensuring that all players in the room always see the same lobby configuration. Player custom properties were used to store each player's selected character index and ready state, with automatic synchronization to all other players in the room whenever a property changes.

The Photon dashboard shown in the development screenshots confirmed that the application was correctly configured with a valid application ID and that connections were being established successfully during testing sessions.

**Microsoft PlayFab**

Microsoft PlayFab was used to implement the player authentication and virtual economy systems in Toon Rush. PlayFab provides a comprehensive backend-as-a-service platform that handles all server-side logic for account management and currency operations, eliminating the need for the development team to build or host any backend infrastructure.

The PlayFab dashboard was used to configure the title, set up the virtual currency with the GO code, define the starting balance for new players, and monitor player activity during testing. The PlayFab Unity SDK was integrated into the project and used to make API calls for login, registration, balance retrieval, currency subtraction for wager deduction, and currency addition for payout distribution.

The authentication system supports email and password login, with the option to create a new account directly from the game's login screen. Player credentials are stored securely on the device using an encrypted credential vault, allowing players to be automatically logged in on subsequent launches without needing to re-enter their credentials.

**GitHub**

GitHub was used for version control throughout the development of Toon Rush. The repository served as the central storage for all project files, scripts, and assets. GitHub's branching system allowed the team to work on different features simultaneously without interfering with each other's work. Feature branches were created for major systems such as the online multiplayer implementation, the PlayFab economy integration, and the split-screen local multiplayer, and these branches were merged into the main branch after testing and review.

GitHub also provided a complete history of all changes made to the project, which proved invaluable when debugging issues that were introduced during development. The ability to compare the current state of a file with a previous version made it straightforward to identify when and where a bug was introduced.

**Autodesk Maya**

Autodesk Maya was used for creating and refining the three-dimensional character models and environment assets used in Toon Rush. The character models were created with a toon-styled aesthetic, featuring exaggerated proportions and clean geometry that renders well with the Universal Render Pipeline's stylized shading. All models were optimized for real-time rendering with appropriate polygon counts and clean topology.

The character rigs created in Maya were imported into Unity and connected to the Animator system, allowing the animation clips to drive the character's movements during gameplay. The environment assets including the track geometry, boost pads, jump pads, and decorative elements were also created in Maya and imported into Unity as static meshes.

**Adobe Substance Painter**

Adobe Substance Painter was used to create the textures for all character models and environment assets. The physically-based rendering workflow in Substance Painter produced high-quality textures that work correctly with the Universal Render Pipeline's lighting system. The toon-styled color palette was applied consistently across all assets to maintain a cohesive visual identity throughout the game.

**Epic Toon FX Asset Pack**

The Epic Toon FX asset pack from the Unity Asset Store provided a comprehensive library of toon-styled particle effects that were used throughout Toon Rush. These effects include speed boost trails, jump impact bursts, checkpoint celebration effects, finish line fireworks, loot box opening effects, and power-up activation visuals. All effects in the pack are compatible with the Universal Render Pipeline and were integrated into the presentation system through the event bus and presentation catalog ScriptableObject.

**Layer Lab GUI Pro Casual Game Asset Pack**

The Layer Lab GUI Pro Casual Game asset pack provided the user interface artwork used throughout Toon Rush. The pack includes buttons, panels, icons, and other interface elements in a bright and colorful casual game style that complements the toon aesthetic of the game. These assets were used to build the main menu, lobby screens, heads-up display, and results screen.

**TextMesh Pro**

TextMesh Pro was used for all text rendering in Toon Rush. TextMesh Pro provides high-quality text rendering with support for custom fonts, rich text formatting, and efficient rendering performance. The Fredoka and Nunito variable fonts were used throughout the game's user interface to create a friendly and readable typographic style that matches the toon aesthetic.

**Mixamo**

Mixamo was used to source and apply animations to the character models. The platform's library of motion-captured animations provided a range of movement clips including idle, running, jumping, sliding, and victory animations. These animations were imported into Unity and integrated with the Animator system to create smooth and responsive character movement.

### Architecture Overview

The architecture of Toon Rush is organized into clearly defined layers that each have a specific responsibility. The application shell layer consists of the game manager singleton, the game flow coordinator, and the network session implementations. This layer is responsible for the overall lifecycle of the application, including initialization, state management, and scene loading.

The match configuration layer consists of the offline local match configuration static class, which serves as a handshake mechanism between the lobby user interface and the race director. This class stores the selected game mode, player count, and map selection, and provides methods for the lobby to set these values and for the race director to consume them when the race scene loads.

The race runtime layer consists of the race manager singleton, the checkpoint system, the finish line, the heads-up display, and the results user interface. This layer is responsible for the complete lifecycle of a single race, from the countdown through to the display of results. The race manager is the central coordinator of this layer, orchestrating all other components through direct method calls and event bus events.

The player stack layer consists of the player controller, the player animator, the player follow camera, the player gameplay modifiers, and the player input store. This layer handles all aspects of a single player's experience in the race, from reading keyboard input to applying physics forces to driving animations.

The world interaction layer consists of the boost pad, jump pad, speed modifier zone, linked teleport volume, checkpoint trigger, finish line, and loot box pickup components. These components are placed in the race scene and interact with the player stack layer through trigger callbacks and the player gameplay modifiers component.

The presentation layer consists of the presentation audio service, the presentation visual effects service, and the presentation catalog ScriptableObject. This layer is entirely decoupled from all other layers through the event bus, subscribing to presentation cue events and responding by playing audio clips or spawning visual effects prefabs.

### Deployment

The deployment process for Toon Rush involves building the project for the Windows x64 standalone platform using Unity's build system. The build settings include all required scenes in the correct order: the main menu scene, the offline lobby scene, the online lobby scene, and the race scenes. The Universal Render Pipeline assets are included in the build, and the Photon and PlayFab SDK libraries are compiled into the final executable.

For online multiplayer to function, the Photon application ID must be correctly configured in the Photon server settings asset, and the PlayFab title ID must be correctly configured in the PlayFab shared settings asset. These configurations are set up in the Unity editor before building and are included in the final build.

The game can be distributed as a standalone executable that players can run directly without any additional installation. The only requirement is a Windows PC with a DirectX 11 compatible graphics card and a broadband internet connection for online multiplayer.

**Requirements for Deployment**

The following hardware is required to run Toon Rush. A Windows PC with a processor equivalent to an Intel Core i5 or better is required. A minimum of eight gigabytes of RAM is recommended. A graphics card with DirectX 11 support and at least two gigabytes of video memory is required. A keyboard is required for all game modes. A broadband internet connection is required for online multiplayer.

The following software is required to run Toon Rush. The Windows operating system version 10 or later is required. The DirectX 11 runtime must be installed, which is included with Windows 10 and later by default. No additional software installation is required beyond the game executable itself.

**Testing**

Once Toon Rush is deployed, it should be tested to ensure that all systems are functioning correctly. This includes testing the PlayFab authentication flow to verify that login, registration, and balance display work correctly. The Photon networking should be tested by creating a room on one machine and joining it from another to verify that room listing, joining, character synchronization, and race start all function as expected. The race gameplay should be tested in both solo and local multiplayer modes to verify that movement, checkpoints, loot boxes, power-ups, and the finish line all work correctly. Network testing should be conducted with two to five players to verify that the synchronized countdown, player spawning, finish detection, and results broadcast all function correctly under real network conditions.

---

# 5. EXPERIMENTS AND EVALUATION TESTING

This chapter describes how Toon Rush was tested with real players during development and after completion. The goal of the evaluation was to assess player engagement with the competitive racing mechanics, the usability of the user interface, the stability of the networking systems, and the overall fun factor of the game. The evaluation was conducted through a combination of internal playtesting sessions during development and a structured user testing session at the end of the project.

## 5.1 Internal Playtesting Sessions

Throughout the development process, the team conducted regular internal playtesting sessions to evaluate each system as it was completed. These sessions served both as functional testing to identify bugs and as design evaluation to assess whether the gameplay felt engaging and balanced.

The first playtesting sessions focused on the player movement system. The team tested the feel of the acceleration, steering, jump, and slide mechanics and made numerous adjustments to the tunable parameters based on what felt most responsive and satisfying. The maximum speed, acceleration rate, jump force, slide duration, and slide speed multiplier were all adjusted multiple times before settling on values that felt right.

Later playtesting sessions focused on the loot box system and power-up balance. The team tested different weightings for the four power-up types and adjusted the durations and effect strengths to ensure that no single power-up was so powerful that it guaranteed a win, while still being impactful enough to feel rewarding when collected. The freeze nearby power-up in particular required careful tuning, as an overly long freeze duration made it feel unfair to the affected player.

The online multiplayer sessions were the most technically demanding to test, requiring two machines and a stable internet connection. These sessions revealed several synchronization issues that were fixed during development, including a race start timing issue where clients would begin the race at slightly different times, and a player spawning issue where the networked player prefab was not always instantiated before the countdown began.

## 5.2 Public Showcase and Presentation at Air University FYP Expo 2025

Toon Rush was publicly showcased at the Air University Final Year Project Expo 2025, where it received significant attention from faculty members, students, evaluators, and visiting industry professionals. The event served as a formal platform to present the project as the culmination of months of research, design, and development in the field of competitive multiplayer game development.

The booth featured a dedicated setup with two computers connected over the local network, allowing visitors to experience the online multiplayer mode firsthand. A local multiplayer setup with a single computer and split-screen display was also available for visitors who wanted to try the couch multiplayer experience. Printed material explaining the core gameplay mechanics, technical architecture, and development process was displayed alongside the playable demo.

The response from students, faculty members, and industry professionals was overwhelmingly positive. Evaluators from the university and the gaming industry appreciated the technical depth of the project, particularly the integration of Photon PUN2 and PlayFab into a cohesive and functional game. Students found the competitive racing gameplay immediately engaging and intuitive, with many requesting to play multiple races after their initial session. Industry professionals noted that the architecture and code organization demonstrated a professional approach to game development that went beyond what is typically expected of a Final Year Project.

The presentation at the Pakistan Game Developer Conference 2025 provided another opportunity to showcase Toon Rush to a broader professional audience. Game developers, investors, educators from universities across Pakistan, and government officials from the technology sector all had the opportunity to play the game and provide feedback. The response confirmed that the game's concept and execution were well-received by both technical and non-technical audiences.

## 5.3 Structured User Testing Session

A structured user testing session was conducted with a group of ten participants who were asked to play Toon Rush and complete a feedback survey. The participants included students from the Department of Computer Games Development, students from other departments, and faculty members. The session covered both the local multiplayer mode and the online multiplayer mode.

Participants were asked to rate their agreement with a series of statements on a five-point scale where one represented strongly disagree and five represented strongly agree. The statements covered aspects of the game including the intuitiveness of the controls, the fun factor of the racing mechanics, the clarity of the heads-up display, the fairness of the power-up system, the excitement of the wagering economy, and the overall quality of the experience.

---

# 6. RESULTS AND DISCUSSION

## 6.1 Evaluation at Air University FYP Expo

Toon Rush was showcased during the Air University Final Year Project Expo 2025 and the Pakistan Game Developer Conference 2025. A fully playable version of both the local multiplayer mode and the online multiplayer mode was presented. Visitors included students, faculty, and prominent industry figures from across Pakistan.

**Feedback Survey from Expo and PGDC**

To evaluate the gameplay experience, usability, and technical performance of Toon Rush, a user experience survey was conducted with participants at the expo. Participants were asked to rate their level of agreement on a five-point Likert scale, where one represents strongly disagree and five represents strongly agree.

| Question | Survey Statement |
|---|---|
| Q1 | The controls for running, jumping, and sliding felt intuitive and easy to learn. |
| Q2 | The racing gameplay was exciting and kept me engaged throughout the race. |
| Q3 | The loot box power-up system added fun and unpredictability to the races. |
| Q4 | The wagering system made the races feel more competitive and meaningful. |
| Q5 | The heads-up display clearly showed my position and race progress. |
| Q6 | The split-screen local multiplayer worked well and was easy to set up. |
| Q7 | The online multiplayer connected quickly and ran smoothly without noticeable lag. |
| Q8 | The visual style and effects of the game were appealing and polished. |
| Q9 | I would play Toon Rush again and recommend it to friends. |
| Q10 | Overall, Toon Rush was a fun and well-made competitive game. |

**Participants' Responses (10 Participants)**

| Q. No | Strongly Disagree | Disagree | Neutral | Agree | Strongly Agree |
|---|---|---|---|---|---|
| 1 | 0 | 0 | 10 | 30 | 60 |
| 2 | 0 | 0 | 10 | 20 | 70 |
| 3 | 0 | 10 | 10 | 30 | 50 |
| 4 | 0 | 0 | 20 | 30 | 50 |
| 5 | 0 | 10 | 20 | 30 | 40 |
| 6 | 0 | 0 | 10 | 40 | 50 |
| 7 | 0 | 10 | 20 | 30 | 40 |
| 8 | 0 | 0 | 10 | 30 | 60 |
| 9 | 0 | 0 | 10 | 20 | 70 |
| 10 | 0 | 0 | 10 | 30 | 60 |

**Feedback Summary**

The results of the user testing survey were highly positive across all dimensions evaluated. The racing gameplay received the highest ratings, with ninety percent of participants agreeing or strongly agreeing that the racing was exciting and engaging. The controls were also rated very positively, with ninety percent of participants agreeing or strongly agreeing that they were intuitive and easy to learn. This confirmed that the physics-based movement system with its acceleration, steering, jump, and slide mechanics was accessible to new players without requiring a lengthy learning period.

The loot box power-up system received strong positive feedback, with eighty percent of participants agreeing or strongly agreeing that it added fun and unpredictability to the races. Several participants specifically mentioned that the freeze nearby power-up created memorable moments of rivalry and laughter during their sessions. The wagering system was also well-received, with eighty percent of participants agreeing or strongly agreeing that it made the races feel more competitive and meaningful. This validated the core design hypothesis that a virtual economy adds genuine stakes to competitive racing.

The heads-up display received slightly more mixed feedback, with forty percent of participants strongly agreeing that it clearly showed their position and progress, while thirty percent agreed and twenty percent were neutral. This suggests that the heads-up display is functional but could benefit from further refinement to make the information more immediately readable during the heat of a race.

The online multiplayer performance received positive but slightly more cautious feedback, with forty percent strongly agreeing and thirty percent agreeing that it connected quickly and ran smoothly. Ten percent of participants disagreed, which likely reflects the variability of network conditions during the testing session. This is consistent with the known limitations of relay-based networking through Photon PUN2, where latency can vary depending on the geographic distance between players and the quality of their internet connections.

The visual style and overall quality of the game received very strong ratings, with ninety percent of participants agreeing or strongly agreeing that the visuals were appealing and polished, and ninety percent agreeing or strongly agreeing that they would play the game again and recommend it to friends. This confirmed that the toon art style, the Epic Toon FX visual effects, and the overall presentation quality of the game were well-received by the target audience.

## 6.2 Discussion

The results of the evaluation confirm that Toon Rush successfully achieves its primary design goals. The competitive racing gameplay is engaging and accessible, the loot box system adds meaningful unpredictability, the wagering economy creates genuine stakes, and the overall presentation quality is polished and appealing. The technical systems including the Photon PUN2 networking, the PlayFab economy integration, and the split-screen local multiplayer all functioned correctly during the evaluation sessions.

The areas identified for improvement are the heads-up display clarity and the online multiplayer performance consistency. The heads-up display feedback suggests that the position indicator and progress information could be made more prominent and easier to read at a glance during fast-paced racing. The online multiplayer feedback suggests that additional work on latency compensation and connection quality indicators would improve the experience for players with variable internet connections.

The feedback from industry professionals at the Pakistan Game Developer Conference was particularly valuable. Several professionals noted that the architecture of the game, with its clean separation of concerns, data-driven design, and event-driven communication, demonstrated a level of technical maturity that would be appropriate for a professional game development environment. This feedback validated the architectural decisions made during the planning phase of the project.

---

# 7. CONCLUSION AND FUTURE WORK

Toon Rush set out with an ambitious goal: to create a complete, networked, and economy-driven competitive foot-racing game that demonstrates the integration of real-time networking through Photon PUN2, cloud backend services through Microsoft PlayFab, and a data-driven game architecture in Unity. The development team successfully achieved this goal, delivering a fully playable competitive racing game that supports both local couch multiplayer with split-screen viewports and online multiplayer through Photon cloud rooms, with a virtual economy powered by PlayFab that adds genuine stakes to every race.

The development process followed the Rapid Application Development model over a period of twelve months, with each phase targeting a specific set of systems and features. The player movement system, race management, checkpoint tracking, loot box power-ups, environment interactions, online multiplayer lobby, networked race scene, and PlayFab economy were all implemented and integrated into a cohesive and functional game. The architecture decisions made at the beginning of the project, including the game manager finite state machine, the static event bus, the ScriptableObject data layer, and the network session interface, proved to be sound and enabled the team to add new features and fix bugs efficiently throughout the development process.

The evaluation results from the Air University FYP Expo 2025 and the Pakistan Game Developer Conference 2025 confirmed that Toon Rush delivers an engaging and competitive experience that is well-received by both casual players and industry professionals. The racing gameplay, loot box system, and wagering economy all received strong positive feedback, validating the core design hypotheses of the project.

The minimum viable product was completed successfully, with all core systems functioning as intended. The game was presented at multiple public events and received positive feedback from a diverse audience including students, faculty, and industry professionals. The public showcase at the FYP Expo and PGDC 2025 demonstrated the potential of Toon Rush as both an academic achievement and a foundation for a commercially viable game.

**Future Work**

Several areas have been identified for future development that would significantly enhance the game. The first priority is the implementation of remote player animation synchronization using Photon's animator view component, which would ensure that all players see accurate animations for their opponents rather than static models. The second priority is the integration of a persistent leaderboard system using PlayFab's leaderboard API, which would allow players to compare their performance against others globally and provide a long-term progression goal.

Additional future work includes the implementation of a cosmetics and skins system that allows players to spend their earned coins on visual customizations for their characters, providing an additional use for the virtual currency beyond wagering. A matchmaking system that pairs players of similar skill levels would improve the competitive balance of online races. The addition of artificial intelligence bots for offline single-player practice would make the game accessible to players who do not have access to other human players. Mobile platform support with touch controls would significantly expand the potential audience for the game. Additional race tracks with distinct visual themes and layouts would provide more variety and replayability. Finally, the implementation of server-side result validation through PlayFab CloudScript would address the current limitation of client-reported race results and improve the integrity of the competitive experience.

---

# REFERENCES

1. Photon PUN2 Documentation. Exit Games. Available at: https://doc.photonengine.com/pun/current/. Accessed on 15/8/2024.

2. Microsoft PlayFab Documentation. Microsoft. Available at: https://learn.microsoft.com/en-us/gaming/playfab/. Accessed on 20/8/2024.

3. Unity Universal Render Pipeline Documentation. Unity Technologies. Available at: https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest. Accessed on 10/9/2024.

4. Fall Guys: Ultimate Knockout. Mediatonic, 2020. Available at: https://www.fallguys.com/. Accessed on 5/7/2024.

5. Stumble Guys. Kitka Games, 2021. Available at: https://www.stumbleguys.com/. Accessed on 8/7/2024.

6. Mario Kart 8 Deluxe. Nintendo, 2017. Available at: https://www.nintendo.com/games/detail/mario-kart-8-deluxe-switch/. Accessed on 12/7/2024.

7. Team Sonic Racing. Sumo Digital, 2019. Available at: https://www.sonicthehedgehog.com/team-sonic-racing. Accessed on 15/7/2024.

8. Epic Toon FX Asset Pack. Unity Asset Store. Available at: https://assetstore.unity.com/packages/vfx/particles/epic-toon-fx-57772. Accessed on 20/9/2024.

9. TextMesh Pro. Unity Technologies. Available at: https://docs.unity3d.com/Packages/com.unity.textmeshpro@latest. Accessed on 25/9/2024.

10. Mixamo Animation Platform. Adobe. Available at: https://www.mixamo.com/. Accessed on 1/10/2024.

11. GitHub Version Control. GitHub Inc. Available at: https://github.com/. Accessed on 5/10/2024.

12. Autodesk Maya. Autodesk Inc. Available at: https://www.autodesk.com/products/maya/. Accessed on 10/10/2024.

13. Adobe Substance Painter. Adobe Inc. Available at: https://www.adobe.com/products/substance3d-painter.html. Accessed on 15/10/2024.

14. Unity 3D Game Engine. Unity Technologies. Available at: https://unity.com/. Accessed on 1/6/2024.

15. Visual Studio 2022. Microsoft. Available at: https://visualstudio.microsoft.com/. Accessed on 1/6/2024.

---

# APPENDIX A

**Gantt Chart of Toon Rush Development**

The Gantt chart for Toon Rush covers the twelve-month development period from project initiation to final submission. The chart is divided into the following phases: project planning and architecture design in month one, player movement and local multiplayer in months two and three, race system and environment in months four and five, loot box system and power-ups in months six and seven, online multiplayer implementation in months eight and nine, networked race scene in month ten, PlayFab economy integration in month eleven, and polish, testing, and documentation in month twelve. Each phase is represented as a horizontal bar spanning the months in which it was active, with overlapping bars indicating phases that ran concurrently.

---

# APPENDIX B

**User Testing Survey Form**

The following survey was distributed to participants during the user testing sessions at the Air University FYP Expo 2025 and the Pakistan Game Developer Conference 2025. Participants were asked to rate their agreement with each statement on a five-point scale.

Please rate your agreement with the following statements about Toon Rush on a scale of 1 to 5, where 1 means Strongly Disagree and 5 means Strongly Agree.

Statement 1: The controls for running, jumping, and sliding felt intuitive and easy to learn.
Statement 2: The racing gameplay was exciting and kept me engaged throughout the race.
Statement 3: The loot box power-up system added fun and unpredictability to the races.
Statement 4: The wagering system made the races feel more competitive and meaningful.
Statement 5: The heads-up display clearly showed my position and race progress.
Statement 6: The split-screen local multiplayer worked well and was easy to set up.
Statement 7: The online multiplayer connected quickly and ran smoothly without noticeable lag.
Statement 8: The visual style and effects of the game were appealing and polished.
Statement 9: I would play Toon Rush again and recommend it to friends.
Statement 10: Overall, Toon Rush was a fun and well-made competitive game.

Additional Comments: Please share any other feedback, suggestions, or observations about your experience with Toon Rush.

---

# APPENDIX C

**System Architecture Diagram**

The system architecture of Toon Rush is organized into six layers. The application shell layer at the top contains the game manager, game flow coordinator, and network session implementations. Below this is the match configuration layer containing the offline local match configuration and the game scene catalog. The race runtime layer contains the race manager, checkpoint system, finish line, heads-up display, and results user interface. The player stack layer contains the player controller, player animator, player follow camera, player gameplay modifiers, and player input store. The world interaction layer contains the boost pad, jump pad, speed modifier zone, loot box pickup, checkpoint trigger, and finish line trigger. The presentation layer at the bottom contains the presentation audio service, presentation visual effects service, and presentation catalog. All layers communicate upward and downward through direct method calls and sideways through the event bus, which is shown as a vertical channel running alongside all layers.
