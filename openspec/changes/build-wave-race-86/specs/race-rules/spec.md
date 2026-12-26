# Spec Delta

## Purpose

Defines the observable racing rules derived from the reference manual: buoy passage, engine power, misses, laps, course-out, start positions, finishing order and championship points.

## ADDED Requirements

### Requirement: Red and yellow buoy passage

Red buoys SHALL be passed on the right and yellow buoys on the left, in an alternating course sequence.

#### Scenario: Correct red pass
- **WHEN** the watercraft passes a red buoy with the buoy on its left side
- **THEN** the pass counts as correct

#### Scenario: Wrong yellow pass
- **WHEN** the watercraft passes a yellow buoy with the buoy on its right side
- **THEN** the pass counts as a Miss

### Requirement: Engine power meter

A correct buoy pass SHALL increase engine power by one level up to a maximum of 5, and each level MUST increase top speed up to 26 m/s at MAX.

#### Scenario: Reach MAX power
- **WHEN** the player passes five consecutive buoys correctly from power level 0
- **THEN** the power meter shows MAX and top speed is 26 m/s

### Requirement: Miss penalty and disqualification

A Miss SHALL reset engine power to 0, add one X mark to the HUD, and 5 misses in one race SHALL disqualify the racer.

#### Scenario: Fifth miss
- **WHEN** the player commits a fifth Miss in the same race
- **THEN** the race ends with a RETIRE result and 0 championship points

### Requirement: Laps and start position

Each race SHALL be 3 laps by default (configurable to 4 or more) and the starting grid SHALL follow the previous race's finishing order, with the player starting from pole in the first race.

#### Scenario: Grid after a second place
- **WHEN** the player finishes 2nd in race 1 and starts race 2
- **THEN** the player starts in grid position 2

### Requirement: Course Out counter

Leaving the pink boundary-buoy perimeter SHALL start a 5-count Course Out counter; returning inside within 5 counts MUST cancel it, otherwise the racer retires.

#### Scenario: Return in time
- **WHEN** the player leaves the perimeter and returns before the 5th count
- **THEN** the counter is cancelled, a red guide arrow is shown until inside, and no penalty is applied

#### Scenario: Fail to return
- **WHEN** the player remains outside until the 5th count
- **THEN** the racer retires with 0 points

### Requirement: Championship points

Finishing positions SHALL award 7 points for 1st, 4 for 2nd, 2 for 3rd, 1 for 4th and 0 for retire.

#### Scenario: Award third place
- **WHEN** the player finishes a race in 3rd place
- **THEN** 2 points are added to the circuit ranking

### Requirement: Circuit advancement and tie-break

The circuit SHALL advance only when the player's total points meet the round threshold for the chosen difficulty, and a points tie at circuit end MUST be decided by whoever crossed the Start/Finish gate first in the final race.

#### Scenario: Normal circuit round 3
- **WHEN** the player has 3 points at the end of round 3 on Normal
- **THEN** the circuit ends because 4 points are needed to advance

#### Scenario: Tie at circuit end
- **WHEN** two riders have equal points after the final race
- **THEN** the rider who crossed the Start/Finish gate first in that race wins the circuit

### Requirement: Points needed to advance

The Normal difficulty SHALL require 1, 2, 4, 8, 12, 16 points after rounds 1–6; Hard SHALL require 2, 4, 6, 10, 14, 21, 28; Expert SHALL require 2, 4, 8, 12, 16, 23, 30, 37.

#### Scenario: Expert round 4
- **WHEN** the player has 11 points at the end of round 4 on Expert
- **THEN** the circuit ends because 12 points are required
