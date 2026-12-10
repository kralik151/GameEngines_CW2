# Quiet Hours

A Unity stealth game built around a procedurally generated office level. Sneak past patrolling guards, collect the data disc, and reach the exit elevator before you are caught.

## Features

- **Procedural level generation:** Builds a 40 × 40 grid with floor tiles, perimeter walls, cubicles, cabinets, elevators, a player start, and a guaranteed route between important locations.
- **Stealth movement:** Walk, sprint, crouch, and jump. Sprinting emits noise that nearby guards can investigate.
- **Guard AI:** Guards patrol assigned waypoints, detect the player using field of view and line of sight, investigate noises and last-known positions, chase, search, and return to patrol. Unreachable patrol points are skipped.
- **Objectives and level flow:** Collect the data disc to activate the exit elevator. Level keys can unlock configured doors. Getting caught reloads the current level.
- **Settings:** Supports left-handed movement defaults, difficulty-based chase speed, generated enemy count, and saved preferences. The current generator uses a 40 × 40 grid and defaults to five generated enemies.
- **Designer tools:** Custom guard-authoring tools support editable patrol routes and waypoint waits, Scene-view vision/hearing previews, route validation, and applying sensor presets to selected guards.

## Controls

| Action | Default control |
| --- | --- |
| Move forward / backward | **W / S** or **Up / Down Arrow** |
| Turn left / right | **A / D** or **Left / Right Arrow** |
| Sprint | Hold **Left Shift** or **Right Shift** |
| Crouch | Hold **Left Ctrl** or **C** |
| Jump | **Space** (while grounded and standing) |

When left-handed mode is enabled, **O / L** are additional forward/backward keys and **K / ;** are additional left/right turn keys. The regular WASD and arrow-key controls remain available. Player movement is blocked while a blocking UI panel is active.

## Getting started

1. Open the project in Unity (Unity 6) and allow the project assets to import.
2. Open the 'StartingScene' project scene from the `Assets/Scenes` folder.
3. For the procedural level, make sure the `ProceduralLevelGenerator` has its required prefabs assigned and a NavMesh Surface available for the guards.
4. Press **Play** in the Unity Editor. Collect the data disc, avoid the security guards, and enter the exit elevator.

## Custom editor

Select a guard to edit its patrol points and per-waypoint wait times in the Inspector. Use the Scene view to move waypoint handles and preview the guard's vision and hearing ranges. Use **Validate Patrol Route** to check the route against the NavMesh. Sensor preset assets can be created from **Assets > Create > NightShift > Sensor Preset** and applied to selected guards.

## Project details

- Unity project scripts use the .NET Standard 2.1 API profile.
- Runtime gameplay scripts are in `Assets/Scripts`; custom editor tooling is in `Assets/Editor`.
