# Spec Delta

## Purpose

Defines the three computer-controlled racers so every race has four competitors whose speed and behavior scale with the selected difficulty.

## ADDED Requirements

### Requirement: Four racers per race

Single-player races SHALL contain the player plus exactly 3 AI opponents in the live order and ranking.

#### Scenario: Race start
- **WHEN** a Championship race begins
- **THEN** the order panel lists 4 racers including 3 AI entries

### Requirement: Waypoint and buoy following

AI opponents SHALL follow the course center-line waypoints and MUST pass red buoys on the right and yellow buoys on the left.

#### Scenario: AI passes a buoy correctly
- **WHEN** an AI opponent reaches a red buoy
- **THEN** its path goes to the buoy's right side and its power level increases

### Requirement: Difficulty scaling

AI speed and aggression SHALL scale with Normal, Hard and Expert difficulty, with Expert opponents using the highest target speed and the fewest steering mistakes.

#### Scenario: Expert opponents
- **WHEN** the same circuit is run on Expert instead of Normal
- **THEN** AI lap times are shorter and obstacles are placed more densely

### Requirement: Collision stability

AI opponents SHALL use the same Collision Stability rating and collision reactions as the player's rider.

#### Scenario: AI collision
- **WHEN** an AI opponent hits an obstacle
- **THEN** its power level is unchanged and its motion is perturbed according to its Collision Stability rating

### Requirement: Fair rubberbanding

AI opponents MUST NOT teleport or exceed the maximum speed of 26 m/s; any catch-up assistance SHALL be limited to a small speed adjustment.

#### Scenario: Player far ahead
- **WHEN** the player is more than 100 m ahead of an AI opponent
- **THEN** the AI's target speed increases by at most 2 m/s and never exceeds 26 m/s
