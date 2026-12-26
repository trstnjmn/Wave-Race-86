# Spec Delta

## Purpose

Defines the five game modes and the records/settings persistence loop so each mode is reachable, has its own rules, and stores its results between sessions.

## ADDED Requirements

### Requirement: Championship circuit

Championship SHALL run a multi-race circuit of 6/7/8 courses (Normal/Hard/Expert) with 4 racers, award points per race and end the circuit when advancement points are not met.

#### Scenario: Complete a circuit
- **WHEN** the player meets the final round's point threshold
- **THEN** the circuit ranking is shown and the next difficulty is unlocked

### Requirement: Time Trials

Time Trials SHALL race a single unlocked course against the best time with 1/1000-second precision and MUST offer a 5-choice pause menu (Continue, Restart, Watercraft Select, Course Select, Quit The Game).

#### Scenario: New record
- **WHEN** the player finishes 0.001 s faster than the stored best time
- **THEN** the initials entry screen opens and the new time is shown on the results screen

### Requirement: Initials and records

A new record SHALL accept 3 initials via gamepad, and time/score rankings MUST store Normal ("N") or Custom ("C") markers.

#### Scenario: Enter initials
- **WHEN** the player enters "ABC" and confirms
- **THEN** the results screen lists ABC with the new best time

### Requirement: Stunt Mode entry

Stunt Mode SHALL offer all 9 courses (including dolphin-park) and MUST use the Stunt scoring/checkpoint rules when launched.

#### Scenario: Start stunt run
- **WHEN** the player selects dolphin-park in Stunt Mode
- **THEN** the run starts with 4 checkpoints and a time limit

### Requirement: 2P VS split screen

2P VS SHALL use a split screen with Player 1 on top, allow independent watercraft selection with alternate colors, support a handicap toggle, and end the race when either player reaches the goal or retires.

#### Scenario: Handicap enabled
- **WHEN** handicap is ON for Player 2
- **THEN** Player 2's watercraft has a slightly higher top speed

### Requirement: Options and records

Options SHALL allow name changes, viewing time and score records, wave conditions, sound settings, erasing course records and save/load of watercraft and record data.

#### Scenario: Erase records
- **WHEN** the player confirms Erase Course Records
- **THEN** the selected course's times and scores are removed from the saved data

### Requirement: Persistence

Game settings, records, unlocked circuits, initials and custom tuning SHALL persist as JSON in `Application.persistentDataPath` and MUST survive an application restart.

#### Scenario: Restart after unlock
- **WHEN** the player unlocks Hard, quits the game and relaunches
- **THEN** Hard is still selectable and the saved best times are unchanged
