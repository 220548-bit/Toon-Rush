# Game QA Testing Document - FYP-III

AIR UNIVERSITY
Department of Creative Technologies
BS Computer Game Development (BS-CGD)

TESTING DOCUMENT - Final Year Project (FYP-III)

| Field | Details |
|---|---|
| Project Title | Toon Rush: A Multiplayer Competitive Racing Game |
| Team Members | Fakhar Amjad - 210260 |
| | Abdullah Bin Masood - 210264 |
| Supervisor | Dr Imran Ihsan |
| Co-Supervisor | Sardar Danial Nasir |
| Submission Date | 15/05/2025 |
| Version | 1.0 |
| Semester | Spring 2025 |

CONFIDENTIAL - FOR ACADEMIC EVALUATION ONLY
---

## Document Control

### Revision History

| Version | Date | Author | Changes Made | Approved By |
|---|---|---|---|---|
| 1.0 | 01/04/2025 | Fakhar Amjad | Initial Release - Test Plan and Test Cases | Dr Imran Ihsan |
| 1.1 | 20/04/2025 | Abdullah Bin Masood | Added Bug Reports and Performance Results | Dr Imran Ihsan |
| 1.2 | 10/05/2025 | Fakhar Amjad | Final Sign-Off and Usability Results Added | Dr Imran Ihsan |

### Distribution List

| Name | Role | Organization |
|---|---|---|
| Dr Imran Ihsan | FYP Supervisor | Air University |
| Sardar Danial Nasir | Industrial Supervisor | Portsea Games |
| External Examiner | External Evaluator | Air University |

---

# 1. Introduction

## 1.1 Purpose

This document defines the complete Quality Assurance and testing strategy for Toon Rush, a PC multiplayer competitive foot-racing game developed as part of the Final Year Project under the BS Computer Game Development program at Air University. It establishes the testing scope, methodologies, tools, and acceptance criteria to ensure the game meets professional quality standards before final submission and public showcase at the Air University FYP Expo 2025.

## 1.2 Scope

1. Functional Testing - Verifying all game features including player movement, race management, checkpoint system, loot box power-ups, online lobby, local split-screen multiplayer, and PlayFab economy work as designed.
2. Performance Testing - Frame rate stability, scene load times, memory usage, and build size on target hardware.
3. Compatibility Testing - Windows platform compatibility across different hardware configurations and screen resolutions.
4. Usability Testing - Player experience evaluation, user interface and HUD readability, and control intuitiveness.
5. Regression Testing - Ensuring bug fixes did not introduce new issues in previously working systems.
6. Security Testing - Virtual currency integrity, wager validation, and Photon room property protection.
7. Network Testing - Photon PUN2 room creation, joining, synchronization, and race coordination under real network conditions.
