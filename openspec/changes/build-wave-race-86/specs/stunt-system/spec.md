# Spec Delta

## Purpose

Defines the Stunt Mode scoring loop: checkpoints, time limit, rings and acrobatic moves, so stunt runs are scoreable without racing opponents.

## ADDED Requirements

### Requirement: Checkpoints and time limit

A stunt course SHALL be split into 4 sections by checkpoints, and the player MUST pass each checkpoint before its time limit expires or the run ends.

#### Scenario: Miss a checkpoint deadline
- **WHEN** the player fails to reach a checkpoint before its limit
- **THEN** the run ends with the current total score shown

### Requirement: Time Score

Each tenth of a second remaining at a checkpoint SHALL award 5 points to the Time Score.

#### Scenario: 6.5 seconds remaining
- **WHEN** the player passes a checkpoint with 6.5 s remaining
- **THEN** 325 points are added to the Time Score

### Requirement: Ring Score

Passing through a ring SHALL award 50 points, consecutive rings add a further 50 points per ring, and a missed ring MUST reset the consecutive bonus to 50.

#### Scenario: Consecutive ring chain
- **WHEN** the player passes 5 consecutive rings
- **THEN** the Ring Score is 50 + 100 + 150 + 200 + 250 = 750 points

### Requirement: Acrobatic moves

The game SHALL detect Flip (vertical spin), Barrel Roll (horizontal spin), Handstand, Backwards, Standing and Somersault, and MUST award Stunt Score based on move type and accuracy.

#### Scenario: Successful flip
- **WHEN** the player performs a flip in the air and lands with legs in position
- **THEN** full Stunt Score points are awarded for the airtime

#### Scenario: Sloppy landing
- **WHEN** the player performs a flip with legs out of position
- **THEN** only 50% of the flip's points are awarded

### Requirement: Repeat penalty

Repeating the same acrobatic move after the second attempt SHALL award fewer points, and a successful run MUST use a variety of moves.

#### Scenario: Third handstand
- **WHEN** the player performs a third Handstand in one run
- **THEN** its Stunt Score is lower than the first Handstand's

### Requirement: Ramp speed

Acrobatic moves SHALL require enough speed before a ramp, and a failed jump MUST not award stunt points.

#### Scenario: Too slow for a ramp
- **WHEN** the player hits a stunt ramp below the required speed
- **THEN** no acrobatic move starts and no Stunt Score is awarded
