# Spec Delta

## Purpose

Defines the race HUD, guidance cues and audio feedback so the player always knows time, rank, lap, speed, power, misses and nearby opponents.

## ADDED Requirements

### Requirement: Race HUD elements

The race HUD SHALL display elapsed time, lap time, best lap time in red, rank, lap number, speed, live order, number of misses as X marks, opponent indicator and power meter.

#### Scenario: HUD on race start
- **WHEN** the race starts
- **THEN** all listed elements are visible and show the current race state

### Requirement: Power meter MAX state

The power meter SHALL show 5 segments and MUST display MAX POWER when level 5 is reached.

#### Scenario: Reach level 5
- **WHEN** engine power reaches level 5
- **THEN** the meter shows 5 filled segments and a MAX POWER label

### Requirement: Course Out guide arrow

When the player is close to leaving the course perimeter, a red arrow SHALL appear pointing back toward the course.

#### Scenario: Near boundary
- **WHEN** the watercraft is within 8 m of the perimeter boundary
- **THEN** the red guide arrow is shown and points to the nearest valid course point

### Requirement: Start/Finish time difference

When crossing the Start/Finish gate, the time difference between the player and the opponent immediately ahead SHALL be displayed, and MUST NOT appear when the player is leading.

#### Scenario: Behind an opponent
- **WHEN** the player crosses the gate 1.3 s behind the opponent ahead
- **THEN** the HUD displays a +1.3 s difference

### Requirement: Audio system

The game SHALL provide BGM loops (title/menu, race zones, options, victory), an engine loop whose pitch and volume follow speed, and SFX for splash, buoy, trick, crash and UI navigation, with crossfade between tracks.

#### Scenario: Change race zone
- **WHEN** the player enters a new race zone with its own music track
- **THEN** the previous track crossfades into the new one without a silent gap

### Requirement: Sound options

The Options screen SHALL allow Stereo, Mono and Headphones output modes and MUST allow background music to be toggled on and off.

#### Scenario: Mute BGM
- **WHEN** the player sets BGM to Off
- **THEN** music stops while engine and UI sounds keep playing

### Requirement: Menu feedback

Menus SHALL give visible focus highlight and audible confirm/cancel feedback on every gamepad navigation step.

#### Scenario: Move focus
- **WHEN** the player moves menu focus with the D-pad
- **THEN** the newly focused entry is highlighted and a navigation sound plays
