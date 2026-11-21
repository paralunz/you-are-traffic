# You Are Traffic: Feature Specification

## Project Specification

Deliver one fully playable traffic-management game that demonstrates the core gameplay of *You Are Traffic*: traffic
simulation, traffic light control, pedestrian behavior, happiness management, and collision detection.

Single-player, offline PC.

## Core Gameplay Loop

1. Level starts and traffic slowly ramps up.
2. Player clicks a traffic area to control its traffic light.
3. Vehicles and pedestrians respond to their signals.
4. Player prevents collisions and pedestrian casualties.
5. Lane and crossing happiness are tracked independently.
6. Traffic slowly ramps down.
7. After 5 minutes, the level ends and the player's score is calculated.

## Main Features

### Traffic Light System

- Player can click on a traffic area to switch its traffic light between RED and GREEN.
- Traffic areas are detected using a bounding box and raycast from the mouse position.
- YELLOW acts as a 5-second cooldown when switching between RED and GREEN.
- Vehicles check their assigned traffic area's light before proceeding.

### Vehicle System

- Cars have basic movement, including acceleration and deceleration.
- Cars follow predefined routes or waypoints.
- Cars do not react to the vehicle in front of them. Only traffic lights determine whether they stop or proceed.
- Cars spawn at the beginning of the road, hidden by fog. They become visible when they leave the fog.
- Cars spawn at random intervals with a gradually increasing spawn rate.
- For the MVP, cars spawn every 3 seconds.
- Cars in the same lane can bump into each other without causing GAME OVER.
- If two cars from different lanes collide, it immediately causes GAME OVER.
- If lane happiness reaches 0, the lead car has a chance to ignore its traffic light and continue forward. Defined in
  **Disobedience Rules**.

> **Note:** A *lead car* is the car at the front of its lane.

### Pedestrian System

- Pedestrians follow predefined paths at a consistent speed.
- Pedestrians follow their assigned crossing signals.
- If crossing happiness reaches 0, a random pedestrian has a chance to ignore the crossing signal. Defined in
  **Disobedience Rules**.
- If a car hits a pedestrian, it immediately causes GAME OVER.

### Happiness System

- Each lane and pedestrian crossing has its own happiness value.
- Happiness decreases over time. The longer a lane or crossing remains underserved, the faster its happiness decreases.
- Happiness is limited to a range of 0 to 100.
- When a lane or crossing is allowed to flow, its happiness recovers at around 5 points per second.
- If lane happiness reaches 0, the lead car may ignore its traffic light.
- If crossing happiness reaches 0, a random pedestrian may ignore their crossing signal.

#### Disobedience Rules

- Disobedience only happens when happiness reaches 0.
- For cars, the lead car of the affected lane is selected.
- Every 5 seconds, there is a 1/6 chance that the selected car ignores its traffic light.
- For pedestrians, a random pedestrian from the affected crossing is selected.
- Every 5 seconds, there is a 1/6 chance that the selected pedestrian ignores their crossing signal.

### Scoring System

- Player score is based on the happiness of all lanes and pedestrian crossings.
- Overall happiness is calculated using the arithmetic mean of all happiness values.
- The final score is calculated when the level ends.
- 95% is S rank, 85% is A rank, 75% is B 60% is C and below is D

### Level System

- 3 levels with different roads from each other.
- Each level has preconfigured vehicle routes and pedestrian paths.
- Traffic volume gradually increases and then decreases.
- Each level lasts 5 minutes.
- The level is completed when the 5-minute timer runs out.
- The level immediately ends in GAME OVER if a fatal collision occurs.

### Game State System

- Main Menu
- Playing
- Paused
- Game Over
- Level Completed

### User Interface

- Main menu.
- Level Select menu.
- Pause menu.
- Game Over screen.
- Level Completed screen.
- Gameplay HUD:
  - Traffic light indicators.
  - Lane happiness.
  - Crossing happiness.
  - Overall happiness and score.

## Out of Scope

- More than 3 levels.
- Online or multiplayer.
- Advanced vehicle navigation or obstacle avoidance.
- Advanced pedestrian pathfinding.
- Realistic traffic physics.
- Complex city simulation.
- Progression or save systems.

## Completion Criteria

The project is complete when:

- [ ] The player can start, finish, and replay a level.
- [ ] The player can control traffic lights.
- [ ] Traffic lights switch correctly between RED, YELLOW, and GREEN.
- [ ] Cars spawn and follow predefined routes.
- [ ] Cars obey their assigned traffic lights.
- [ ] Traffic congestion can happen.
- [ ] Pedestrians spawn and follow predefined paths.
- [ ] Pedestrians obey their crossing signals.
- [ ] Happiness decreases and recovers correctly.
- [ ] Unhappy cars and pedestrians can ignore their signals.
- [ ] Same-lane car collisions do not cause GAME OVER.
- [ ] Different-lane car collisions cause GAME OVER.
- [ ] Car-pedestrian collisions cause GAME OVER.
- [ ] Game Over and Level Completed screens work.
- [ ] The final score is calculated and displayed.
- [ ] Player can select a level from the Level Seclect screen
