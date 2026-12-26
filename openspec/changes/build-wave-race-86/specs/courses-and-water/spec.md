# Spec Delta

## Purpose

Defines the course data model, the eight championship layouts, difficulty variants, wave conditions and the low-poly water surface the jet skis race on.

## ADDED Requirements

### Requirement: Course definition assets

Each course SHALL be a `CourseDefinition` ScriptableObject containing an ordered buoy sequence, a center-line waypoint list, a boundary polygon, start gate transform, obstacle placements, wave preset and best-lap field.

#### Scenario: Load a course
- **WHEN** a race starts with a selected course
- **THEN** its buoys, boundary, obstacles and wave preset are instantiated from that ScriptableObject

### Requirement: Eight championship courses

The game SHALL provide 8 original championship courses with distinct layouts and visual identities: coral-bay, amber-bay, harbor-blue, neon-city, fortress-reef, mirror-lake, palm-atoll and frost-coast, plus one practice course (dolphin-park).

#### Scenario: Select a course
- **WHEN** the player opens Course Select in Championship
- **THEN** exactly the courses unlocked for the current circuit are listed with their layout thumbnails

### Requirement: Original course display names

The 8 championship courses SHALL have original display names similar in style to, but not identical with, the reference names: Coral Bay, Amber Bay, Mirror Lake, Fortress Reef, Blue Harbor, Neon City, Frost Coast, Palm Atoll; plus Dolphin Park for the open training area.

#### Scenario: Course select labels
- **WHEN** the player opens Course Select
- **THEN** entries show these display names and no Wave Race 64 course names

#### Scenario: Free training label
- **WHEN** the player enters dolphin-park
- **THEN** it is labeled as a free training / stunt park, not a lap course

### Requirement: Open practice and stunt area

`dolphin-park` SHALL be an open water area with scattered ramps, rings, checkpoints, islands and piers for free practice and Stunt Mode, and MUST NOT be a closed lap circuit with a buoy sequence.

#### Scenario: Free practice
- **WHEN** the player enters dolphin-park for warm-up
- **THEN** they can ride freely with no lap counting, buoy passages or start/finish gate order

#### Scenario: Stunt run
- **WHEN** Stunt Mode runs on dolphin-park
- **THEN** its 4 checkpoints and rings define a route through the open area, not a closed lap

### Requirement: Difficulty circuits

Normal SHALL contain 6 courses, Hard 7 courses and Expert 8 courses, and higher difficulties MUST increase opponent speed and obstacle count.

#### Scenario: Hard circuit unlock
- **WHEN** the player clears the Normal circuit
- **THEN** Hard becomes selectable with 7 courses and faster opponents

### Requirement: Course orientation variants

The game SHALL provide 4 orientation variants for every championship course: Standard, Mirrored, Reversed and MirroredReversed. Mirroring MUST flip the X coordinates of waypoints, buoys, boundary, land, obstacles and wave origin/wind; reversing MUST reverse waypoint and buoy order, flip the start-gate direction and swap red/yellow buoy kinds so the pass-side rule still holds.

#### Scenario: Mirrored layout
- **WHEN** the player selects Mirrored for a course
- **THEN** the layout is the X-mirrored original with unchanged buoy pass rules

#### Scenario: Reversed layout
- **WHEN** the player selects Reversed for a course
- **THEN** race direction is opposite, buoy order is reversed and red/yellow buoy kinds are swapped

#### Scenario: Combined orientation
- **WHEN** the player selects MirroredReversed
- **THEN** both mirroring and reversing are applied consistently

### Requirement: Orientation availability and records

Expert / Reverse SHALL run its 8 courses in the Reversed orientation; Options SHALL let the player choose one of the 4 orientations for Time Trials and 2P VS; records MUST be keyed by course AND orientation.

#### Scenario: Expert circuit
- **WHEN** the player starts the Expert circuit
- **THEN** all 8 courses run in the Reversed orientation

#### Scenario: Separate records
- **WHEN** a best time is set on Mirrored Coral Bay
- **THEN** the Standard Coral Bay record is unchanged

### Requirement: Difficulty layout variants

Each championship course SHALL carry Normal and Hard difficulty variants that differ in all three ways: more obstacles, a faster AI target speed, and a different buoy sequence / racing line. Both variants MUST be validatable by CourseValidator.Run.

#### Scenario: Hard variant differences
- **WHEN** the Hard variant of a course is loaded instead of Normal
- **THEN** it has extra obstacles, a different buoy passing order or line, and a higher AI target speed

#### Scenario: Validator covers both
- **WHEN** CourseValidator.Run executes
- **THEN** it checks Normal and Hard variants for all 8 courses and all 4 orientations (64 checks) plus the open Dolphin Park area

### Requirement: Wave conditions

The game SHALL offer Calm, Normal and Wild wave conditions; only times set under the default wave condition MUST be recorded as ranked records.

#### Scenario: Wild waves
- **WHEN** the player sets wave conditions to Wild before a Time Trial
- **THEN** waves are visibly larger and the resulting time is not written to the ranked records

### Requirement: Low-poly water surface

The water SHALL use the imported LowPoly Water look (faceted triangle mesh, `WaterShaded.shader` foam/shore shading) and its CPU height sample MUST use the same sine-wave formula so physics matches the visible surface.

#### Scenario: Wave and physics agreement
- **WHEN** `WaterHeight.Sample(x, z, time)` is called at a vertex position
- **THEN** its returned height equals the rendered vertex height within 0.05 m

### Requirement: Boundary buoys and obstacles

Pink/red perimeter buoys SHALL mark the Course Out boundary, and obstacles MUST NOT overlap the buoy passage lanes.

#### Scenario: Obstacle placement validation
- **WHEN** the course validator runs on any course definition
- **THEN** no obstacle is inside the safety radius of a buoy or center-line waypoint

### Requirement: Environment identity

Each course SHALL have its own sky, fog, lighting color, water tint and low-poly prop set so the 8 courses are visually distinguishable.

#### Scenario: Frost coast look
- **WHEN** the frost-coast course loads
- **THEN** its cold sky, pale water tint and ice/rock props differ visibly from coral-bay
