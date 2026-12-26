# Spec Delta

## Purpose

Defines how the player's jet ski is steered, accelerated, tuned and coupled to the water, using a platform-independent input abstraction that works with a gamepad from the first playable build.

## ADDED Requirements

### Requirement: Input action abstraction

The game SHALL read steering, throttle, trick, pause and menu actions through a single `IInputSource` abstraction backed by Unity Input System actions for gamepad and keyboard.

#### Scenario: Gamepad steering
- **WHEN** the player tilts the left stick or presses the D-pad left/right
- **THEN** the same steering value is delivered to the watercraft as from keyboard arrow keys

#### Scenario: Keyboard fallback
- **WHEN** no gamepad is connected and the player presses the left arrow key
- **THEN** the watercraft steers left without any menu or settings change

### Requirement: Automatic acceleration

The watercraft SHALL accelerate automatically to a base cruise speed of 18 m/s and MUST NOT require a held throttle button to move forward.

#### Scenario: Start of race
- **WHEN** the countdown ends and the race starts
- **THEN** the watercraft reaches 18 m/s within 2 seconds without throttle input

### Requirement: Steering and grip

Steering SHALL rotate the watercraft with a maximum yaw rate of 90 degrees per second and MUST scale with the selected rider's Handling and Grip ratings.

#### Scenario: Full lock turn
- **WHEN** the player holds full steering for one second with a grip rating of 3
- **THEN** the watercraft heading changes by no more than 90 degrees and drifts laterally according to the Grip rating

### Requirement: Water surface coupling

The watercraft SHALL follow the visible water surface: pitch and roll MUST match the local wave normal, and large wave ramps SHALL launch the craft into the air.

#### Scenario: Ride a big wave
- **WHEN** the watercraft crosses a wave whose crest is at least 1.5 m above its current height
- **THEN** it becomes airborne, keeps its velocity and lands with a splash effect

### Requirement: Rider statistics

The game SHALL provide 4 selectable riders with Handling, Grip, Collision Stability, Maximum Speed and Acceleration ratings from 1 to 5, and these ratings MUST affect control behavior.

#### Scenario: Compare riders
- **WHEN** the player selects a rider with Handling 5 instead of Handling 1
- **THEN** the same steering input produces a visibly tighter turn

### Requirement: Watercraft tuning

The game SHALL offer three tuning axes (Handling Light↔Heavy, Engine Dash↔Top End, Grip Loose↔Tight) with NORMAL and CUSTOM presets, and the CUSTOM preset MUST persist between sessions.

#### Scenario: Save custom tuning
- **WHEN** the player sets Engine to Top End, saves CUSTOM, restarts the game and selects the same watercraft
- **THEN** the Top End setting is restored

### Requirement: Collisions do not change power

Collisions with obstacles or opponents SHALL NOT reduce engine power or count as a Miss.

#### Scenario: Hit a rock
- **WHEN** the watercraft collides with an obstacle while at power level 4
- **THEN** its power level stays 4 and a collision sound and stability reaction play
